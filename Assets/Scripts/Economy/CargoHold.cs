using System;
using System.Collections.Generic;
using System.Text;
using Farm3D.Core;
using Farm3D.Fields;
using UnityEngine;

namespace Farm3D.Economy
{
    /// <summary>
    /// Harvest storage in liters. Stage 2 uses one shared player cargo hold;
    /// Stage 4 will move it to trailers and combine tanks.
    /// </summary>
    public sealed class CargoHold
    {
        private readonly Dictionary<string, float> _contents =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        public float CapacityL { get; }
        public float TotalLiters { get; private set; }
        public float FreeLiters => Mathf.Max(0f, CapacityL - TotalLiters);
        public IReadOnlyDictionary<string, float> Contents => _contents;

        public event Action OnChanged;
        public event Action<float> OnAdded;

        public CargoHold(float capacityLiters)
        {
            CapacityL = Mathf.Max(0f, capacityLiters);
        }

        /// <summary>
        /// Adds liters and returns how many were actually accepted.
        /// </summary>
        public float Add(string cropId, float liters)
        {
            if (string.IsNullOrEmpty(cropId) || liters <= 0f)
            {
                return 0f;
            }

            float accepted = Mathf.Min(liters, FreeLiters);
            if (accepted <= 0f)
            {
                return 0f;
            }

            _contents.TryGetValue(cropId, out float previous);
            _contents[cropId] = previous + accepted;
            float previousTotal = TotalLiters;
            TotalLiters += accepted;
            OnAdded?.Invoke(previousTotal);
            OnChanged?.Invoke();
            return accepted;
        }

        public float GetLiters(string cropId)
        {
            return !string.IsNullOrEmpty(cropId)
                   && _contents.TryGetValue(cropId, out float liters)
                ? liters
                : 0f;
        }

        /// <summary>
        /// Removes up to the requested liters of one crop. Used when grain is
        /// tipped into the farm silo. Returns the liters actually removed.
        /// </summary>
        public float Remove(string cropId, float liters)
        {
            if (string.IsNullOrEmpty(cropId) || liters <= 0f)
            {
                return 0f;
            }

            if (!_contents.TryGetValue(cropId, out float current) || current <= 0f)
            {
                return 0f;
            }

            float removed = Mathf.Min(current, liters);
            float left = current - removed;
            if (left > 0.001f)
            {
                _contents[cropId] = left;
            }
            else
            {
                _contents.Remove(cropId);
            }

            TotalLiters = Mathf.Max(0f, TotalLiters - removed);
            OnChanged?.Invoke();
            return removed;
        }

        /// <summary>
        /// Moves as much cargo as possible into another hold. Used when the
        /// combine unloads into a trailer. Returns the moved liters.
        /// </summary>
        public float TransferTo(CargoHold target)
        {
            if (target == null || target == this || TotalLiters <= 0f)
            {
                return 0f;
            }

            float moved = 0f;
            var cropIds = new List<string>(_contents.Keys);

            foreach (string cropId in cropIds)
            {
                if (!_contents.TryGetValue(cropId, out float available) || available <= 0f)
                {
                    continue;
                }

                float accepted = target.Add(cropId, available);
                if (accepted <= 0f)
                {
                    continue;
                }

                float left = available - accepted;
                if (left > 0.001f)
                {
                    _contents[cropId] = left;
                }
                else
                {
                    _contents.Remove(cropId);
                }

                TotalLiters = Mathf.Max(0f, TotalLiters - accepted);
                moved += accepted;
            }

            if (moved > 0f)
            {
                OnChanged?.Invoke();
            }

            return moved;
        }

        public void Clear()
        {
            if (_contents.Count == 0 && TotalLiters <= 0f)
            {
                return;
            }

            _contents.Clear();
            TotalLiters = 0f;
            OnChanged?.Invoke();
        }

        public CargoSaveData Capture()
        {
            var data = new CargoSaveData();
            foreach (KeyValuePair<string, float> pair in _contents)
            {
                if (!string.IsNullOrEmpty(pair.Key) && pair.Value > 0f)
                {
                    data.Entries.Add(new CargoEntry(pair.Key, pair.Value));
                }
            }

            return data;
        }

        /// <summary>
        /// Replaces the contents from a save, clamped to the hold capacity.
        /// Fires one change event so views update once.
        /// </summary>
        public void Restore(CargoSaveData data)
        {
            _contents.Clear();
            TotalLiters = 0f;

            if (data != null && data.Entries != null)
            {
                foreach (CargoEntry entry in data.Entries)
                {
                    if (entry == null
                        || string.IsNullOrEmpty(entry.CropId)
                        || entry.Liters <= 0f
                        || TotalLiters >= CapacityL)
                    {
                        continue;
                    }

                    float accepted = Mathf.Min(entry.Liters, FreeLiters);
                    if (accepted <= 0f)
                    {
                        continue;
                    }

                    _contents.TryGetValue(entry.CropId, out float previous);
                    _contents[entry.CropId] = previous + accepted;
                    TotalLiters += accepted;
                }
            }

            OnChanged?.Invoke();
        }

        public string Describe(CropDatabase crops, int maxEntries = 2)
        {
            if (TotalLiters <= 0f)
            {
                return "пусто";
            }

            var builder = new StringBuilder();
            int entries = 0;
            int hidden = 0;

            if (crops != null && crops.Crops != null)
            {
                foreach (CropDefinition crop in crops.Crops)
                {
                    if (crop == null || !_contents.TryGetValue(crop.Id, out float liters) || liters <= 0f)
                    {
                        continue;
                    }

                    if (entries >= maxEntries)
                    {
                        hidden++;
                        continue;
                    }

                    if (entries > 0)
                    {
                        builder.Append(", ");
                    }

                    builder.Append(crop.DisplayName);
                    builder.Append(' ');
                    builder.Append(Format.Liters(liters));
                    entries++;
                }
            }

            if (entries == 0)
            {
                foreach (KeyValuePair<string, float> pair in _contents)
                {
                    if (pair.Value <= 0f)
                    {
                        continue;
                    }

                    if (entries >= maxEntries)
                    {
                        hidden++;
                        continue;
                    }

                    if (entries > 0)
                    {
                        builder.Append(", ");
                    }

                    builder.Append(pair.Key);
                    builder.Append(' ');
                    builder.Append(Format.Liters(pair.Value));
                    entries++;
                }
            }

            if (hidden > 0)
            {
                builder.Append(" · +");
                builder.Append(hidden);
            }

            return builder.ToString();
        }
    }
}
