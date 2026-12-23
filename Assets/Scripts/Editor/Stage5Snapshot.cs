using System;
using System.IO;
using Farm3D.Core;
using Farm3D.Economy;
using Farm3D.Fields;
using Farm3D.UI;
using Farm3D.Vehicles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Farm3D.Editor
{
    /// <summary>
    /// Renders Stage 5 interface screenshots without entering Play mode.
    /// The overlay canvas is temporarily switched to a screen-space camera so
    /// a render texture can capture the uGUI panels in batch mode.
    /// </summary>
    public static class Stage5Snapshot
    {
        private const int Width = 1600;
        private const int Height = 900;

        [MenuItem("Tools/Farm3D/Capture Stage 5 Screenshots")]
        public static void Capture()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            Game.Create();

            GameContext context = Game.Context;
            if (context == null || context.UI == null || context.UI.Panels == null)
            {
                throw new Exception("Stage 5 snapshot: game context is missing.");
            }

            string saveRoot = Path.Combine(
                Path.GetTempPath(),
                "farm3d_snapshot_" + Guid.NewGuid().ToString("N"));
            SaveSystem.RootOverride = saveRoot;

            Canvas canvas = context.UI.GetComponent<Canvas>();
            CanvasScaler scaler = context.UI.GetComponent<CanvasScaler>();
            RenderMode previousMode = canvas.renderMode;
            Camera previousCamera = canvas.worldCamera;
            float previousPlaneDistance = canvas.planeDistance;
            float previousScaleFactor = scaler != null ? scaler.scaleFactor : 1f;

            var cameraGo = new GameObject("Stage 5 UI Camera");
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = Height / 2f / 100f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.10f, 0.14f, 0.18f);
            camera.cullingMask = 1 << 5;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            cameraGo.transform.rotation = Quaternion.identity;

            var renderTexture = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 4
            };

            camera.targetTexture = renderTexture;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10f;
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                scaler.scaleFactor = 0.8333333f;
            }

            GamePanels panels = context.UI.Panels;
            CapturePanel(panels, GamePanel.Shop, camera, renderTexture, "Screenshots/stage5.png");
            CapturePanel(panels, GamePanel.Market, camera, renderTexture, "Screenshots/stage5_market.png");

            // Stage 7 warehouse page with a partially filled silo, so the
            // per-crop rows and both transfer actions are visible in the shot.
            if (context.Storage != null)
            {
                context.Storage.Restore(new StorageSaveData
                {
                    Entries = new System.Collections.Generic.List<CargoEntry>
                    {
                        new CargoEntry("wheat", 54000f),
                        new CargoEntry("corn", 18500f),
                        new CargoEntry("canola", 7200f)
                    }
                });

                // Stage 8 slot cards show the storage and daily-sales totals,
                // so seed both blocks before the snapshot saves are written.
                SellPoint mill = context.GetSalesPoint("mill");
                if (mill != null)
                {
                    mill.RestoreSales(new SalesPointSaveData
                    {
                        Id = "mill",
                        SoldToday = new System.Collections.Generic.List<CargoEntry>
                        {
                            new CargoEntry("wheat", 12500f)
                        }
                    });
                }

                SaveData saved = SaveSystem.Capture(context);
                if (saved != null)
                {
                    SaveSystem.Write(SaveSystem.AutoSlot, saved, out _);

                    saved.SavedAtUtc = DateTime.UtcNow.AddMinutes(-7).ToString("o");
                    SaveSystem.Write(1, saved, out _);

                    saved.SavedAtUtc = DateTime.UtcNow.AddMinutes(-41).ToString("o");
                    SaveSystem.Write(2, saved, out _);

                    saved.SavedAtUtc = DateTime.UtcNow.AddHours(-3).ToString("o");
                    SaveSystem.Write(3, saved, out _);
                }

                CapturePanel(panels, GamePanel.Warehouse, camera, renderTexture, "Screenshots/stage7_warehouse.png");
            }

            // Stage 8 save/load screen with four populated slots, storage and
            // sales summaries, the quick-slot picker and the autosave controls.
            CapturePanel(panels, GamePanel.Saves, camera, renderTexture, "Screenshots/stage8_saves.png");
            CapturePanel(panels, GamePanel.Saves, camera, renderTexture, "Screenshots/stage5_saves.png");
            CapturePanel(panels, GamePanel.Map, camera, renderTexture, "Screenshots/stage5_map.png");
            CapturePanel(panels, GamePanel.Calendar, camera, renderTexture, "Screenshots/stage5_time.png");

            // Stage 6 finance report: give the wallet a visible history so the
            // land, loan and interest lines are not all zero in the shot.
            if (context.Finance != null && context.Wallet != null)
            {
                context.Wallet.Add(50000);
                context.Finance.Income(FinanceCategory.Harvest, 50000);
                context.Wallet.Spend(28000);
                context.Finance.Expense(FinanceCategory.Land, 28000);
                CapturePanel(panels, GamePanel.Finance, camera, renderTexture, "Screenshots/stage6_finance.png");
            }

            panels.Close();

            CaptureHud(context, camera, renderTexture, "Screenshots/stage5_hud.png");

            VehicleController tractor = context.Vehicles != null ? context.Vehicles.Tractor : null;
            if (tractor != null)
            {
                context.Vehicles.Enter(tractor);
                for (int i = 0; i < 20; i++)
                {
                    tractor.Tick(0.1f, 0.85f, 0.35f);
                }

                context.UI.Hud.RefreshNow();
                CaptureHud(context, camera, renderTexture, "Screenshots/stage5_drive.png");
                context.Vehicles.ExitVehicle();
            }

            // Stage 7 sales network from above: the farm point, elevator and
            // windmill must read as three distinct destinations.
            Capture3DView(
                "Screenshots/stage7_sales.png",
                new Vector3(0f, 62f, -168f),
                new Vector3(0f, 0f, -108f),
                36f);

            // Windmill close-up: the door and blade face must point -X, i.e.
            // left when the player walks from the farm toward the sales row.
            Capture3DView(
                "Screenshots/stage7_mill.png",
                new Vector3(20f, 12f, -136f),
                new Vector3(40f, 4.5f, -120f),
                13f);

            // Grain-in-the-trailer view: half-full bed proves the cargo hold
            // drives the pile height, so the fill state is checked visually.
            TrailerController trailer = context.Vehicles != null ? context.Vehicles.Trailer : null;
            if (trailer != null && trailer.Cargo != null)
            {
                // The yard parking spot sits under the service station
                // canopy, so move the trailer to the open access road for
                // this close-up evidence shot.
                trailer.Teleport(new Vector3(0f, 0f, -40f), 0f);
                trailer.Cargo.Add("wheat", trailer.Cargo.CapacityL * 0.5f);
                // Focus on the actual bed centre and shoot from the west so
                // the service station canopy at +X never hides the pile.
                Vector3 focus = trailer.Grain != null
                    ? trailer.transform.TransformPoint(trailer.Grain.BedCenter)
                    : trailer.transform.position
                      + trailer.transform.forward * 3f
                      + Vector3.up * 0.9f;
                Capture3DView(
                    "Screenshots/stage5_grain.png",
                    focus + new Vector3(-6.5f, 7f, 6.5f),
                    focus,
                    4.2f);

                // HUD proof shot of the sale feedback: the "+N руб." flash
                // next to the wallet amount plus the sale toast.
                context.UI.Hud.ShowMoneyGain(12400);
                context.UI.Hud.ShowToast("Продано: Пшеница 6 000 л · +12 400 руб.");
                CaptureHud(context, camera, renderTexture, "Screenshots/stage5_sale.png");
            }

            // Stage 7 crop and unloading evidence: nine distinct plants in
            // ripe strips, five growth stages of wheat, the auger sliding out
            // of the hull, pouring into the trailer and hiding again.
            PrepareCropShowcase(context.Fields);

            FieldGrid varietyField = context.Fields != null
                ? context.Fields.GetById("C")
                : null;
            if (varietyField != null)
            {
                Vector3 focus = varietyField.Center + Vector3.up * 0.8f;
                Capture3DView(
                    "Screenshots/stage7_crops.png",
                    focus + new Vector3(0f, 26f, -46f),
                    focus,
                    22f);

                Vector3 closeFocus = new Vector3(
                    varietyField.Origin.x + 53.5f,
                    1f,
                    varietyField.Center.z);
                Capture3DView(
                    "Screenshots/stage7_crops_close.png",
                    closeFocus + new Vector3(8f, 3.5f, -12f),
                    closeFocus,
                    5.5f);
            }

            FieldGrid stageField = context.Fields != null
                ? context.Fields.GetById("D")
                : null;
            if (stageField != null)
            {
                Vector3 focus = stageField.Center + Vector3.up * 0.8f;
                Capture3DView(
                    "Screenshots/stage7_crop_stages.png",
                    focus + new Vector3(0f, 10f, -26f),
                    focus,
                    16f);
            }

            VehicleController combine = context.Vehicles != null
                ? context.Vehicles.Combine
                : null;
            CombineHarvester harvester = combine != null
                ? combine.GetComponent<CombineHarvester>()
                : null;
            if (harvester != null
                && harvester.Auger != null
                && context.Vehicles.Trailer != null)
            {
                harvester.Tank.Add("wheat", Mathf.Min(3000f, harvester.Tank.FreeLiters));
                context.Vehicles.PlaceTrailerNear(combine.transform.position);
                harvester.UnloadTo(context.Vehicles.Trailer);

                Vector3 focus = (combine.transform.position
                                 + context.Vehicles.Trailer.transform.position) * 0.5f
                                + Vector3.up * 1.3f;
                Vector3 cameraOffset = Quaternion.Euler(0f, 45f, 0f)
                                       * new Vector3(0f, 5f, -13f);

                // Partway through the lateral slide: the yellow pipe is coming
                // out of the hull instead of hanging along the flank.
                for (int i = 0; i < 6; i++)
                {
                    harvester.Auger.Tick(0.05f);
                }

                Capture3DView(
                    "Screenshots/stage7_auger_extend.png",
                    focus + cameraOffset,
                    focus,
                    6.5f);

                for (int i = 0; i < 14; i++)
                {
                    harvester.Auger.Tick(0.05f);
                }

                Capture3DView(
                    "Screenshots/stage7_auger.png",
                    focus + cameraOffset,
                    focus,
                    6.5f);

                for (int i = 0; i < 80; i++)
                {
                    harvester.Auger.Tick(0.05f);
                }

                Capture3DView(
                    "Screenshots/stage7_auger_stowed.png",
                    focus + cameraOffset,
                    focus,
                    6.5f);
            }

            canvas.renderMode = previousMode;
            canvas.worldCamera = previousCamera;
            canvas.planeDistance = previousPlaneDistance;
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.scaleFactor = previousScaleFactor;
            }

            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(renderTexture);
            UnityEngine.Object.DestroyImmediate(cameraGo);

            Game.Shutdown();
            SaveSystem.ResetRootOverride();

            try
            {
                if (Directory.Exists(saveRoot))
                {
                    Directory.Delete(saveRoot, true);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Stage 5 snapshot: could not clean save folder: " + exception.Message);
            }

            Debug.Log("FARM3D_STAGE5_SNAPSHOT_OK screen=" + Screen.width + "x" + Screen.height);
        }

        /// <summary>
        /// Sows demonstration strips without running the whole economy: field
        /// C gets one ripe column per crop, field D gets wheat columns at the
        /// five growth stages. This makes the plant meshes and the stage
        /// scaling visible in a single frame.
        /// </summary>
        // Batch-mode export. Bake the catalogue once so opening the shop needs no extra cameras.
        public static void CaptureMachineArt()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            const string folder = "Assets/Resources/UI/Machines";
            Directory.CreateDirectory(folder);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.gray;
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(45, -140, 0);
            sun.intensity = 1.15f;
            var camera = new GameObject("Preview").AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.allowHDR = false;
            var rt = new RenderTexture(256, 160, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            camera.targetTexture = rt;
            var image = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            var previous = RenderTexture.active;
            foreach (var machine in MachineCatalog.Load().Machines)
            {
                var root = new GameObject(machine.Id);
                var model = ModelLibrary.Attach(machine.ModelPath, root.transform);
                MachinePaint.Apply(model, machine.PaintHex);
                if (machine.IsCombine)
                {
                    var header = new GameObject("Combine Header").transform;
                    header.SetParent(root.transform, false);
                    header.localPosition = Vector3.forward * 0.1f;
                    header.localScale = new Vector3(machine.WorkingWidth / 6f, 1, 1);
                    MachinePaint.Apply(ModelLibrary.Attach("Models/Vehicles/CombineHeader", header), machine.PaintHex);
                    GrainAuger.Attach(root.AddComponent<VehicleController>(), model);
                }

                Bounds bounds = ModelLibrary.CalculateBounds(root);
                camera.transform.position = bounds.center + new Vector3(12, 6, 9);
                camera.transform.LookAt(bounds.center);
                float size = 0;
                foreach (Renderer part in root.GetComponentsInChildren<Renderer>())
                {
                    Bounds b = part.bounds;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x,
                            (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                        Vector3 p = camera.transform.InverseTransformPoint(corner);
                        size = Mathf.Max(size, Mathf.Abs(p.x) / camera.aspect, Mathf.Abs(p.y));
                    }
                }
                camera.orthographicSize = size * 1.04f;
                camera.Render();
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(folder, machine.Id + ".png"), image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(root);
            }
            RenderTexture.active = previous;
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
            UnityEngine.Object.DestroyImmediate(sun.gameObject);
            AssetDatabase.Refresh();
        }

        public static void CaptureInterface()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Game.Create();
            var context = Game.Context;
            var canvas = context.UI.GetComponent<Canvas>();
            var camera = context.Camera.Camera;
            var rt = new RenderTexture(Width, Height, 24) { antiAliasing = 4 };
            camera.targetTexture = rt;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = Width / 1920f;
            canvas.scaleFactor = Width / 1920f;
            context.Wallet.Add(100000000);
            context.UI.Menu.Show();
            Canvas.ForceUpdateCanvases();
            Capture(camera, rt, "Screenshots/ui-menu.png");
            context.UI.Menu.Hide();
            CaptureHud(context, camera, rt, "Screenshots/ui-farm.png");
            context.Vehicles.Enter(context.Vehicles.Combine);
            CaptureHud(context, camera, rt, "Screenshots/ui-drive.png");
            context.Vehicles.ExitVehicle();
            Physics.SyncTransforms();
            CapturePanel(context.UI.Panels, GamePanel.Shop, camera, rt, "Screenshots/ui-shop.png");
            CapturePanel(context.UI.Panels, GamePanel.Market, camera, rt, "Screenshots/ui-market.png");
            var marketScroll = context.UI.Panels.GetComponentInChildren<ScrollRect>();
            if (marketScroll != null)
            {
                marketScroll.verticalNormalizedPosition = 0;
                Canvas.ForceUpdateCanvases();
                Capture(camera, rt, "Screenshots/ui-market-bottom.png");
            }
            CapturePanel(context.UI.Panels, GamePanel.Saves, camera, rt, "Screenshots/ui-saves.png");
            CapturePanel(context.UI.Panels, GamePanel.Map, camera, rt, "Screenshots/ui-map.png");
            canvas.enabled = false;
            foreach (string id in new[] { "combine_blue", "combine_red", "combine_yellow" })
            {
                if (!context.Vehicles.Purchase(context.Shop.Catalog.Get(id), out string reason))
                    throw new Exception(reason);
            }
            var machine = context.Vehicles.Combines[0];
            machine.Teleport(new Vector3(0,0,25),0);
            context.Vehicles.Enter(machine);
            camera.transform.position = machine.transform.position + new Vector3(-11,7,9);
            camera.transform.LookAt(machine.transform.position + Vector3.up);
            camera.orthographicSize = 5.4f;
            Capture(camera, rt, "Screenshots/ui-combine.png");
            context.Vehicles.ExitVehicle();
            var target = IslandShape.CoastPoint(0.65f, 6);
            camera.transform.position = target + new Vector3(24, 21, 33);
            camera.transform.LookAt(target);
            camera.orthographicSize = 17;
            Capture(camera, rt, "Screenshots/ui-water.png");
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt);
            Game.Shutdown();
            SaveSystem.ResetRootOverride();
        }

        public static void CaptureCrops()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Game.Create();
            var fields = Game.Context.Fields;
            var field = fields.GetById("C");
            Vector3 swath = new Vector3(field.Origin.x + 5.5f, 0, field.Center.z + 15f);
            PrepareCropShowcase(fields, "grass", () =>
            {
                int cells = field.ApplyFootprint(FieldOperation.Harvest, swath, Vector3.forward, 5f, 12f, null, out _);
                Debug.Log("FARM3D_STUBBLE_CAPTURE cells=" + cells);
            });
            string[] cereals = { "wheat", "barley", "oats" };
            for (int i = 0; i < cereals.Length; i++)
            {
                var head = new Vector3(field.Origin.x + 5.5f + 8.5f * i, .74f, field.Center.z);
                Capture3DView("Screenshots/" + cereals[i] + ".png", head + new Vector3(3,4,-12), head, 1.17f);
            }
            var overview = new Vector3(field.Origin.x + 14f, .65f, field.Center.z);
            Capture3DView("Screenshots/cereals.png", overview + new Vector3(0,20,-21), overview, 6.7f);
            var focus = new Vector3(field.Origin.x + 39.5f, 1.15f, field.Center.z);
            Capture3DView("Screenshots/corn.png", focus + new Vector3(5,5,-12), focus, 2.45f);
            focus.x += 16f;
            Capture3DView("Screenshots/flowers.png", focus + new Vector3(5,8,-12), focus, 4f);
            Capture3DView("Screenshots/cultures.png", field.Center + new Vector3(0,30,-32), field.Center, 23f);
            var potatoes = fields.GetById("D");

            focus = new Vector3(potatoes.Origin.x + 5.5f, .28f, potatoes.Center.z);
            Capture3DView("Screenshots/potatoes.png", focus + new Vector3(5,7,-10), focus, 1.45f);
            focus = swath + new Vector3(1.7f, .22f, 0);
            Capture3DView("Screenshots/stubble.png", focus + new Vector3(4,8,-12), focus, 2.4f);
            Game.Shutdown();
        }

        private static void PrepareCropShowcase(FieldManager fields, string stageCrop = "wheat", Action beforeDraw = null)
        {
            if (fields == null)
            {
                return;
            }

            FieldGrid varieties = fields.GetById("C");
            if (varieties != null)
            {
                varieties.Apply(
                    FieldOperation.Plow,
                    varieties.CellsX / 2,
                    varieties.CellsZ / 2,
                    Mathf.Max(varieties.CellsX, varieties.CellsZ),
                    null,
                    out _);

                string[] cropIds =
                {
                    "wheat", "barley", "oats", "canola", "corn",
                    "sorghum", "sunflower", "soy", "beet"
                };

                for (int i = 0; i < cropIds.Length; i++)
                {
                    var center = new Vector3(
                        varieties.Origin.x + 5.5f + i * 8.5f,
                        0f,
                        varieties.Center.z);
                    varieties.ApplyFootprint(
                        FieldOperation.Sow,
                        center,
                        Vector3.forward,
                        7.5f,
                        varieties.Depth,
                        cropIds[i],
                        out _);
                }

                varieties.Grow(240f);
            }

            FieldGrid stages = fields.GetById("D");
            if (stages != null)
            {
                stages.Apply(
                    FieldOperation.Plow,
                    stages.CellsX / 2,
                    stages.CellsZ / 2,
                    Mathf.Max(stages.CellsX, stages.CellsZ),
                    null,
                    out _);

                for (int i = 0; i < 5; i++)
                {
                    var center = new Vector3(
                        stages.Origin.x + 5.5f + i * 12f,
                        0f,
                        stages.Center.z);
                    stages.ApplyFootprint(
                        FieldOperation.Sow,
                        center,
                        Vector3.forward,
                        11f,
                        stages.Depth,
                        stageCrop,
                        out _);

                    // Sow the next column after each 18 h tick: the first
                    // column ends ripe and the last one is a fresh sprout.
                    if (i < 4)
                    {
                        stages.Grow(18f);
                    }
                }
            }

            beforeDraw?.Invoke();
            fields.RefreshVisuals();

            if (fields.Visualizers.Count > 3)
            {
                Debug.Log("FARM3D_CROP_SHOWCASE varieties="
                          + fields.Visualizers[2].InstanceCount
                          + " stages=" + fields.Visualizers[3].InstanceCount
                          + " visible=" + fields.Visualizers[3].VisibleCells);
            }
        }

        private static void CapturePanel(
            GamePanels panels,
            GamePanel panel,
            Camera camera,
            RenderTexture renderTexture,
            string path)
        {
            panels.Show(panel);
            Canvas.ForceUpdateCanvases();
            Capture(camera, renderTexture, path);
        }

        private static void CaptureHud(
            GameContext context,
            Camera camera,
            RenderTexture renderTexture,
            string path)
        {
            if (context.UI.Hud != null)
            {
                context.UI.Hud.gameObject.SetActive(true);
                context.UI.Hud.RefreshNow();
            }

            Canvas.ForceUpdateCanvases();
            Capture(camera, renderTexture, path);
        }

        private static void Capture(Camera camera, RenderTexture renderTexture, string path)
        {
            camera.Render();

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = renderTexture;
            var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0f, 0f, Width, Height), 0, 0);
            texture.Apply();

            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllBytes(path, texture.EncodeToPNG());
            Debug.Log("FARM3D_STAGE5_SNAPSHOT " + path);

            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(texture);
        }

        /// <summary>
        /// Plain 3D scene view (no UI layers) rendered with its own camera,
        /// used for the grain-in-trailer proof shot. The world clock is often
        /// at night in the saved scene, so a flat bright ambient plus fog off
        /// is applied for the frame and restored right after.
        /// </summary>
        private static void Capture3DView(
            string path,
            Vector3 position,
            Vector3 focus,
            float orthographicSize)
        {
            bool fog = RenderSettings.fog;
            AmbientMode ambientMode = RenderSettings.ambientMode;
            Color ambientSky = RenderSettings.ambientSkyColor;
            Color ambientEquator = RenderSettings.ambientEquatorColor;
            Color ambientGround = RenderSettings.ambientGroundColor;

            var cameraGo = new GameObject("Stage 5 Grain Camera");
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = orthographicSize;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 500f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.76f, 0.88f);
            camera.allowHDR = false;
            camera.allowMSAA = true;
            cameraGo.transform.position = position;
            cameraGo.transform.LookAt(focus);

            var lightGo = new GameObject("Stage 5 Snapshot Sun");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            lightGo.transform.rotation = Quaternion.Euler(48f, 32f, 0f);

            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.80f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.64f, 0.62f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.44f, 0.42f);

            var renderTexture = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 4
            };

            camera.targetTexture = renderTexture;
            Capture(camera, renderTexture, path);
            camera.targetTexture = null;

            RenderSettings.fog = fog;
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientSkyColor = ambientSky;
            RenderSettings.ambientEquatorColor = ambientEquator;
            RenderSettings.ambientGroundColor = ambientGround;

            UnityEngine.Object.DestroyImmediate(renderTexture);
            UnityEngine.Object.DestroyImmediate(lightGo);
            UnityEngine.Object.DestroyImmediate(cameraGo);
        }
    }
}
