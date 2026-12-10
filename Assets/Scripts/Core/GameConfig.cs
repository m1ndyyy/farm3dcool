using System;
using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Economy, time and field settings loaded from Resources/Data/economy.json.
    /// Defaults keep the game playable if the file is missing.
    /// </summary>
    [Serializable]
    public sealed class GameConfig
    {
        public int StartingMoney = 25000;
        public int StorageCapacityL = 50000;
        public int SiloCapacityL = 200000;
        public int LandPricePerHectare = 60000;
        public int LoanLimit = 100000;
        public float LoanDailyInterestRate = 0.005f;
        public float MarketMultiplier = 0.9f;
        public float MarketDailyDrift = 0.03f;
        public float SeedCostMultiplier = 1f;
        public float FertilizerCostPerCell = 0.19f;
        public float SecondsPerHour = 120f;
        public int DaysPerMonth = 30;
        public int StartYear = 1;
        public int StartMonth = 3;
        public int StartDay = 1;
        public float StartHour = 10f;
        // Hand tools work on a single 2 m cell under the cursor, so manual
        // plowing only touches the ground the player actually points at.
        public int BrushRadiusCells = 0;
        public int HarvestBrushRadiusCells = 1;
        public float CellSizeMeters = 2f;
        public float SellPointX = 0f;
        public float SellPointZ = -85f;
        public float SellPointRadius = 6f;

        public static GameConfig Load()
        {
            TextAsset asset = Resources.Load<TextAsset>("Data/economy");
            if (asset == null)
            {
                Debug.LogWarning("Farm3D: Data/economy.json is missing, using defaults.");
                return new GameConfig();
            }

            GameConfig config = JsonUtility.FromJson<GameConfig>(asset.text);
            if (config == null)
            {
                Debug.LogError("Farm3D: failed to parse Data/economy.json, using defaults.");
                return new GameConfig();
            }

            config.Clamp();
            return config;
        }

        private void Clamp()
        {
            StartingMoney = Mathf.Max(0, StartingMoney);
            StorageCapacityL = Mathf.Max(1000, StorageCapacityL);
            SiloCapacityL = Mathf.Clamp(SiloCapacityL, 10000, 2000000);
            LandPricePerHectare = Mathf.Clamp(LandPricePerHectare, 0, 1000000);
            LoanLimit = Mathf.Clamp(LoanLimit, 0, 10000000);
            LoanDailyInterestRate = Mathf.Clamp(LoanDailyInterestRate, 0f, 0.2f);
            MarketMultiplier = Mathf.Clamp(MarketMultiplier, 0.1f, 2f);
            MarketDailyDrift = Mathf.Clamp(MarketDailyDrift, 0f, 0.2f);
            SeedCostMultiplier = Mathf.Clamp(SeedCostMultiplier, 0f, 5f);
            FertilizerCostPerCell = Mathf.Clamp(FertilizerCostPerCell, 0f, 100f);
            SecondsPerHour = Mathf.Max(0.5f, SecondsPerHour);
            DaysPerMonth = Mathf.Clamp(DaysPerMonth, 1, 90);
            StartYear = Mathf.Max(1, StartYear);
            StartMonth = Mathf.Clamp(StartMonth, 1, 12);
            StartDay = Mathf.Clamp(StartDay, 1, DaysPerMonth);
            StartHour = Mathf.Clamp(StartHour, 0f, 23.99f);
            BrushRadiusCells = Mathf.Clamp(BrushRadiusCells, 0, 5);
            HarvestBrushRadiusCells = Mathf.Clamp(HarvestBrushRadiusCells, 0, 5);
            CellSizeMeters = Mathf.Clamp(CellSizeMeters, 1f, 10f);
            SellPointRadius = Mathf.Clamp(SellPointRadius, 2f, 20f);
        }
    }
}
