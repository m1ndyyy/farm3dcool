using System;
using System.Collections.Generic;
using System.Text;
using Farm3D.Core;
using Farm3D.Fields;
using UnityEngine;

namespace Farm3D.Economy
{
    /// <summary>
    /// Farm silo storage. Grain is kept per crop in liters and can be moved
    /// between the silo and any cargo hold (player cargo or trailer bed).
    /// </summary>
    public sealed class GrainStorage
    {
        private readonly Dictionary<string, float> _contents =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        public float CapacityL { get; }
        public float TotalLiters { get; private set; }
        public float FreeLiters => Mathf.Max(0f, CapacityL - TotalLiters);
        public IReadOnlyDictionary<string, float> Contents => _contents;

        public event Action OnChanged;

        public GrainStorage(float capacityLiters)
        {
            CapacityL = Mathf.Max(0f, capacityLiters);
        }

        public float GetLiters(string cropId)
        {
            return !string.IsNullOrEmpty(cropId)
                   && _contents.TryGetValue(cropId, out float liters)
                ? liters
                : 0f;
        }

        /// <summary>
        /// Moves every crop from the source hold into the silo until either
        /// the hold or the silo is empty. Returns the accepted liters.
        /// </summary>
        public float DepositFrom(CargoHold source, float maxLiters = float.MaxValue)
        {
            if (source == null
                || source.TotalLiters <= 0f
                || FreeLiters <= 0f
                || maxLiters <= 0f)
            {
                return 0f;
            }

            float moved = 0f;
            float room = Mathf.Min(FreeLiters, maxLiters);
            var cropIds = new List<string>(source.Contents.Keys);

            foreach (string cropId in cropIds)
            {
                if (room <= 0.0001f)
                {
                    break;
                }

                float available = source.GetLiters(cropId);
                float accepted = Mathf.Min(available, room);
                if (accepted <= 0.0001f)
                {
                    continue;
                }

                source.Remove(cropId, accepted);
                AddInternal(cropId, accepted);
                moved += accepted;
                room -= accepted;
            }

            if (moved > 0f)
            {
                OnChanged?.Invoke();
            }

            return moved;
        }

        /// <summary>Moves one crop from a hold into the silo.</summary>
        public float DepositCrop(CargoHold source, string cropId)
        {
            if (source == null
                || string.IsNullOrEmpty(cropId)
                || FreeLiters <= 0f)
            {
                return 0f;
            }

            float available = source.GetLiters(cropId);
            float accepted = Mathf.Min(available, FreeLiters);
            if (accepted <= 0.0001f)
            {
                return 0f;
            }

            source.Remove(cropId, accepted);
            AddInternal(cropId, accepted);
            OnChanged?.Invoke();
            return accepted;
        }

        /// <summary>
        /// Moves up to maxLiters of one crop into the target hold. Returns the
        /// liters actually transferred.
        /// </summary>
        public float WithdrawTo(string cropId, CargoHold target, float maxLiters = float.MaxValue)
        {
            if (target == null
                || string.IsNullOrEmpty(cropId)
                || maxLiters <= 0f
                || target.FreeLiters <= 0f)
            {
                return 0f;
            }

            float stored = GetLiters(cropId);
            float moved = Mathf.Min(stored, Mathf.Min(target.FreeLiters, maxLiters));
            if (moved <= 0.0001f)
            {
                return 0f;
            }

            float accepted = target.Add(cropId, moved);
            if (accepted <= 0.0001f)
            {
                return 0f;
            }

            RemoveInternal(cropId, accepted);
            OnChanged?.Invoke();
            return accepted;
        }

        /// <summary>
        /// Fills the target hold with stored crops until it is full or the
        /// silo is empty. Used by the "забрать всё" warehouse action.
        /// </summary>
        public float WithdrawFill(CargoHold target)
        {
            if (target == null || target.FreeLiters <= 0f || TotalLiters <= 0f)
            {
                return 0f;
            }

            float moved = 0f;
            var cropIds = new List<string>(_contents.Keys);
            foreach (string cropId in cropIds)
            {
                if (target.FreeLiters <= 0.0001f)
                {
                    break;
                }

                moved += WithdrawTo(cropId, target);
            }

            return moved;
        }

        public StorageSaveData Capture()
        {
            var data = new StorageSaveData();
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
        /// Replaces the silo contents from a save, clamped to capacity.
        /// Fires one change event so the warehouse page updates once.
        /// </summary>
        public void Restore(StorageSaveData data)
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
                    if (accepted <= 0.0001f)
                    {
                        continue;
                    }

                    AddInternal(entry.CropId, accepted);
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
                    if (crop == null
                        || !_contents.TryGetValue(crop.Id, out float liters)
                        || liters <= 0f)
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

        private void AddInternal(string cropId, float liters)
        {
            if (string.IsNullOrEmpty(cropId) || liters <= 0f)
            {
                return;
            }

            _contents.TryGetValue(cropId, out float previous);
            _contents[cropId] = previous + liters;
            TotalLiters += liters;
        }

        private void RemoveInternal(string cropId, float liters)
        {
            if (!_contents.TryGetValue(cropId, out float current))
            {
                return;
            }

            float left = current - liters;
            if (left > 0.001f)
            {
                _contents[cropId] = left;
            }
            else
            {
                _contents.Remove(cropId);
            }

            TotalLiters = Mathf.Max(0f, TotalLiters - liters);
        }
    }
}
