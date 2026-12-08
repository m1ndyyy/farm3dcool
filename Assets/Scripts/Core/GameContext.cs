using System;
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
        public ShopPoint ShopPoint;
        public ServiceStation ServiceStation;
        public ShopSystem Shop;
        public SaveManager SaveManager;
        public FieldInteraction Interaction;
        public VehicleManager Vehicles;
        public EnvironmentSystem Environment;
        public OnlineMarketBridge Online;
        public FarmRating Rating;
        public Transform Root;
        public Transform World;
        public PlayerController Player;
        public CameraRig Camera;
        public UIManager UI;

        public void Dispose()
        {
            Fields?.Dispose();
            Market?.Dispose();
            Loan?.Dispose();

            SellPoint = null;
            ShopPoint = null;
            ServiceStation = null;
            Shop = null;
            SaveManager = null;
            Interaction = null;
            Vehicles = null;
            Environment = null;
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
