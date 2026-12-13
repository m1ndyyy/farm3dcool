using System;
using System.Collections.Generic;
using Farm3D.Economy;
using Farm3D.Fields;
using Farm3D.Integration;
using Farm3D.Player;
using Farm3D.UI;
using Farm3D.Vehicles;
using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// References to the runtime systems of one game session.
    /// </summary>
    public sealed class GameContext : IDisposable
    {
        public GameConfig Config;
        public GameClock Clock;
        public CropDatabase Crops;
        public FieldManager Fields;
        public Wallet Wallet;
        public FinanceSystem Finance;
        public LoanSystem Loan;
        public LandSystem Land;
        public CargoHold Cargo;
        public MarketSystem Market;
        public SellPoint SellPoint;
        public List<SellPoint> SellPoints = new List<SellPoint>(3);
        public GrainStorage Storage;
        public StoragePoint StoragePoint;
        public ShopPoint ShopPoint;
        public ServiceStation ServiceStation;
        public ShopSystem Shop;
        public SaveManager SaveManager;
        public FieldInteraction Interaction;
        public VehicleManager Vehicles;
        public EnvironmentSystem Environment;
        public AudioSystem Audio;
        public OnlineMarketBridge Online;
        public FarmRating Rating;
        public Transform Root;
        public Transform World;
        public PlayerController Player;
        public CameraRig Camera;
        public UIManager UI;

        /// <summary>Nearest sales point whose interaction radius covers a position.</summary>
        public SellPoint FindSalesPoint(Vector3 worldPosition, float rangeMultiplier = 2f)
        {
            SellPoint best = null;
            float bestDistance = float.MaxValue;
            float multiplier = Mathf.Max(0.1f, rangeMultiplier);

            for (int i = 0; i < SellPoints.Count; i++)
            {
                SellPoint point = SellPoints[i];
                if (point == null)
                {
                    continue;
                }

                Vector3 delta = worldPosition - point.transform.position;
                delta.y = 0f;
                float distance = delta.magnitude;
                if (distance <= point.Radius * multiplier && distance < bestDistance)
                {
                    best = point;
                    bestDistance = distance;
                }
            }

            return best;
        }

        public SellPoint GetSalesPoint(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            for (int i = 0; i < SellPoints.Count; i++)
            {
                SellPoint point = SellPoints[i];
                if (point != null && string.Equals(point.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return point;
                }
            }

            return null;
        }

        public void Dispose()
        {
            Fields?.Dispose();
            Market?.Dispose();
            Loan?.Dispose();

            SellPoint = null;
            SellPoints?.Clear();
            SellPoints = null;
            Storage = null;
            StoragePoint = null;
            ShopPoint = null;
            ServiceStation = null;
            Shop = null;
            SaveManager = null;
            Interaction = null;
            Vehicles = null;
            Environment = null;
            Audio = null;
            Online = null;
            Rating = null;
            Fields = null;
            Market = null;
            Finance = null;
            Loan = null;
            Land = null;
            Cargo = null;
            Wallet = null;
            Crops = null;
            Clock = null;
            Config = null;
            World = null;
            Player = null;
            Camera = null;
            UI = null;
            Root = null;
        }
    }
}
