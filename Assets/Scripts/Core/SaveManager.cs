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

        public bool AutoSaveEnabled { get; set; } = true;
        public bool IsLoading { get; private set; }
        public int SelectedSlot { get; private set; } = SaveSystem.FirstManualSlot;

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
                return false;
            }

            if (slot >= SaveSystem.FirstManualSlot)
            {
                SelectedSlot = slot;
            }

            ShowToast(slot == SaveSystem.AutoSlot
                ? "Автосохранение загружено."
                : "Загружен слот " + slot + ".");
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
                }

                return false;
            }

            if (slot >= SaveSystem.FirstManualSlot)
            {
                SelectedSlot = slot;
            }

            if (!silent)
            {
                ShowToast(slot == SaveSystem.AutoSlot
                    ? "Автосохранение записано."
                    : "Сохранено в слот " + slot + ".");
            }

            return true;
        }

        private void OnDay()
        {
            RequestAutoSave();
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
