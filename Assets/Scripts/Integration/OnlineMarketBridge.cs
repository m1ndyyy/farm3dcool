using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Farm3D.Core;
using Farm3D.Economy;
using Farm3D.UI;
using UnityEngine;
using UnityEngine.Networking;

namespace Farm3D.Integration
{
    /// <summary>
    /// Connects the Unity game to the FastAPI/SQLite market hub.
    /// Completed sales are queued on disk and retried, while external price
    /// quotes are pulled and applied to the live market. Every network or file
    /// error is handled locally so the simulation keeps running offline.
    /// </summary>
    public sealed class OnlineMarketBridge : MonoBehaviour
    {
        private const string ConfigResource = "Data/online";
        private const string QueueFileName = "farm3d_online_queue.json";
        private const int MaxQueuedSales = 200;
        private const float SettingsRetrySeconds = 15f;

        [Serializable]
        public sealed class BridgeConfig
        {
            public string BaseUrl = "http://127.0.0.1:8765";
            public bool Enabled = true;
            public float SyncSeconds = 20f;
            public float TimeoutSeconds = 3f;
        }

        [Serializable]
        private sealed class SalePayload
        {
            public string crop;
            public float liters;
            public int value_rub;
            public int game_day;
            public string farm;
        }

        [Serializable]
        private sealed class SaleQueueData
        {
            public List<SalePayload> sales = new List<SalePayload>();
        }

        [Serializable]
        private sealed class AdjustmentResponse
        {
            public bool ok;
            public string updated_at;
            public AdjustmentEntry[] crops;
        }

        [Serializable]
        private sealed class AdjustmentEntry
        {
            public string crop;
            public float multiplier;
            public float quote_price_per_1000l;
            public float base_price_per_1000l;
        }

        private MarketSystem _market;
        private List<SellPoint> _sellPoints;
        private GameClock _clock;
        private HUD _hud;
        private BridgeConfig _config = new BridgeConfig();
        private readonly List<SalePayload> _queue = new List<SalePayload>(16);

        private bool _playing;
        private bool _subscribed;
        private bool _started;
        private bool _busy;
        private bool _offlineToastShown;
        private bool _onlineToastShown;
        private float _lastLogAt = -100f;
        private string _lastAdjustmentSignature = string.Empty;

        public bool Enabled => _config != null && _config.Enabled;
        public string BaseUrl => _config != null ? _config.BaseUrl : string.Empty;
        public int PendingSales => _queue.Count;
        public string StatusText { get; private set; } = "ожидание";
        public string LastError { get; private set; } = string.Empty;

        public static OnlineMarketBridge Create(GameContext context)
        {
            var go = new GameObject("Online Market Bridge");
            go.transform.SetParent(context.Root, false);
            var bridge = go.AddComponent<OnlineMarketBridge>();
            bridge.Initialize(context);
            return bridge;
        }

        private void Initialize(GameContext context)
        {
            _market = context.Market;
            _sellPoints = context.SellPoints;
            _clock = context.Clock;
            _hud = context.UI != null ? context.UI.Hud : null;
            _playing = Application.isPlaying;

            LoadConfig();
            LoadQueue();

            if (!_config.Enabled)
            {
                StatusText = "выключен в Data/online.json";
                return;
            }

            if (!_playing)
            {
                StatusText = "локальный режим";
                return;
            }

            if (Application.isBatchMode)
            {
                // Batch smoke tests must never touch the network or the player's queue.
                StatusText = "пакетный режим";
                return;
            }

            if (_sellPoints != null && _sellPoints.Count > 0)
            {
                for (int i = 0; i < _sellPoints.Count; i++)
                {
                    if (_sellPoints[i] != null)
                    {
                        _sellPoints[i].Sold += OnSold;
                    }
                }

                _subscribed = true;
            }

            StatusText = "подключение…";
        }

        private void Start()
        {
            if (!_playing || !_config.Enabled || Application.isBatchMode)
            {
                return;
            }

            _started = true;
            StartCoroutine(SyncLoop());
        }

        private void OnDisable()
        {
            if (_subscribed && _sellPoints != null)
            {
                for (int i = 0; i < _sellPoints.Count; i++)
                {
                    if (_sellPoints[i] != null)
                    {
                        _sellPoints[i].Sold -= OnSold;
                    }
                }
            }

            _subscribed = false;

            if (_playing)
            {
                if (!Application.isBatchMode)
                {
                    SaveQueue();
                }
            }
        }

