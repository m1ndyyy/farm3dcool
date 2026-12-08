using System;
using System.Collections.Generic;
using Farm3D.Core;
using Farm3D.Fields;
using UnityEngine;

namespace Farm3D.Economy
{
    /// <summary>
    /// Crop prices with a small daily drift. Base prices come from crops.json.
    /// </summary>
    public sealed class MarketSystem : IDisposable
    {
        private readonly CropDatabase _crops;
        private readonly GameClock _clock;
        private readonly float _dailyDrift;
        private readonly Dictionary<string, float> _multipliers =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> _externalMultipliers =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, List<float>> _history =
            new Dictionary<string, List<float>>(StringComparer.OrdinalIgnoreCase);
        private readonly System.Random _random = new System.Random(1207);

        public const int HistoryLength = 8;

        public event Action OnPricesChanged;

        public MarketSystem(CropDatabase crops, GameClock clock, float dailyDrift)
        {
            _crops = crops;
            _clock = clock;
            _dailyDrift = Mathf.Clamp(dailyDrift, 0f, 0.2f);

            if (_crops != null && _crops.Crops != null)
            {
                foreach (CropDefinition crop in _crops.Crops)
                {
                    if (crop != null && !string.IsNullOrEmpty(crop.Id))
                    {
                        _multipliers[crop.Id] = 1f;
                        _externalMultipliers[crop.Id] = 1f;
                        _history[crop.Id] = new List<float> { 1f };
                    }
                }
            }

            if (_clock != null)
            {
                _clock.OnDay += OnDay;
            }
        }

        public float GetMultiplier(string cropId)
        {
            return Mathf.Clamp(
                GetLocalMultiplier(cropId) * GetExternalMultiplier(cropId),
                0.70f,
                1.40f);
        }

        /// <summary>Daily drift without the online-market component.</summary>
        public float GetLocalMultiplier(string cropId)
        {
            return !string.IsNullOrEmpty(cropId)
                   && _multipliers.TryGetValue(cropId, out float multiplier)
                ? multiplier
                : 1f;
        }

        /// <summary>External quote multiplier received from the bridge.</summary>
        public float GetExternalMultiplier(string cropId)
        {
            return !string.IsNullOrEmpty(cropId)
                   && _externalMultipliers.TryGetValue(cropId, out float multiplier)
                ? multiplier
                : 1f;
        }

        /// <summary>
        /// Applies quotes from the FastAPI hub on top of the local daily drift.
        /// A null or empty map resets every crop to neutral. Values are clamped
        /// so a bad external page cannot break the in-game economy.
        /// </summary>
        public void SetExternalMultipliers(IReadOnlyDictionary<string, float> multipliers)
        {
            if (_crops == null || _crops.Crops == null)
            {
                return;
            }

            bool changed = false;
            foreach (CropDefinition crop in _crops.Crops)
            {
                if (crop == null || string.IsNullOrEmpty(crop.Id))
                {
                    continue;
                }

                float value = 1f;
                if (multipliers != null
                    && multipliers.TryGetValue(crop.Id, out float supplied))
                {
                    value = Mathf.Clamp(supplied, 0.80f, 1.25f);
                }

                float previous = GetExternalMultiplier(crop.Id);
                if (Mathf.Abs(previous - value) > 0.0001f)
                {
                    changed = true;
                }

                _externalMultipliers[crop.Id] = value;
            }

            if (changed)
            {
                OnPricesChanged?.Invoke();
            }
        }

        public float GetPricePerLiter(string cropId)
        {
            CropDefinition crop = _crops != null ? _crops.Get(cropId) : null;
            return crop != null ? crop.PricePerLiter * GetMultiplier(cropId) : 0f;
        }

        public float GetPricePer1000L(string cropId)
        {
            return GetPricePerLiter(cropId) * 1000f;
        }

        public float GetSellPricePerLiter(string cropId, float sellPointMultiplier)
        {
            return GetPricePerLiter(cropId) * Mathf.Max(0f, sellPointMultiplier);
        }

        public IReadOnlyList<float> GetHistory(string cropId)
        {
            if (!string.IsNullOrEmpty(cropId)
                && _history.TryGetValue(cropId, out List<float> history))
            {
                return history;
            }

            return System.Array.Empty<float>();
        }

        /// <summary>Difference between the last two daily multipliers.</summary>
        public float GetTrend(string cropId)
        {
            IReadOnlyList<float> history = GetHistory(cropId);
            if (history.Count < 2)
            {
                return 0f;
            }

            return history[history.Count - 1] - history[history.Count - 2];
        }

        /// <summary>Simple linear forecast based on the last three deltas.</summary>
        public float GetForecastMultiplier(string cropId)
        {
            IReadOnlyList<float> history = GetHistory(cropId);
            if (history.Count == 0)
            {
                return 1f;
            }

            if (history.Count < 3)
            {
                return history[history.Count - 1];
            }

            int last = history.Count - 1;
            float delta = (history[last] - history[last - 2]) * 0.5f;
            return Mathf.Clamp(history[last] + delta, 0.80f, 1.25f);
        }

        public MarketSaveData Capture()
        {
            var data = new MarketSaveData();
            foreach (CropDefinition crop in _crops.Crops)
            {
                if (crop == null || string.IsNullOrEmpty(crop.Id))
                {
                    continue;
                }

                var entry = new MarketCropSaveData
                {
                    Id = crop.Id,
                    Multiplier = GetLocalMultiplier(crop.Id)
                };

                IReadOnlyList<float> history = GetHistory(crop.Id);
                for (int i = 0; i < history.Count; i++)
                {
                    entry.History.Add(history[i]);
                }

                data.Crops.Add(entry);
            }

            return data;
        }

        public void Restore(MarketSaveData data)
        {
            if (data != null && data.Crops != null)
            {
                foreach (MarketCropSaveData entry in data.Crops)
                {
                    if (entry == null || string.IsNullOrEmpty(entry.Id))
                    {
                        continue;
                    }

                    _multipliers[entry.Id] = Mathf.Clamp(entry.Multiplier, 0.80f, 1.25f);
                    var history = new List<float>(HistoryLength);
                    if (entry.History != null)
                    {
                        for (int i = 0; i < entry.History.Count; i++)
                        {
                            history.Add(Mathf.Clamp(entry.History[i], 0.80f, 1.25f));
                        }
                    }

                    if (history.Count == 0)
                    {
                        history.Add(_multipliers[entry.Id]);
                    }

                    _history[entry.Id] = history;
                }
            }

            OnPricesChanged?.Invoke();
        }

        private void OnDay()
        {
            if (_dailyDrift <= 0f || _multipliers.Count == 0)
            {
                return;
            }

            foreach (CropDefinition crop in _crops.Crops)
            {
                if (crop == null || string.IsNullOrEmpty(crop.Id))
                {
                    continue;
                }

                float drift = ((float)_random.NextDouble() * 2f - 1f) * _dailyDrift;
                float current = GetLocalMultiplier(crop.Id);
                float next = Mathf.Clamp(current + drift, 0.80f, 1.25f);
                _multipliers[crop.Id] = next;

                if (!_history.TryGetValue(crop.Id, out List<float> history))
                {
                    history = new List<float>(HistoryLength);
                    _history[crop.Id] = history;
                }

                history.Add(next);
                while (history.Count > HistoryLength)
                {
                    history.RemoveAt(0);
                }
            }

            OnPricesChanged?.Invoke();
        }

        public void Dispose()
        {
            if (_clock != null)
            {
                _clock.OnDay -= OnDay;
            }
        }
    }
}
