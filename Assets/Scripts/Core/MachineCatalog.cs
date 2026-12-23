using System;
using System.Collections.Generic;
using Farm3D.Fields;
using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// One purchasable machine from Data/machines.json. Vehicles use the
    /// movement/fuel fields, trailers use CapacityL and implements use the
    /// field-operation fields.
    /// </summary>
    [Serializable]
    public sealed class MachineDefinition
    {
        public string Id;
        public string DisplayName;
        public string Category;
        public string ModelPath;
        public int Price;
        public bool OwnedAtStart;

        /// <summary>0 = базовая машина, 1..3 = улучшенные тиры (цветовая прогрессия).</summary>
        public int Tier;

        /// <summary>CSS-цвет перекраски корпуса; пусто = цвет модели по умолчанию.</summary>
        public string PaintHex;

        /// <summary>Id машины предыдущего тира; покупка нового тира сдаёт её.</summary>
        public string ReplacesId;

        public float MaxForward;
        public float MaxReverse;
        public float Acceleration;
        public float TurnRate;
        public float FuelCapacityL;
        public float FuelL;
        public float CapacityL;
        public float MassKg;
        public int Operation;
        public float WorkingWidth;
        public float WorkOffset;
        public string Description;

        public bool IsTractor => string.Equals(Category, "Tractor", StringComparison.OrdinalIgnoreCase);
        public bool IsCombine => string.Equals(Category, "Combine", StringComparison.OrdinalIgnoreCase);
        public bool IsTrailer => string.Equals(Category, "Trailer", StringComparison.OrdinalIgnoreCase);
        public bool IsImplement => string.Equals(Category, "Implement", StringComparison.OrdinalIgnoreCase);
        public bool IsVehicle => IsTractor || IsCombine;

        public float EffectiveMassKg => MassKg > 0f
            ? MassKg
            : IsCombine
                ? 12000f
                : IsTractor
                    ? 4500f
                    : IsTrailer
                        ? 3200f
                        : 700f;

        public FieldOperation ImplementOperation =>
            (FieldOperation)Mathf.Clamp(Operation, 0, 3);
    }

    /// <summary>
    /// Loads the machinery shop catalog. The JSON is data-driven so prices
    /// and machine stats can be balanced without touching VehicleManager.
    /// </summary>
    [Serializable]
    public sealed class MachineCatalog
    {
        public MachineDefinition[] Machines;

        [NonSerialized] private Dictionary<string, MachineDefinition> _byId;

        public int Count => Machines != null ? Machines.Length : 0;

        public static MachineCatalog Load()
        {
            TextAsset asset = Resources.Load<TextAsset>("Data/machines");
            if (asset == null)
            {
                Debug.LogWarning("Farm3D: Data/machines.json is missing, using built-in machinery.");
                return CreateDefault();
            }

            MachineCatalog catalog = JsonUtility.FromJson<MachineCatalog>(asset.text);
            if (catalog == null || catalog.Machines == null || catalog.Machines.Length == 0)
            {
                Debug.LogError("Farm3D: failed to parse Data/machines.json, using built-in machinery.");
                return CreateDefault();
            }

            catalog.Validate();
            return catalog;
        }

        // Prize vehicles resolve by id for saves but never appear in the retail list.
        public const string Lamba = "lamba";
        public const string Rusty = "tractor_rusty";
        private static readonly MachineDefinition Supercar = new MachineDefinition
        {
            Id = Lamba, DisplayName = "Ламба V12", Category = "Car",
            ModelPath = "Models/Vehicles/Lamba", MaxForward = 38f, MaxReverse = 9f,
            Acceleration = 19f, TurnRate = 88f, FuelCapacityL = 85f, FuelL = 85f, MassKg = 1550f
        };
        private static readonly MachineDefinition OldTractor = new MachineDefinition
        {
            Id = Rusty, DisplayName = "Дедов трактор", Category = "Tractor",
            ModelPath = "Models/Vehicles/Tractor", PaintHex = "#A04B28",
            MaxForward = 7f, MaxReverse = 3f, Acceleration = 4f, TurnRate = 48f,
            FuelCapacityL = 100f, FuelL = 80f, MassKg = 3500f
        };

        public MachineDefinition Get(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            if (id == Lamba) return Supercar;
            if (id == Rusty) return OldTractor;
            EnsureIndex();
            return _byId.TryGetValue(id, out MachineDefinition definition) ? definition : null;
        }

        public MachineDefinition First(string category)
        {
            if (Machines == null)
            {
                return null;
            }

            for (int i = 0; i < Machines.Length; i++)
            {
                MachineDefinition definition = Machines[i];
                if (definition != null
                    && string.Equals(definition.Category, category, StringComparison.OrdinalIgnoreCase))
                {
                    return definition;
                }
            }

            return null;
        }

        private void EnsureIndex()
        {
            if (_byId != null)
            {
                return;
            }

            _byId = new Dictionary<string, MachineDefinition>(StringComparer.OrdinalIgnoreCase);
            if (Machines == null)
            {
                return;
            }

            for (int i = 0; i < Machines.Length; i++)
            {
                MachineDefinition definition = Machines[i];
                if (definition != null && !string.IsNullOrEmpty(definition.Id))
                {
                    _byId[definition.Id] = definition;
                }
            }
        }

        private void Validate()
        {
            for (int i = 0; i < Machines.Length; i++)
            {
                MachineDefinition definition = Machines[i];
                if (definition == null)
                {
                    continue;
                }

                definition.Price = Mathf.Max(0, definition.Price);
                definition.MaxForward = Mathf.Max(1f, definition.MaxForward);
                definition.MaxReverse = Mathf.Max(1f, definition.MaxReverse);
                definition.Acceleration = Mathf.Max(0.5f, definition.Acceleration);
                definition.TurnRate = Mathf.Max(5f, definition.TurnRate);
                definition.FuelCapacityL = Mathf.Max(0f, definition.FuelCapacityL);
                definition.FuelL = Mathf.Clamp(definition.FuelL, 0f, definition.FuelCapacityL);
                definition.CapacityL = Mathf.Max(0f, definition.CapacityL);
                if (definition.MassKg <= 0f)
                {
                    definition.MassKg = definition.EffectiveMassKg;
                }

                definition.WorkingWidth = Mathf.Max(0.5f, definition.WorkingWidth);
                definition.WorkOffset = Mathf.Max(0f, definition.WorkOffset);
            }

            _byId = null;
        }

        private static MachineCatalog CreateDefault()
        {
            return new MachineCatalog
            {
                Machines = new[]
                {
                    new MachineDefinition
                    {
                        Id = "tractor", DisplayName = "Трактор", Category = "Tractor",
                        ModelPath = "Models/Vehicles/Tractor", Price = 42000, OwnedAtStart = true,
                        MaxForward = 11.5f, MaxReverse = 4.5f, Acceleration = 7f, TurnRate = 62f,
                        FuelCapacityL = 200f, FuelL = 180f,
                        Description = "Универсальный трактор для поля и прицепа."
                    },
                    new MachineDefinition
                    {
                        Id = "combine", DisplayName = "Комбайн", Category = "Combine",
                        ModelPath = "Models/Vehicles/Combine", Price = 145000, OwnedAtStart = true,
                        MaxForward = 8.5f, MaxReverse = 3.5f, Acceleration = 5.5f, TurnRate = 45f,
                        FuelCapacityL = 300f, FuelL = 260f, CapacityL = 5000f,
                        Operation = 3, WorkingWidth = 6f, WorkOffset = 2.9f,
                        Description = "Жатка 6 м и бункер на 5 000 л."
                    },
                    new MachineDefinition
                    {
                        Id = "trailer", DisplayName = "Прицеп", Category = "Trailer",
                        ModelPath = "Models/Vehicles/Trailer", Price = 18000, OwnedAtStart = true,
                        CapacityL = 12000f,
                        Description = "Зерновой прицеп на 12 000 л."
                    },
                    new MachineDefinition
                    {
                        Id = "plow", DisplayName = "Плуг", Category = "Implement",
                        ModelPath = "Models/Vehicles/Plow", Price = 9000, OwnedAtStart = true,
                        Operation = 0, WorkingWidth = 3f, WorkOffset = 1.35f,
                        Description = "Вспашка полосой 3 м."
                    },
                    new MachineDefinition
                    {
                        Id = "seeder", DisplayName = "Сеялка", Category = "Implement",
                        ModelPath = "Models/Vehicles/Seeder", Price = 16000, OwnedAtStart = true,
                        Operation = 1, WorkingWidth = 4f, WorkOffset = 1.3f,
                        Description = "Посев полосой 4 м."
                    },
                    new MachineDefinition
                    {
                        Id = "spreader", DisplayName = "Разбрасыватель", Category = "Implement",
                        ModelPath = "Models/Vehicles/Spreader", Price = 12000, OwnedAtStart = true,
                        Operation = 2, WorkingWidth = 12f, WorkOffset = 1.15f,
                        Description = "Удобрение полосой 12 м."
                    }
                }
            };
        }
    }
}
