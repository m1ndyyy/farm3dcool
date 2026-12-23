using System;
using System.Collections.Generic;
using Farm3D.Fields;

namespace Farm3D.Core
{
    /// <summary>
    /// JSON DTO for one save slot. JsonUtility serializes public fields only,
    /// so every nested state object is a plain [Serializable] class.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public int Version = SaveSystem.CurrentVersion;
        public int Slot;
        public string SavedAtUtc;

        /// <summary>
        /// Format version found in the file before migration. Not serialized,
        /// so a round-trip write always stamps the current format.
        /// </summary>
        [NonSerialized]
        public int SourceVersion = SaveSystem.CurrentVersion;

        public ClockSaveData Clock;
        public int Money;
        public int DrawCount;
        public int LastPrize;
        public string LastVehicle;
        public MarketSaveData Market;
        public List<FieldSaveData> Fields = new List<FieldSaveData>();
        public List<string> OwnedFieldIds = new List<string>();
        public LoanSaveData Loan;
        public FinanceSaveData Finance;
        public CargoSaveData PlayerCargo;
        public StorageSaveData Storage;
        public SalesSaveData Sales;
        public VehiclesSaveData Vehicles;
        public PlayerSaveData Player;
        public CameraSaveData Camera;

        public int SelectedImplementIndex;
        public int SelectedCropIndex;
    }

    [Serializable]
    public sealed class ClockSaveData
    {
        public int Year = 1;
        public int Month = 3;
        public int Day = 1;
        public float Hour = 6f;
        public float TimeScale = 1f;
    }

    [Serializable]
    public sealed class CargoEntry
    {
        public string CropId;
        public float Liters;

        public CargoEntry()
        {
        }

        public CargoEntry(string cropId, float liters)
        {
            CropId = cropId;
            Liters = liters;
        }
    }

    [Serializable]
    public sealed class CargoSaveData
    {
        public List<CargoEntry> Entries = new List<CargoEntry>();
    }

    [Serializable]
    public sealed class StorageSaveData
    {
        public List<CargoEntry> Entries = new List<CargoEntry>();
    }

    [Serializable]
    public sealed class SalesPointSaveData
    {
        public string Id;
        public List<CargoEntry> SoldToday = new List<CargoEntry>();
    }

    [Serializable]
    public sealed class SalesSaveData
    {
        public List<SalesPointSaveData> Points = new List<SalesPointSaveData>();
    }

    [Serializable]
    public sealed class FieldSaveData
    {
        public string Id;
        public List<FieldCell> Cells = new List<FieldCell>();
    }

    [Serializable]
    public sealed class MarketCropSaveData
    {
        public string Id;
        public float Multiplier = 1f;
        public List<float> History = new List<float>();
    }

    [Serializable]
    public sealed class MarketSaveData
    {
        public List<MarketCropSaveData> Crops = new List<MarketCropSaveData>();
    }

    [Serializable]
    public sealed class LoanSaveData
    {
        public int Debt;
        public int TotalInterest;
    }

    [Serializable]
    public sealed class FinanceCategorySaveData
    {
        public string Category;
        public int Income;
        public int Expense;
    }

    [Serializable]
    public sealed class FinanceDaySaveData
    {
        public int Year = 1;
        public int Month = 3;
        public int Day = 1;
        public int Income;
        public int Expense;
    }

    [Serializable]
    public sealed class FinanceSaveData
    {
        public int TotalIncome;
        public int TotalExpense;
        public List<FinanceCategorySaveData> Categories = new List<FinanceCategorySaveData>();
        public List<FinanceDaySaveData> Days = new List<FinanceDaySaveData>();
    }

    [Serializable]
    public sealed class VehicleSaveData
    {
        public string Kind;
        public string Id;
        public string DisplayName;
        public float X;
        public float Z;
        public float Yaw;
        public float Fuel;
        public float Wear;
        public int AttachedTractor = -1;
        public CargoSaveData Cargo;
    }

    [Serializable]
    public sealed class ImplementSaveData
    {
        public string Id;
        public float X;
        public float Z;
        public float Yaw;
        public int AttachedTractor = -1;
    }

    [Serializable]
    public sealed class VehiclesSaveData
    {
        public List<VehicleSaveData> Vehicles = new List<VehicleSaveData>();
        public List<string> ImplementIds = new List<string>();
        public List<ImplementSaveData> Implements = new List<ImplementSaveData>();
        public int SelectedImplementIndex;
        public int SelectedCropIndex;
        public string ActiveKind = string.Empty;
        public int ActiveIndex = -1;
    }

    [Serializable]
    public sealed class PlayerSaveData
    {
        public float X;
        public float Y = 0.2f;
        public float Z = -75f;
        public float Yaw;
        public bool InVehicle;
    }

    [Serializable]
    public sealed class CameraSaveData
    {
        public float Yaw = 45f;
        public float Zoom = 14f;
    }

    /// <summary>Lightweight slot description for the save/load panel.</summary>
    public sealed class SaveSlotInfo
    {
        public bool Exists;
        public int Slot;
        public string Summary = "пусто";
        public string SavedAt = string.Empty;
        public string SavedAtUtc = string.Empty;
        public int Money;

        /// <summary>Format written to disk (after migration for old files).</summary>
        public int Version;

        /// <summary>Format read from disk before migration.</summary>
        public int SourceVersion;

        public float StorageLiters;
        public float SalesLiters;
        public int Debt;
        public int OwnedFields;

        public bool IsLegacy => SourceVersion > 0 && SourceVersion < SaveSystem.CurrentVersion;

        public string VersionLabel => IsLegacy
            ? "v" + SourceVersion + " → v" + SaveSystem.CurrentVersion
            : "v" + System.Math.Max(1, Version);
    }
}
