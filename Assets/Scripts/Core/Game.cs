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
    /// Static facade for the current game session.
    /// Systems are created once by Bootstrap and accessed through Game.Context.
    /// </summary>
    public static class Game
    {
        public const string EditorPreviewRootName = "GameRoot (Editor Preview)";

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

            // Vehicles are moved by transforms, so solver contact with loose
            // props would shove them unrealistically. PushUtility handles the
            // impact explicitly; layer separation keeps the arcade mass model.
            Physics.IgnoreLayerCollision(
                VehicleController.VehicleLayer,
                MassBody.PushableLayer,
                true);

            // Trailers and implements live on a separate attachment layer.
            // Unlike the vehicle chassis, they still collide with loose props,
            // so a hitched trailer keeps sweeping crates and bales aside.
            Physics.IgnoreLayerCollision(
                VehicleController.AttachmentLayer,
                MassBody.PushableLayer,
                false);
            Physics.IgnoreLayerCollision(
                VehicleController.VehicleLayer,
                VehicleController.AttachmentLayer,
                false);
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

            // Sheds fade their roof while the camera stands inside, so parked
            // machines stay visible. Shop hangars configure themselves; this
            // call also covers buildings added by hand in the scene.
            HangarRoofFade.AttachToScene();
            context.Fields = FieldManager.Create(
                context.Root,
                context.Config,
                context.Clock,
                context.Crops);

            context.Wallet = new Wallet(context.Config.StartingMoney);
            context.Finance = new FinanceSystem(context.Clock);
            context.Market = new MarketSystem(
                context.Crops,
                context.Clock,
                context.Config.MarketDailyDrift);
            context.Cargo = new CargoHold(context.Config.StorageCapacityL);

            context.Player = PlayerFactory.Create(context.Root, new Vector3(52f, 0.2f, -87f));
            context.Camera = CameraRig.Create(context.Root, context.Player.transform);
            context.Player.Initialize(context.Camera);
            context.UI = UIManager.Create(context.Root);

            context.Loan = new LoanSystem(
                context.Wallet,
                context.Finance,
                context.Clock,
                context.UI.Hud,
                context.Config.LoanLimit,
                context.Config.LoanDailyInterestRate);
            context.Land = new LandSystem(
                context.Root,
                context.Fields,
                context.Wallet,
                context.Finance,
                context.UI.Hud,
                context.Config.LandPricePerHectare);

            var clockGo = new GameObject("Game Clock");
            clockGo.transform.SetParent(context.Root, false);
            clockGo.AddComponent<GameClockRunner>().Initialize(context.Clock);

            context.Storage = new GrainStorage(context.Config.SiloCapacityL);
            SalesPointDefinition[] salesNetwork = SellPoint.CreateNetwork(context.Config);
            for (int i = 0; i < salesNetwork.Length; i++)
            {
                context.SellPoints.Add(SellPoint.Create(
                    context.Root,
                    salesNetwork[i],
                    context.Config,
                    context.Wallet,
                    context.Cargo,
                    context.Market,
                    context.Crops,
                    context.Player.transform,
                    context.Clock));
            }

            context.SellPoint = context.SellPoints.Count > 0 ? context.SellPoints[0] : null;
            context.StoragePoint = StoragePoint.Create(
                context.Root,
                context.Storage,
                context.Cargo,
                context.Player.transform,
                new Vector3(18f, 0f, -90f),
                8f);

            context.Interaction = FieldInteraction.Create(
                context.Root,
                context.Config,
                context.Clock,
                context.Crops,
                context.Wallet,
                context.Cargo,
                context.Camera.Camera,
                context.UI.Hud,
                context.Player.transform);

            context.Vehicles = VehicleManager.Create(context);
            context.Shop = ShopSystem.Create(context);
            context.ShopPoint = ShopPoint.Create(context, ShopArea.ShopPointPosition);
            context.ServiceStation = ServiceStation.Create(context, new Vector3(16f, 0f, -66f));
            context.Environment = EnvironmentSystem.Create(
                context.Root,
                context.World,
                context.Clock,
                context.Camera.Camera);

            // Sound is created after the world so the first frame already has
            // engine, weather and interface channels ready.
            context.Audio = AudioSystem.Create(context.Root);
            context.Rating = new GameObject("Farm Rating").AddComponent<FarmRating>();
            context.Rating.Initialize(context.Clock, context.Wallet);
            context.SaveManager = SaveManager.Create(context.Root, context);
            context.Online = OnlineMarketBridge.Create(context);

            Context = context;
            Ready = true;
            context.UI.Hud.RefreshNow();
            if (Application.isPlaying)
            {
                context.UI.Menu?.Show();
            }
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
            context.Shop?.RestoreDraws(data.DrawCount, data.LastPrize, data.LastVehicle);
            context.Market?.Restore(data.Market);
            context.Fields?.Restore(data.Fields);
            context.Land?.Restore(data.OwnedFieldIds, data.Version < 2);
            context.Loan?.Restore(data.Loan);
            context.Finance?.Restore(data.Finance);
            context.Cargo?.Restore(data.PlayerCargo);
            context.Storage?.Restore(data.Storage);
            RestoreSales(context, data.Sales);
            context.Vehicles?.Restore(data.Vehicles);
            context.Environment?.SnapLighting();

            if (context.Player != null
                && (context.Vehicles == null || !context.Vehicles.PlayerSeated))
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
            context.Online?.RequestSync();
            return true;
        }

        private static void RestoreSales(GameContext context, SalesSaveData data)
        {
            if (context == null || context.SellPoints == null)
            {
                return;
            }

            for (int i = 0; i < context.SellPoints.Count; i++)
            {
                SellPoint point = context.SellPoints[i];
                if (point == null)
                {
                    continue;
                }

                SalesPointSaveData saved = null;
                if (data != null && data.Points != null)
                {
                    for (int p = 0; p < data.Points.Count; p++)
                    {
                        SalesPointSaveData candidate = data.Points[p];
                        if (candidate != null
                            && string.Equals(candidate.Id, point.Id, StringComparison.OrdinalIgnoreCase))
                        {
                            saved = candidate;
                            break;
                        }
                    }
                }

                point.RestoreSales(saved);
            }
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

        /// <summary>
        /// Builds the same world in edit mode so the Main scene is populated as
        /// soon as it is opened, without waiting for Play. The preview is
        /// marked DontSave and is torn down before the live session starts.
        /// </summary>
        public static void BuildEditorPreview(bool force = false)
        {
            if (Application.isPlaying || (Application.isBatchMode && !force)
#if UNITY_EDITOR
                || UnityEditor.BuildPipeline.isBuildingPlayer
#endif
               )
            {
                return;
            }

            if (Context != null
                && Context.Root != null
                && Context.Root.name == EditorPreviewRootName)
            {
                return;
            }

            if (Context != null)
            {
                // A live or stale session from a no-domain-reload play mode
                // must not block rebuilding the editor preview.
                Shutdown();
            }

            DestroyEditorPreview();
            Create();

            if (Context != null && Context.Root != null)
            {
                Context.Root.name = EditorPreviewRootName;

                // hideFlags does not cascade: marking only the root left every
                // child (World, Farmstead, Loose Props...) saveable, so saving
                // the scene baked a stale copy of the world into Main.unity
                // and the live session then built a second world on top of it.
                Context.Root.gameObject.tag = "EditorOnly";
                SetPreviewHideFlags(Context.Root);
            }
        }

        private static void SetPreviewHideFlags(Transform node)
        {
            node.gameObject.hideFlags = HideFlags.DontSave;
            for (int i = 0; i < node.childCount; i++)
            {
                SetPreviewHideFlags(node.GetChild(i));
            }
        }

        public static void DestroyEditorPreview()
        {
            if (Context != null
                && Context.Root != null
                && Context.Root.name == EditorPreviewRootName)
            {
                GameContext context = Context;
                Transform root = context.Root;
                Context = null;
                Ready = false;
                context.Dispose();

                if (root != null)
                {
                    UnityEngine.Object.DestroyImmediate(root.gameObject);
                }

                return;
            }

            GameObject existing = GameObject.Find(EditorPreviewRootName);
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing);
            }
        }
    }
}
