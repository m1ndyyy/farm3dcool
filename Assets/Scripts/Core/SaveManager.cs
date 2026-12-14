using System;
using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Owns the 3 manual save slots and the daily/quit autosave. The actual
    /// JSON format and atomic file handling live in SaveSystem.
    /// </summary>
    public sealed class SaveManager : MonoBehaviour
    {
        private GameContext _context;
        private bool _subscribed;
        private float _autoSaveTimer;

        /// <summary>Real-time interval between background autosaves while playing.</summary>
        public const float AutoSaveIntervalSeconds = 180f;

        public bool AutoSaveEnabled { get; set; } = true;
        public bool IsLoading { get; private set; }
        public int SelectedSlot { get; private set; } = SaveSystem.FirstManualSlot;

        public float AutoSaveRemainingSeconds =>
            Mathf.Max(0f, AutoSaveIntervalSeconds - _autoSaveTimer);

        public string AutoSaveStatusText
        {
            get
            {
                if (!AutoSaveEnabled)
                {
                    return "выкл";
                }

                int seconds = Mathf.CeilToInt(AutoSaveRemainingSeconds);
                return "вкл · запись через "
                       + (seconds / 60) + ":" + (seconds % 60).ToString("00");
            }
        }

        public static SaveManager Create(Transform parent, GameContext context)
        {
            var go = new GameObject("Save Manager");
            go.transform.SetParent(parent, false);
            var manager = go.AddComponent<SaveManager>();
            manager.Initialize(context);
            return manager;
        }

        private void Initialize(GameContext context)
        {
            _context = context;
            if (_context != null && _context.Clock != null)
            {
                _context.Clock.OnDay += OnDay;
                _subscribed = true;
            }
        }

        public void SelectSlot(int slot)
        {
            if (slot >= SaveSystem.FirstManualSlot && slot <= SaveSystem.LastManualSlot)
            {
                SelectedSlot = slot;
            }
        }

        public bool Save(int slot)
        {
            return SaveInternal(slot, false);
        }

        public void SetAutoSaveEnabled(bool enabled)
        {
            AutoSaveEnabled = enabled;
            _autoSaveTimer = 0f;
            ShowToast(enabled
                ? "Автосохранение включено."
                : "Автосохранение выключено.");
        }

        /// <summary>Manual "save autosave now" action, even when the timer is off.</summary>
        public bool SaveAutoNow()
        {
            return SaveInternal(SaveSystem.AutoSlot, false);
        }

        /// <summary>
        /// Advances the real-time autosave timer. Public so the batch smoke test
        /// can prove the timer writes a slot without waiting three minutes.
        /// </summary>
        public void TickAutoSave(float deltaSeconds)
        {
            if (!AutoSaveEnabled || IsLoading)
            {
                return;
            }

            _autoSaveTimer += Mathf.Max(0f, deltaSeconds);
            if (_autoSaveTimer < AutoSaveIntervalSeconds)
            {
                return;
            }

            _autoSaveTimer = 0f;
            SaveInternal(SaveSystem.AutoSlot, true);
        }

        public bool Load(int slot)
        {
            if (IsLoading)
            {
                return false;
            }

            SaveData data = SaveSystem.Read(slot, out string error);
            if (data == null)
            {
                ShowToast(string.IsNullOrEmpty(error) ? "Слот пуст." : "Не удалось загрузить: " + error);
                _context?.Audio?.PlayError();
                return false;
            }

            IsLoading = true;
            bool loaded;
            try
            {
                loaded = Game.Load(data);
            }
            catch (Exception exception)
            {
                Debug.LogError("Farm3D: load failed: " + exception);
                loaded = false;
            }
            finally
            {
                IsLoading = false;
            }

            if (!loaded)
            {
                ShowToast("Не удалось загрузить сохранение.");
                _context?.Audio?.PlayError();
                return false;
            }

            _autoSaveTimer = 0f;
            if (slot >= SaveSystem.FirstManualSlot)
            {
                SelectedSlot = slot;
            }

            ShowToast(slot == SaveSystem.AutoSlot
                ? "Автосохранение загружено."
                : "Загружен слот " + slot + ".");
            _context?.Audio?.PlayConfirm();
            return true;
        }

        public bool QuickSave()
        {
            return SaveInternal(SelectedSlot, false);
        }

        public bool QuickLoad()
        {
            return Load(SelectedSlot);
        }

        /// <summary>Called after a major purchase and by the daily autosave.</summary>
        public void RequestAutoSave()
        {
            if (!AutoSaveEnabled || IsLoading)
            {
                return;
            }

            SaveInternal(SaveSystem.AutoSlot, true);
        }

        private bool SaveInternal(int slot, bool silent)
        {
            if (!SaveSystem.IsValidSlot(slot) || IsLoading)
            {
                return false;
            }

            SaveData data = SaveSystem.Capture(_context);
            if (!SaveSystem.Write(slot, data, out string error))
            {
                if (!silent)
                {
                    ShowToast("Не удалось сохранить: " + error);
                    _context?.Audio?.PlayError();
                }

                return false;
            }

            _autoSaveTimer = 0f;
            if (slot >= SaveSystem.FirstManualSlot)
            {
                SelectedSlot = slot;
            }

            if (!silent)
            {
                ShowToast(slot == SaveSystem.AutoSlot
                    ? "Автосохранение записано."
                    : "Сохранено в слот " + slot + ".");
                _context?.Audio?.PlayConfirm();
            }

            return true;
        }

        private void OnDay()
        {
            RequestAutoSave();
        }

        private void Update()
        {
            if (!AutoSaveEnabled || IsLoading || _context == null)
            {
                return;
            }

            // Panels and the main menu pause the clock; do not write while the
            // player is reading a screen or the game is paused.
            if (_context.Clock != null && _context.Clock.TimeScale <= 0f)
            {
                return;
            }

            TickAutoSave(Time.unscaledDeltaTime);
        }

        private void OnApplicationQuit()
        {
            if (AutoSaveEnabled && !IsLoading && _context != null)
            {
                SaveInternal(SaveSystem.AutoSlot, true);
            }
        }

        private void OnDestroy()
        {
            if (_subscribed && _context != null && _context.Clock != null)
            {
                _context.Clock.OnDay -= OnDay;
            }

            _subscribed = false;
        }

        private void ShowToast(string message)
        {
            _context?.UI?.Hud?.ShowToast(message);
        }
    }
}
