using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Farm3D.Economy;
using Farm3D.Fields;
using Farm3D.Vehicles;
using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// JSON save files with three manual slots plus an autosave. Writes are
    /// atomic through a temporary file and keep the previous version as .bak.
    /// </summary>
    public static class SaveSystem
    {
        public const int CurrentVersion = 3;
        public const int AutoSlot = 0;
        public const int FirstManualSlot = 1;
        public const int LastManualSlot = 3;

        private static string _rootOverride;

        /// <summary>Tests point this at a temporary folder so real saves stay intact.</summary>
        public static string RootOverride
        {
            get => _rootOverride;
            set => _rootOverride = string.IsNullOrWhiteSpace(value) ? null : value;
        }

        public static string RootDirectory =>
            _rootOverride ?? Path.Combine(Application.persistentDataPath, "saves");

        public static string SlotPath(int slot)
        {
            string file = slot == AutoSlot ? "autosave.json" : "slot" + slot + ".json";
            return Path.Combine(RootDirectory, file);
        }

        public static string BackupPath(int slot)
        {
            return SlotPath(slot) + ".bak";
        }

        public static bool IsValidSlot(int slot)
        {
            return slot == AutoSlot || (slot >= FirstManualSlot && slot <= LastManualSlot);
        }

        /// <summary>Builds a complete snapshot of the live game session.</summary>
        public static SaveData Capture(GameContext context)
        {
            if (context == null)
            {
                return null;
            }

            ClockSaveData clock = context.Clock != null
                ? context.Clock.Capture()
                : new ClockSaveData();
            if (clock.TimeScale <= 0f)
            {
                // Panels pause the clock by setting Scale 0; saves must stay playable.
                clock.TimeScale = 1f;
            }

            var data = new SaveData
            {
                Version = CurrentVersion,
                SavedAtUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                Clock = clock,
                Money = context.Wallet != null ? context.Wallet.Money : 0,
                Market = context.Market != null ? context.Market.Capture() : new MarketSaveData(),
                Fields = context.Fields != null ? context.Fields.Capture() : new List<FieldSaveData>(),
                OwnedFieldIds = context.Land != null
                    ? context.Land.CaptureOwnedIds()
                    : new List<string>(),
                Loan = context.Loan != null ? context.Loan.Capture() : new LoanSaveData(),
                Finance = context.Finance != null ? context.Finance.Capture() : new FinanceSaveData(),
                PlayerCargo = context.Cargo != null ? context.Cargo.Capture() : new CargoSaveData(),
                Storage = context.Storage != null ? context.Storage.Capture() : new StorageSaveData(),
                Sales = CaptureSales(context),
                Vehicles = context.Vehicles != null ? context.Vehicles.Capture() : new VehiclesSaveData(),
                Camera = context.Camera != null
                    ? new CameraSaveData { Yaw = context.Camera.Yaw, Zoom = context.Camera.Zoom }
                    : new CameraSaveData(),
                SelectedImplementIndex = context.Vehicles != null
                    ? context.Vehicles.SelectedImplementIndex
                    : 0,
                SelectedCropIndex = context.Vehicles != null
                    ? context.Vehicles.SelectedCropIndex
                    : context.Interaction != null
                        ? context.Interaction.SelectedCropIndex
                        : 0
            };

            if (context.Player != null)
            {
                Vector3 position = context.Player.transform.position;
                data.Player = new PlayerSaveData
                {
                    X = position.x,
                    Y = position.y,
                    Z = position.z,
                    Yaw = context.Player.transform.eulerAngles.y,
                    InVehicle = context.Vehicles != null && context.Vehicles.IsDriving
                };
            }

            return data;
        }

        private static SalesSaveData CaptureSales(GameContext context)
        {
            var data = new SalesSaveData();
            if (context.SellPoints == null)
            {
                return data;
            }

            for (int i = 0; i < context.SellPoints.Count; i++)
            {
                SellPoint point = context.SellPoints[i];
                if (point != null)
                {
                    data.Points.Add(point.CaptureSales());
                }
            }

            return data;
        }

        public static bool Write(int slot, SaveData data, out string error)
        {
            error = null;

            if (data == null)
            {
                error = "Нет данных для сохранения.";
                return false;
            }

            if (!IsValidSlot(slot))
            {
                error = "Неверный слот сохранения.";
                return false;
            }

            string path = SlotPath(slot);
            string backup = BackupPath(slot);
            string temporary = path + ".tmp";

            try
            {
                Directory.CreateDirectory(RootDirectory);
                data.Version = CurrentVersion;
                data.Slot = slot;
                if (string.IsNullOrEmpty(data.SavedAtUtc))
                {
                    data.SavedAtUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
                }

                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(temporary, json, new UTF8Encoding(false));

                if (File.Exists(path))
                {
                    if (File.Exists(backup))
                    {
                        File.Delete(backup);
                    }

                    try
                    {
                        File.Replace(temporary, path, backup);
                    }
                    catch (PlatformNotSupportedException)
                    {
                        File.Copy(path, backup, true);
                        File.Delete(path);
                        File.Move(temporary, path);
                    }
                }
                else
                {
                    File.Move(temporary, path);
                }

                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                TryDelete(temporary);
                Debug.LogWarning("Farm3D: save failed for slot " + slot + ": " + exception);
                return false;
            }
        }

        public static SaveData Read(int slot, out string error)
        {
            error = null;

            if (!IsValidSlot(slot))
            {
                error = "Неверный слот сохранения.";
                return null;
            }

            string path = SlotPath(slot);
            SaveData data = ReadFile(path, out string mainError);
            if (data != null)
            {
                return data;
            }

            string backup = BackupPath(slot);
            data = ReadFile(backup, out string backupError);
            if (data != null)
            {
                Debug.LogWarning("Farm3D: restored save slot " + slot + " from .bak.");
                return data;
            }

            error = mainError ?? backupError ?? "Сохранение не найдено.";
            return null;
        }

        public static SaveSlotInfo GetInfo(int slot)
        {
            var info = new SaveSlotInfo();
            SaveData data = Read(slot, out _);
            if (data == null)
            {
                return info;
            }

            info.Exists = true;
            info.Money = data.Money;

            if (data.Clock != null)
            {
                info.Summary = Format.Money(data.Money)
                               + " · Год " + data.Clock.Year
                               + " · " + data.Clock.Day.ToString("00") + " "
                               + GameClock.MonthNameFor(data.Clock.Month)
                               + " · " + Mathf.FloorToInt(data.Clock.Hour).ToString("00") + ":00";
            }
            else
            {
                info.Summary = Format.Money(data.Money);
            }

            if (DateTime.TryParse(
                    data.SavedAtUtc,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out DateTime savedAt))
            {
                info.SavedAt = savedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
            }

            return info;
        }

        public static bool Delete(int slot)
        {
            if (!IsValidSlot(slot))
            {
                return false;
            }

            TryDelete(SlotPath(slot));
            TryDelete(BackupPath(slot));
            return true;
        }

        public static void ResetRootOverride()
        {
            _rootOverride = null;
        }

        private static SaveData ReadFile(string path, out string error)
        {
            error = null;

            try
            {
                if (!File.Exists(path))
                {
                    return null;
                }

                string json = File.ReadAllText(path, Encoding.UTF8);
                SaveData data = JsonUtility.FromJson<SaveData>(json);
                if (data == null)
                {
                    error = "Пустой или повреждённый файл сохранения.";
                    return null;
                }

                if (data.Version > CurrentVersion)
                {
                    error = "Сохранение создано более новой версией игры.";
                    return null;
                }

                EnsureDefaults(data);
                return data;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                Debug.LogWarning("Farm3D: could not read save " + path + ": " + exception);
                return null;
            }
        }

        private static void EnsureDefaults(SaveData data)
        {
            if (data.Version <= 0)
            {
                data.Version = 1;
            }

            data.Clock ??= new ClockSaveData();
            data.Market ??= new MarketSaveData();
            data.Fields ??= new List<FieldSaveData>();
            data.OwnedFieldIds ??= new List<string>();
            data.Loan ??= new LoanSaveData();
            data.Finance ??= new FinanceSaveData();
            data.PlayerCargo ??= new CargoSaveData();
            data.Storage ??= new StorageSaveData();
            data.Sales ??= new SalesSaveData();
            data.Vehicles ??= new VehiclesSaveData();
            data.Player ??= new PlayerSaveData();
            data.Camera ??= new CameraSaveData();

            data.Market.Crops ??= new List<MarketCropSaveData>();
            data.Finance.Categories ??= new List<FinanceCategorySaveData>();
            data.Finance.Days ??= new List<FinanceDaySaveData>();
            data.PlayerCargo.Entries ??= new List<CargoEntry>();
            data.Storage.Entries ??= new List<CargoEntry>();
            data.Sales.Points ??= new List<SalesPointSaveData>();
            data.Vehicles.Vehicles ??= new List<VehicleSaveData>();
            data.Vehicles.ImplementIds ??= new List<string>();

            for (int i = 0; i < data.Sales.Points.Count; i++)
            {
                data.Sales.Points[i] ??= new SalesPointSaveData();
                data.Sales.Points[i].SoldToday ??= new List<CargoEntry>();
            }

            for (int i = 0; i < data.Fields.Count; i++)
            {
                data.Fields[i] ??= new FieldSaveData();
                data.Fields[i].Cells ??= new List<FieldCell>();
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Farm3D: could not delete " + path + ": " + exception.Message);
            }
        }
    }
}