        private void OnDestroy()
        {
            OnDisable();
        }

        private void LoadConfig()
        {
            TextAsset asset = Resources.Load<TextAsset>(ConfigResource);
            if (asset != null && !string.IsNullOrEmpty(asset.text))
            {
                try
                {
                    BridgeConfig loaded = JsonUtility.FromJson<BridgeConfig>(asset.text);
                    if (loaded != null)
                    {
                        _config = loaded;
                    }
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("Farm3D online config parse failed: " + exception.Message);
                }
            }

            _config.BaseUrl = (_config.BaseUrl ?? string.Empty).Trim().TrimEnd('/');
            _config.SyncSeconds = Mathf.Clamp(_config.SyncSeconds, 5f, 300f);
            _config.TimeoutSeconds = Mathf.Clamp(_config.TimeoutSeconds, 1f, 15f);

            if (!Uri.TryCreate(_config.BaseUrl, UriKind.Absolute, out Uri uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                Debug.LogError(
                    "Farm3D online bridge: invalid BaseUrl in Data/online.json, bridge disabled.");
                _config.Enabled = false;
                LastError = "invalid_base_url";
            }
        }

        private IEnumerator SyncLoop()
        {
            while (true)
            {
                yield return SyncOnce();
                yield return new WaitForSecondsRealtime(_config.SyncSeconds);
            }
        }

        private IEnumerator SyncOnce()
        {
            if (_busy || !_config.Enabled)
            {
                yield break;
            }

            _busy = true;
            bool queueDirty = false;

            while (_queue.Count > 0)
            {
                SalePayload sale = _queue[0];
                bool sent = false;
                bool permanentFailure = false;
                yield return SendSale(sale, (success, permanent) =>
                {
                    sent = success;
                    permanentFailure = permanent;
                });

                if (!sent)
                {
                    if (permanentFailure)
                    {
                        _queue.RemoveAt(0);
                        queueDirty = true;
                        LogThrottled("Online bridge rejected a sale permanently: " + LastError);
                        continue;
                    }

                    SetOffline();
                    break;
                }

                _queue.RemoveAt(0);
                queueDirty = true;
                MarkOnline(0);
            }

            if (queueDirty)
            {
                SaveQueue();
            }

            yield return FetchAdjustments();
            _busy = false;
        }

        private IEnumerator SendSale(SalePayload sale, Action<bool, bool> done)
        {
            string json = JsonUtility.ToJson(sale);
            byte[] body = Encoding.UTF8.GetBytes(json);

            using (var request = new UnityWebRequest(_config.BaseUrl + "/api/sales", "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.timeout = Mathf.Max(1, Mathf.RoundToInt(_config.TimeoutSeconds));

                yield return request.SendWebRequest();

                bool success = request.result == UnityWebRequest.Result.Success;
                long code = request.responseCode;
                bool permanent = !success && code >= 400 && code < 500;
                if (!success)
                {
                    LastError = "HTTP " + code + ": " + request.error;
                    if (!string.IsNullOrEmpty(request.downloadHandler?.text))
                    {
                        LastError += " " + TrimForLog(request.downloadHandler.text);
                    }
                }

                done?.Invoke(success, permanent);
            }
        }

        private IEnumerator FetchAdjustments()
        {
            using (UnityWebRequest request = UnityWebRequest.Get(
                       _config.BaseUrl + "/api/market/adjustments"))
            {
                request.timeout = Mathf.Max(1, Mathf.RoundToInt(_config.TimeoutSeconds));
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    LastError = "HTTP " + request.responseCode + ": " + request.error;
                    SetOffline();
                    yield break;
                }

                AdjustmentResponse response = null;
                try
                {
                    response = JsonUtility.FromJson<AdjustmentResponse>(request.downloadHandler.text);
                }
                catch (Exception exception)
                {
                    LastError = "bad JSON: " + exception.Message;
                    SetOffline();
                    yield break;
                }

                if (response == null || response.crops == null)
                {
                    LastError = "adjustments response is empty";
                    SetOffline();
                    yield break;
                }

                var multipliers = new Dictionary<string, float>(response.crops.Length);
                var signature = new StringBuilder(response.crops.Length * 16);
                for (int i = 0; i < response.crops.Length; i++)
                {
                    AdjustmentEntry entry = response.crops[i];
                    if (entry == null || string.IsNullOrEmpty(entry.crop))
                    {
                        continue;
                    }

                    if (entry.multiplier > 0f
                        && !float.IsNaN(entry.multiplier)
                        && !float.IsInfinity(entry.multiplier))
                    {
                        multipliers[entry.crop] = entry.multiplier;
                    }
                }

                var keys = new List<string>(multipliers.Keys);
                keys.Sort(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < keys.Count; i++)
                {
                    signature.Append(keys[i]);
                    signature.Append('=');
                    signature.Append(multipliers[keys[i]].ToString("0.000"));
                    signature.Append(';');
                }

                string newSignature = signature.ToString();
                _market?.SetExternalMultipliers(multipliers);
                MarkOnline(multipliers.Count);

                if (newSignature != _lastAdjustmentSignature)
                {
                    _lastAdjustmentSignature = newSignature;
                    if (multipliers.Count > 0)
                    {
                        _hud?.ShowToast(
                            "Онлайн-цены обновлены: " + multipliers.Count
                            + " культур. Подробности — K → Рынок.");
                    }
                }
            }
        }

        private void OnSold(string crop, float liters, int value)
        {
            if (!_playing || !_config.Enabled || string.IsNullOrEmpty(crop))
            {
                return;
            }

            int gameDay = _clock != null ? _clock.Day : 1;
            _queue.Add(new SalePayload
            {
                crop = crop.Trim().ToLowerInvariant(),
                liters = Mathf.Max(0.01f, liters),
                value_rub = Mathf.Max(0, value),
                game_day = Mathf.Max(1, gameDay),
                farm = "Farm3D"
            });

            if (_queue.Count > MaxQueuedSales)
            {
                _queue.RemoveAt(0);
                LogThrottled("Online bridge queue trimmed to " + MaxQueuedSales + " sales.");
            }

            SaveQueue();

            if (_started && !_busy)
            {
                StartCoroutine(SyncOnce());
            }
        }

        /// <summary>Lets SaveManager request an immediate refresh after load.</summary>
        public void RequestSync()
        {
            if (_started && !_busy && _config.Enabled)
            {
                StartCoroutine(SyncOnce());
            }
        }

        private void MarkOnline(int quoteCount)
        {
            StatusText = "онлайн · котировок: " + quoteCount;
            LastError = string.Empty;
            _offlineToastShown = false;

            if (!_onlineToastShown)
            {
                _onlineToastShown = true;
                _hud?.ShowToast("Онлайн-рынок подключён.");
            }
        }

        private void SetOffline()
        {
            StatusText = "офлайн — продажи в очереди: " + _queue.Count;
            if (!_offlineToastShown && _queue.Count > 0)
            {
                _offlineToastShown = true;
                _hud?.ShowToast(
                    "Онлайн-рынок недоступен. Продажи сохранены и уйдут при подключении.");
            }

            LogThrottled("Online bridge offline: " + LastError);
        }

        private void LogThrottled(string message)
        {
            if (Time.unscaledTime - _lastLogAt < SettingsRetrySeconds)
            {
                return;
            }

            _lastLogAt = Time.unscaledTime;
            Debug.LogWarning("Farm3D online bridge: " + message);
        }

        private static string TrimForLog(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            return text.Length <= 160 ? text : text.Substring(0, 160);
        }

        private static string QueuePath =>
            Path.Combine(Application.persistentDataPath, QueueFileName);

        private void LoadQueue()
        {
            try
            {
                if (!File.Exists(QueuePath))
                {
                    return;
                }

                string json = File.ReadAllText(QueuePath);
                SaleQueueData data = JsonUtility.FromJson<SaleQueueData>(json);
                if (data?.sales == null)
                {
                    return;
                }

                for (int i = 0; i < data.sales.Count && _queue.Count < MaxQueuedSales; i++)
                {
                    SalePayload sale = data.sales[i];
                    if (sale == null || string.IsNullOrEmpty(sale.crop) || sale.liters <= 0f)
                    {
                        continue;
                    }

                    _queue.Add(sale);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Farm3D online queue read failed: " + exception.Message);
            }
        }

        private void SaveQueue()
        {
            try
            {
                if (_queue.Count == 0)
                {
                    if (File.Exists(QueuePath))
                    {
                        File.Delete(QueuePath);
                    }

                    return;
                }

                string directory = Path.GetDirectoryName(QueuePath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(
                    QueuePath,
                    JsonUtility.ToJson(new SaleQueueData { sales = _queue }, true));
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Farm3D online queue write failed: " + exception.Message);
                LastError = "queue write failed";
                StatusText = "очередь не сохраняется";
            }
        }
    }
}
