using Farm3D.Economy;
using Farm3D.Fields;
using Farm3D.Player;
using Farm3D.UI;
using Farm3D.Vehicles;
using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Static facade for the current game session.
    /// Systems are created once by Bootstrap and accessed through Game.Context.
    /// </summary>
    public static class Game
    {
        public static GameContext Context { get; private set; }
        public static bool Ready { get; private set; }

        /// <summary>
        /// Uncapped frame rate and VSync off, as requested. Called from
        /// Bootstrap and from the smoke test so the setting is verified.
        /// </summary>
        public static void ConfigureRuntime()
        {
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
            QualitySettings.shadowDistance = 120f;
        }

        public static void Create()
        {
            if (Context != null && Context.Root != null)
            {
                return;
            }

            ConfigureRuntime();

            Context = null;
            Ready = false;

            var root = new GameObject("GameRoot");
            var context = new GameContext
            {
                Root = root.transform
            };

            context.Config = GameConfig.Load();
            context.Clock = new GameClock(context.Config);
            context.Crops = CropDatabase.Load();

            context.World = WorldBuilder.Build(context.Root);
            context.Fields = FieldManager.Create(
                context.Root,
                context.Config,
                context.Clock,
                context.Crops);

            context.Wallet = new Wallet(context.Config.StartingMoney);
            context.Market = new MarketSystem(
                context.Crops,
                context.Clock,
                context.Config.MarketDailyDrift);
            context.Cargo = new CargoHold(context.Config.StorageCapacityL);

            context.Player = PlayerFactory.Create(context.Root, new Vector3(0f, 0.2f, -75f));
            context.Camera = CameraRig.Create(context.Root, context.Player.transform);
            context.Player.Initialize(context.Camera);
            context.UI = UIManager.Create(context.Root);

            var clockGo = new GameObject("Game Clock");
            clockGo.transform.SetParent(context.Root, false);
            clockGo.AddComponent<GameClockRunner>().Initialize(context.Clock);

            context.SellPoint = SellPoint.Create(
                context.Root,
                context.Config,
                context.Wallet,
                context.Cargo,
                context.Market,
                context.Crops,
                context.Player.transform);

            context.Interaction = FieldInteraction.Create(
                context.Root,
                context.Config,
                context.Clock,
                context.Crops,
                context.Wallet,
                context.Cargo,
                context.Camera.Camera,
                context.UI.Hud);

            context.Vehicles = VehicleManager.Create(context);
            context.Shop = ShopSystem.Create(context);
            context.ShopPoint = ShopPoint.Create(context, new Vector3(10f, 0f, -88f));
            context.SaveManager = SaveManager.Create(context.Root, context);

            Context = context;
            Ready = true;
            context.UI.Hud.RefreshNow();
        }

        /// <summary>
        /// Restores a complete snapshot into the live session without
        /// rebuilding the world. Used by SaveManager and the smoke test.
        /// </summary>
        public static bool Load(SaveData data)
        {
            GameContext context = Context;
            if (context == null || data == null)
            {
                return false;
            }

            context.Clock?.Restore(data.Clock);
            context.Wallet?.Restore(data.Money);
            context.Market?.Restore(data.Market);
            context.Fields?.Restore(data.Fields);
            context.Cargo?.Restore(data.PlayerCargo);
            context.Vehicles?.Restore(data.Vehicles);

            if (context.Player != null)
            {
                PlayerSaveData player = data.Player ?? new PlayerSaveData();
                context.Player.transform.position = new Vector3(player.X, player.Y, player.Z);
                context.Player.transform.rotation = Quaternion.Euler(0f, player.Yaw, 0f);
            }

            CameraSaveData camera = data.Camera ?? new CameraSaveData();
            context.Camera?.Restore(camera.Yaw, camera.Zoom);
            context.Interaction?.SetSelectedCropIndex(data.SelectedCropIndex);
            context.UI?.Hud?.RefreshNow();
            context.UI?.Panels?.RefreshAll();
            return true;
        }

        public static void Shutdown()
        {
            GameContext context = Context;
            Context = null;
            Ready = false;

            if (context == null)
            {
                return;
            }

            Transform root = context.Root;
            context.Dispose();

            if (root != null)
            {
                RuntimeUtility.Destroy(root.gameObject);
            }
        }
    }
}
