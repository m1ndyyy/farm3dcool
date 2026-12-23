using System;
using System.Collections.Generic;
using Farm3D.Core;
using UnityEngine;

namespace Farm3D.Fields
{
    /// <summary>
    /// Owns all fields, their views and the hourly growth tick.
    /// </summary>
    public sealed class FieldManager : IDisposable
    {
        private static readonly Color LabelColor = new Color(0.97f, 0.95f, 0.86f);

        private readonly GameConfig _config;
        private readonly GameClock _clock;
        private readonly CropDatabase _crops;
        private readonly List<FieldGrid> _fields = new List<FieldGrid>();
        private readonly List<FieldView> _views = new List<FieldView>();
        private readonly List<CropVisualizer> _visualizers = new List<CropVisualizer>();

        public IReadOnlyList<FieldGrid> Fields => _fields;
        public IReadOnlyList<CropVisualizer> Visualizers => _visualizers;
        public CropDatabase Crops => _crops;

        private FieldManager(GameConfig config, GameClock clock, CropDatabase crops)
        {
            _config = config;
            _clock = clock;
            _crops = crops;
        }

        public static FieldManager Create(Transform parent, GameConfig config, GameClock clock, CropDatabase crops)
        {
            var manager = new FieldManager(config, clock, crops);
            manager.Build(parent);
            return manager;
        }

        private void Build(Transform parent)
        {
            // Planned field sizes: A 120x80, B 100x70, C 80x60, D 60x40.
            // The grid is 2 m, so the cell counts are doubled compared to the
            // old 4 m grid and the ground footprints stay exactly the same.
            // A 2 m grid rounds B's 70 m depth up to 72 m (36 cells).
            var definitions = new[]
            {
                new FieldDefinition("A", "Поле A", -65f, 80f, 60, 40),
                new FieldDefinition("B", "Поле B", 55f, 85f, 50, 36),
                new FieldDefinition("C", "Поле C", -70f, -20f, 40, 30),
                new FieldDefinition("D", "Поле D", 40f, -20f, 30, 20)
            };

            var fieldsRoot = new GameObject("Fields").transform;
            fieldsRoot.SetParent(parent, false);

            var effects = Application.isPlaying ? fieldsRoot.gameObject.AddComponent<HarvestEffects>() : null;
            foreach (FieldDefinition definition in definitions)
            {
                var grid = new FieldGrid(definition, _crops, _config.CellSizeMeters);
                var view = FieldView.Create(fieldsRoot, grid, _crops);
                var visualizer = CropVisualizer.Create(fieldsRoot, grid, _crops);
                if (effects != null) grid.Harvested += effects.Emit;
                _fields.Add(grid);
                _views.Add(view);
                _visualizers.Add(visualizer);

                float labelZ = definition.CenterZ - grid.Depth * 0.5f - 2f;
                WorldLabel.Create(
                    fieldsRoot,
                    "ПОЛЕ " + definition.Id + " · " + Format.Hectares(grid.Width * grid.Depth),
                    new Vector3(definition.CenterX, 4.5f, labelZ),
                    LabelColor);
            }

            _clock.OnHour += OnHour;
        }

        private void OnHour()
        {
            float factor = _clock.GrowthFactor;
            if (factor <= 0f)
            {
                return;
            }

            for (int i = 0; i < _fields.Count; i++)
            {
                _fields[i].Grow(factor);
            }
        }

        public FieldGrid GetById(string id)
        {
            for (int i = 0; i < _fields.Count; i++)
            {
                if (string.Equals(_fields[i].Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return _fields[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Effective growth hours until the earliest immature crop across all
        /// fields. Returns 0 when there is nothing left to grow.
        /// </summary>
        public int HoursToNextMaturity()
        {
            int best = int.MaxValue;

            for (int i = 0; i < _fields.Count; i++)
            {
                int hours = _fields[i].HoursToMaturity();
                if (hours > 0 && hours < best)
                {
                    best = hours;
                }
            }

            return best == int.MaxValue ? 0 : best;
        }

        /// <summary>
        /// Returns the field that contains a world position, or null.
        /// Used by tractor implements and the combine header.
        /// </summary>
        public FieldGrid GetAt(Vector3 worldPosition)
        {
            for (int i = 0; i < _fields.Count; i++)
            {
                if (_fields[i].WorldToCell(worldPosition, out _, out _))
                {
                    return _fields[i];
                }
            }

            return null;
        }

        public List<FieldSaveData> Capture()
        {
            var data = new List<FieldSaveData>(_fields.Count);
            for (int i = 0; i < _fields.Count; i++)
            {
                FieldGrid grid = _fields[i];
                data.Add(new FieldSaveData
                {
                    Id = grid.Id,
                    Cells = grid.CaptureCells()
                });
            }

            return data;
        }

        public bool Restore(List<FieldSaveData> data)
        {
            if (data == null || data.Count == 0)
            {
                return false;
            }

            bool restored = false;
            for (int i = 0; i < data.Count; i++)
            {
                FieldSaveData entry = data[i];
                if (entry == null || string.IsNullOrEmpty(entry.Id))
                {
                    continue;
                }

                FieldGrid grid = GetById(entry.Id);
                if (grid != null && grid.RestoreCells(entry.Cells))
                {
                    restored = true;
                }
            }

            if (restored)
            {
                RefreshVisuals();
            }

            return restored;
        }

        public void RefreshVisuals()
        {
            for (int i = 0; i < _visualizers.Count; i++)
            {
                _visualizers[i]?.RefreshNow();
            }
        }

        public void Dispose()
        {
            _clock.OnHour -= OnHour;
            _visualizers.Clear();
        }
    }
}
