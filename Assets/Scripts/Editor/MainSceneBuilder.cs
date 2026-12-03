using System;
using System.Collections.Generic;
using System.IO;
using Farm3D.Core;
using Farm3D.Fields;
using Farm3D.Player;
using Farm3D.UI;
using Farm3D.Vehicles;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Farm3D.Editor
{
    /// <summary>
    /// Rebuilds the single Main scene and configures the project.
    /// The scene contains only a Bootstrap object; everything else is code.
    /// </summary>
    public static class MainSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Tools/Farm3D/Rebuild Main Scene")]
        public static void RebuildFromMenu()
        {
            ConfigureProject();
            ImportTmpEssentials();
            FontAssetBuilder.EnsureFontAsset();
            FarmerControllerBuilder.Ensure();
            Rebuild();
            Debug.Log("Farm3D: Main scene rebuilt from the menu.");
        }

        public static void BuildForBatch()
        {
            ConfigureProject();
            ImportTmpEssentials();
            FontAssetBuilder.EnsureFontAsset();
            FarmerControllerBuilder.Ensure();
            Rebuild();
            Debug.Log("FARM3D_BUILD_OK");
        }

        public static void SmokeTest()
        {
            if (!File.Exists(ScenePath))
            {
                throw new Exception("Farm3D smoke test: Main scene is missing. Run BuildForBatch first.");
            }

            string smokeSaveRoot = Path.Combine(
                Path.GetTempPath(),
                "farm3d_smoke_" + Guid.NewGuid().ToString("N"));
            SaveSystem.RootOverride = smokeSaveRoot;

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Game.Create();

            GameContext context = Game.Context;
            TMP_FontAsset font = TMPFontProvider.Font;
            const string cyrillic = "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя";
            bool fontOk = font != null
                          && font.TryAddCharacters(cyrillic, out string missingGlyphs)
                          && string.IsNullOrEmpty(missingGlyphs)
                          && font.HasCharacter('А');

            bool systemsOk = context != null
                             && context.Root != null
                             && context.Player != null
                             && context.Camera != null
                             && context.Camera.IsOrthographic
                             && context.UI != null
                             && context.UI.Hud != null
                             && context.Wallet != null
                             && context.Cargo != null
                             && context.Market != null
                             && context.Fields != null
                             && context.SellPoint != null
                             && context.Shop != null
                             && context.ShopPoint != null
                             && context.SaveManager != null
                             && context.Interaction != null
                             && context.Vehicles != null
                             && context.UI.Panels != null;

            bool runtimeOk = Application.targetFrameRate == -1
                             && QualitySettings.vSyncCount == 0;

            bool fieldsOk = context != null
                            && context.Fields != null
                            && context.Fields.Fields.Count == 4;

            bool modelsOk = Resources.Load<GameObject>("Models/House") != null
                            && Resources.Load<GameObject>("Models/OpenBarn") != null
                            && Resources.Load<GameObject>("Models/Silo") != null
                            && Resources.Load<GameObject>("Models/Farmer") != null
                            && Resources.Load<GameObject>("Models/Wheat") != null
                            && Resources.Load<GameObject>("Models/Corn") != null
                            && Resources.Load<GameObject>("Models/Vehicles/Tractor") != null
                            && Resources.Load<GameObject>("Models/Vehicles/Combine") != null
                            && Resources.Load<GameObject>("Models/Vehicles/CombineHeader") != null
                            && Resources.Load<GameObject>("Models/Vehicles/Trailer") != null
                            && Resources.Load<GameObject>("Models/Vehicles/Plow") != null
                            && Resources.Load<GameObject>("Models/Vehicles/Seeder") != null
                            && Resources.Load<GameObject>("Models/Vehicles/Spreader") != null
                            && Resources.Load<RuntimeAnimatorController>("Models/FarmerController") != null;

            Transform farmstead = context != null && context.World != null
                ? context.World.Find("Farmstead")
                : null;
            Transform nature = context != null && context.World != null
                ? context.World.Find("Nature")
                : null;

            Transform farmSilo = farmstead != null ? farmstead.Find("Farm Silo") : null;
            Transform farmSign = farmstead != null ? farmstead.Find("Farm Sign") : null;
            bool farmsteadOk = farmstead != null
                               && farmstead.Find("Farm House") != null
                               && farmstead.Find("Open Barn") != null
                               && farmSilo != null
                               && farmstead.Find("Fence") != null
                               && farmSign != null
                               && farmstead.Find("Hay Bales") != null;

            TextMeshPro farmLabel = farmSign != null
                ? farmSign.GetComponentInChildren<TextMeshPro>()
                : null;
            TextMeshPro sellLabel = context != null && context.SellPoint != null
                ? context.SellPoint.GetComponentInChildren<TextMeshPro>()
                : null;
            bool labelsOk = farmLabel != null
                            && Vector3.Distance(
                                farmLabel.transform.position,
                                new Vector3(-7.5f, 4.4f, -55f)) < 0.5f
                            && sellLabel != null
                            && Vector3.Distance(
                                sellLabel.transform.position,
                                new Vector3(-5f, 4.6f, -80f)) < 0.5f;

            Physics.SyncTransforms();
            int worldColliders = context != null && context.World != null
                ? context.World.GetComponentsInChildren<Collider>().Length
                : 0;
            bool collisionOk = context != null
                               && context.Player != null
                               && context.Player.GetComponent<CharacterController>() != null
                               && worldColliders >= 20
                               && Physics.CheckSphere(new Vector3(-24f, 2.2f, -78f), 1.9f)
                               && Physics.CheckSphere(new Vector3(18f, 5f, -90f), 1.5f)
                               && Physics.CheckSphere(new Vector3(-20f, 0.65f, -58f), 0.5f);

            PlayerVisual visual = context != null && context.Player != null
                ? context.Player.GetComponentInChildren<PlayerVisual>()
                : null;
            Animator farmerAnimator = visual != null
                ? visual.GetComponentInChildren<Animator>()
                : null;
            bool farmerOk = visual != null
                            && farmerAnimator != null
                            && farmerAnimator.avatar != null
                            && farmerAnimator.avatar.isValid
                            && farmerAnimator.runtimeAnimatorController != null
                            && AnimatorLoops(farmerAnimator);

            bool cropsReady = context != null
                              && context.Fields != null
                              && context.Fields.Visualizers.Count == 4;
            bool natureOk = nature != null
                            && nature.GetComponentsInChildren<Collider>().Length >= 5;

            FieldGrid field = context != null && context.Fields != null
                ? context.Fields.GetById("D")
                : null;
            FieldGrid vehicleField = context != null && context.Fields != null
                ? context.Fields.GetById("C")
                : null;

            bool cycleOk = false;
            bool cropClumpsOk = false;
            int earned = 0;
            float harvestedLiters = 0f;
            int plowed = 0;
            int sown = 0;
            int fertilized = 0;
            int harvestedCells = 0;

            if (field != null
                && context.Wallet != null
                && context.Cargo != null
                && context.SellPoint != null
                && context.Clock != null)
            {
                int cellCount = field.CellsX * field.CellsZ;
                int centerX = field.CellsX / 2;
                int centerZ = field.CellsZ / 2;
                int radius = Mathf.Max(field.CellsX, field.CellsZ);

                plowed = field.Apply(
                    FieldOperation.Plow, centerX, centerZ, radius, null, out _);
                sown = field.Apply(
                    FieldOperation.Sow, centerX, centerZ, radius, "wheat", out _);
                fertilized = field.Apply(
                    FieldOperation.Fertilize, centerX, centerZ, radius, null, out _);
                fertilized += field.Apply(
                    FieldOperation.Fertilize, centerX, centerZ, radius, null, out _);

                context.Clock.AdvanceHours(100);

                FieldCell sample = field.GetCell(centerX, centerZ);
                bool grown = sample.GrowthStage >= FieldGrid.GrowthStages - 1;

                if (context.Fields.Visualizers.Count > 3)
                {
                    context.Fields.Visualizers[3].RefreshNow();
                    cropClumpsOk = context.Fields.Visualizers[3].InstanceCount > 0;
                }

                harvestedCells = field.Apply(
                    FieldOperation.Harvest,
                    centerX,
                    centerZ,
                    radius,
                    null,
                    out Dictionary<string, float> harvested);

                if (harvested != null && harvested.TryGetValue("wheat", out float liters))
                {
                    harvestedLiters = liters;
                    context.Cargo.Add("wheat", liters);
                }

                int before = context.Wallet.Money;
                earned = context.SellPoint.SellAll();
                int after = context.Wallet.Money;

                cycleOk = plowed == cellCount
                          && sown == cellCount
                          && fertilized == cellCount * 2
                          && grown
                          && harvestedCells == cellCount
                          && harvestedLiters > 0f
                          && earned > 0
                          && after == before + earned
                          && context.Cargo.TotalLiters <= 0.01f;
            }

            bool vehiclesOk = false;
            bool vehicleCycleOk = false;
            bool hitchOk = false;
            bool gHitchOk = false;
            bool wheelAnimOk = false;
            bool serviceOk = false;
            bool trailerSaleOk = false;
            int vehiclePlowed = 0;
            int vehicleSown = 0;
            int vehicleSale = 0;
            float combineHarvested = 0f;
            float trailerLiters = 0f;
            float combineFuelAfterWork = 0f;

            if (context != null && context.Vehicles != null && vehicleField != null)
            {
                VehicleManager vehicles = context.Vehicles;
                VehicleController tractor = vehicles.Tractor;
                VehicleController combine = vehicles.Combine;
                TrailerController trailer = vehicles.Trailer;

                bool implementsParked = true;
                for (int i = 0; i < vehicles.Implements.Count; i++)
                {
                    ImplementController implement = vehicles.Implements[i];
                    if (implement == null
                        || implement.IsAttached
                        || implement.GetComponent<BoxCollider>() == null)
                    {
                        implementsParked = false;
                    }
                }

                vehiclesOk = tractor != null
                             && combine != null
                             && trailer != null
                             && vehicles.Implements.Count == 3
                             && tractor.Worker == null
                             && vehicles.ActiveImplement == null
                             && !trailer.IsAttached
                             && trailer.GetComponent<BoxCollider>() != null
                             && implementsParked
                             && HasFourWheels(tractor)
                             && HasFourWheels(combine)
                             && TrailerHasFourWheels(trailer)
                             && combine.Worker != null;

                VehicleWheelVisual tractorWheels = tractor != null
                    ? tractor.GetComponent<VehicleWheelVisual>()
                    : null;
                VehicleWheelVisual combineWheels = combine != null
                    ? combine.GetComponent<VehicleWheelVisual>()
                    : null;
                if (tractorWheels != null && combineWheels != null)
                {
                    vehicles.Enter(tractor);
                    tractor.Tick(0.1f, 1f, 1f);
                    tractorWheels.Tick(0.1f);
                    wheelAnimOk = tractorWheels.WheelSpinAngle > 0.1f
                                  && tractorWheels.SteerAngleDegrees > 0.1f;
                    vehicles.ExitVehicle();

                    vehicles.Enter(combine);
                    combine.Tick(0.1f, 1f, 1f);
                    combineWheels.Tick(0.1f);
                    wheelAnimOk = wheelAnimOk && combineWheels.WheelSpinAngle > 0.1f;
                    vehicles.ExitVehicle();
                }

                var start = new Vector3(
                    vehicleField.Center.x,
                    0f,
                    vehicleField.Origin.z + 8f);

                vehicles.Enter(tractor);
                bool enteredTractor = vehicles.IsDriving
                                      && context.Player != null
                                      && !context.Player.gameObject.activeSelf;

                vehicles.TeleportVehicle(tractor, start, 0f);
                vehicles.SelectImplement(0);
                vehicles.SetWorkLowered(true);
                for (int i = 0; i < 90; i++)
                {
                    tractor.Tick(0.1f, 1f, 0f);
                }

                vehicles.SetWorkLowered(false);
                vehiclePlowed = vehicleField.CountSoil(SoilState.Plowed);

                vehicles.TeleportVehicle(tractor, start, 0f);
                vehicles.SelectImplement(1);
                vehicles.SetWorkLowered(true);
                for (int i = 0; i < 90; i++)
                {
                    tractor.Tick(0.1f, 1f, 0f);
                }

                vehicles.SetWorkLowered(false);
                vehicleSown = vehicleField.CountSoil(SoilState.Sown);

                context.Clock.AdvanceHours(100);

                vehicles.ExitVehicle();
                bool exitedTractor = !vehicles.IsDriving
                                     && context.Player != null
                                     && context.Player.gameObject.activeSelf;

                vehicles.TeleportVehicle(combine, start, 0f);
                vehicles.Enter(combine);
                bool enteredCombine = vehicles.IsDriving;
                vehicles.SetWorkLowered(true);
                for (int i = 0; i < 90; i++)
                {
                    combine.Tick(0.1f, 1f, 0f);
                }

                vehicles.SetWorkLowered(false);
                CombineHarvester harvester = combine.GetComponent<CombineHarvester>();
                combineHarvested = harvester != null ? harvester.Tank.TotalLiters : 0f;
                combineFuelAfterWork = combine.FuelL;

                vehicles.PlaceTrailerNear(combine.transform.position);
                vehicles.UnloadCombine();
                trailerLiters = trailer.Cargo.TotalLiters;

                vehicles.ExitVehicle();

                vehicles.PlaceTrailerNear(tractor.transform.position + new Vector3(0f, 0f, -2f));
                vehicles.AttachTrailer();
                hitchOk = trailer.IsAttached
                          && trailer.transform.parent == tractor.transform
                          && vehicles.ActiveTrailer == trailer;
                vehicles.DetachTrailer();

                ImplementController hitchImplement = vehicles.Implements.Count > 0
                    ? vehicles.Implements[0]
                    : null;
                if (hitchImplement != null)
                {
                    vehicles.TeleportVehicle(
                        tractor,
                        hitchImplement.transform.position + new Vector3(0f, 0f, -4f),
                        0f);
                    bool attached = vehicles.ToggleRearAttachment(tractor)
                                    && hitchImplement.IsAttached
                                    && hitchImplement.Tractor == tractor
                                    && ReferenceEquals(tractor.Worker, hitchImplement)
                                    && vehicles.ActiveImplement == hitchImplement;
                    bool released = vehicles.ToggleRearAttachment(tractor)
                                    && !hitchImplement.IsAttached
                                    && tractor.Worker == null;
                    gHitchOk = attached && released;
                }

                int moneyBeforeService = context.Wallet.Money;
                serviceOk = vehicles.Service(combine)
                            && combine.FuelL >= combine.FuelCapacityL - 0.01f
                            && combine.WearPercent <= 0.01f
                            && context.Wallet.Money <= moneyBeforeService;

                vehicles.PlaceTrailerNear(context.SellPoint.transform.position);
                int moneyBeforeSale = context.Wallet.Money;
                vehicleSale = context.SellPoint.SellAll();
                trailerSaleOk = vehicleSale > 0
                                && trailer.Cargo.TotalLiters <= 0.01f
                                && context.Wallet.Money == moneyBeforeSale + vehicleSale;

                vehicleCycleOk = vehiclesOk
                                 && enteredTractor
                                 && exitedTractor
                                 && enteredCombine
                                 && vehiclePlowed > 0
                                 && vehicleSown > 0
                                 && combineHarvested > 0f
                                 && trailerLiters > 0f
                                 && hitchOk
                                 && gHitchOk
                                 && wheelAnimOk
                                 && serviceOk
                                 && trailerSaleOk
                                 && !vehicles.IsDriving
                                 && context.Player.gameObject.activeSelf;
            }

            bool hudOk = false;
            if (context != null && context.UI != null && context.UI.Hud != null && context.Wallet != null)
            {
                context.UI.Hud.RefreshNow();
                hudOk = context.UI.Hud.MoneyText == Format.Money(context.Wallet.Money)
                        && context.UI.Hud.ToolText.Contains("Плуг")
                        && context.UI.Hud.CargoText.Contains("0 л")
                        && context.UI.Hud.DateText.Contains("марта")
                        && context.UI.Hud.HintText.Contains("ходьба")
                        && context.UI.Hud.ContextText.Length > 0
                        && context.UI.Hud.StageText.Contains("STAGE 5")
                        && context.UI.Hud.ToastText.Contains("Продано");
            }

            bool shopOk = false;
            bool panelsOk = false;
            bool savesOk = false;
            bool autosaveOk = false;
            bool marketOk = false;
            int shopOwnedBefore = 0;
            int shopOwnedAfter = 0;
            int savedMoney = 0;
            int savedPlowed = 0;
            float savedHour = 0f;
            int savedVehicleCount = 0;

            if (context != null
                && context.Shop != null
                && context.ShopPoint != null
                && context.SaveManager != null
                && context.UI != null
                && context.UI.Panels != null
                && context.Market != null
                && context.Wallet != null
                && context.Fields != null
                && context.Vehicles != null
                && context.Clock != null
                && context.Camera != null)
            {
                marketOk = context.Market.GetHistory("wheat").Count > 0
                           && context.Market.GetPricePer1000L("wheat") > 0f
                           && context.Market.GetForecastMultiplier("wheat") > 0f;

                GamePanels panels = context.UI.Panels;
                panels.OpenShop();
                bool shopOpen = panels.IsOpen
                                && panels.Current == GamePanel.Shop
                                && UIManager.IsModalOpen;
                panels.OpenMarket();
                bool marketOpen = panels.Current == GamePanel.Market;
                panels.OpenCalendar();
                bool calendarOpen = panels.Current == GamePanel.Calendar;
                panels.OpenHelp();
                bool helpOpen = panels.Current == GamePanel.Help;
                panels.OpenMap();
                bool mapOpen = panels.Current == GamePanel.Map;
                panels.OpenSaves();
                bool savesPanelOpen = panels.Current == GamePanel.Saves;
                panels.Close();
                bool closed = !panels.IsOpen && !UIManager.IsModalOpen;

                panelsOk = shopOpen && marketOpen && calendarOpen && helpOpen
                           && mapOpen && savesPanelOpen && closed;

                MachineDefinition plow = context.Shop.Catalog != null
                    ? context.Shop.Catalog.Get("plow")
                    : null;
                int moneyBeforeBuy = context.Wallet.Money;
                shopOwnedBefore = context.Shop.OwnedCount("plow");
                bool bought = plow != null && context.Shop.Buy(plow.Id);
                shopOwnedAfter = context.Shop.OwnedCount("plow");
                shopOk = bought
                         && shopOwnedAfter == shopOwnedBefore + 1
                         && context.Wallet.Money == moneyBeforeBuy - plow.Price;

                autosaveOk = SaveSystem.GetInfo(SaveSystem.AutoSlot).Exists;

                savedMoney = context.Wallet.Money;
                savedHour = context.Clock.Hour;
                savedPlowed = vehicleField != null
                    ? vehicleField.CountSoil(SoilState.Plowed)
                    : 0;

                SaveData snapshot = SaveSystem.Capture(context);
                savedVehicleCount = snapshot != null && snapshot.Vehicles != null
                    ? snapshot.Vehicles.Vehicles.Count
                    : 0;

                bool captureOk = snapshot != null
                                 && snapshot.Fields != null
                                 && snapshot.Fields.Count == 4
                                 && snapshot.Market != null
                                 && snapshot.Market.Crops.Count > 0
                                 && savedVehicleCount >= 3
                                 && snapshot.Vehicles.ImplementIds.Count >= 4;

                bool writeOk = SaveSystem.Write(1, snapshot, out string writeError)
                               && SaveSystem.Write(2, snapshot, out _)
                               && SaveSystem.Write(3, snapshot, out _);
                bool slotsOk = SaveSystem.GetInfo(1).Exists
                               && SaveSystem.GetInfo(2).Exists
                               && SaveSystem.GetInfo(3).Exists;
                SaveData loadedData = SaveSystem.Read(1, out _);
                bool readOk = loadedData != null
                              && loadedData.Money == savedMoney
                              && loadedData.Fields != null
                              && loadedData.Fields.Count == 4;

                bool fieldMutated = false;
                if (vehicleField != null)
                {
                    vehicleField.Apply(
                        FieldOperation.Plow,
                        vehicleField.CellsX / 2,
                        vehicleField.CellsZ / 2,
                        Mathf.Max(vehicleField.CellsX, vehicleField.CellsZ),
                        null,
                        out _);
                    fieldMutated = vehicleField.CountSoil(SoilState.Plowed) != savedPlowed;
                }

                context.Wallet.Add(12345);
                context.Clock.AdvanceHours(7);
                bool loaded = context.SaveManager.Load(1);
                bool loadOk = loaded
                              && context.Wallet.Money == savedMoney
                              && Mathf.Abs(context.Clock.Hour - savedHour) < 0.01f
                              && context.Vehicles.Tractors.Count >= 1
                              && context.Vehicles.Combines.Count >= 1
                              && context.Vehicles.Trailers.Count >= 1
                              && (vehicleField == null
                                  || (fieldMutated
                                      && vehicleField.CountSoil(SoilState.Plowed) == savedPlowed));

                bool deleteOk = SaveSystem.Delete(1)
                                && SaveSystem.Delete(2)
                                && SaveSystem.Delete(3)
                                && !SaveSystem.GetInfo(1).Exists;

                savesOk = captureOk && writeOk && slotsOk && readOk && loadOk && deleteOk;

                if (!writeOk)
                {
                    Debug.LogWarning("Farm3D smoke: save write failed: " + writeError);
                }
            }

            bool cropsOk = cropsReady && cropClumpsOk;
            bool ok = systemsOk && runtimeOk && fieldsOk && cycleOk && hudOk && fontOk
                      && modelsOk && farmsteadOk && labelsOk && collisionOk && farmerOk
                      && cropsOk && natureOk && vehiclesOk && vehicleCycleOk
                      && shopOk && panelsOk && savesOk && autosaveOk && marketOk;

            string hint = context != null && context.UI != null && context.UI.Hud != null
                ? context.UI.Hud.HintText
                : "<no hud>";
            string details = context != null && context.Wallet != null
                ? $"money={context.Wallet.Money} earned={earned} liters={harvestedLiters:0}"
                  + $" target={Application.targetFrameRate} vSync={QualitySettings.vSyncCount}"
                  + $" plowed={plowed} sown={sown} fert={fertilized} harvested={harvestedCells}"
                  + $" models={modelsOk} farmstead={farmsteadOk} labels={labelsOk} colliders={worldColliders}"
                  + $" farmer={farmerOk} avatar={(farmerAnimator != null && farmerAnimator.avatar != null && farmerAnimator.avatar.isValid)}"
                  + $" crops={(context.Fields != null ? context.Fields.Visualizers.Count : 0)} clumps={cropClumpsOk}"
                  + $" nature={natureOk} systems={systemsOk} runtime={runtimeOk} fields={fieldsOk}"
                  + $" cycle={cycleOk} hud={hudOk} font={fontOk} collision={collisionOk}"
                  + $" vehicles={vehiclesOk} vehicleCycle={vehicleCycleOk}"
                  + $" vPlowed={vehiclePlowed} vSown={vehicleSown} vHarvest={combineHarvested:0}"
                  + $" trailer={trailerLiters:0} vSale={vehicleSale} hitch={hitchOk} gHitch={gHitchOk} wheels={wheelAnimOk}"
                  + $" service={serviceOk} trailerSale={trailerSaleOk} vFuel={combineFuelAfterWork:0.0}"
                  + $" shop={shopOk} owned={shopOwnedBefore}->{shopOwnedAfter}"
                  + $" panels={panelsOk} saves={savesOk} autosave={autosaveOk} market={marketOk}"
                  + $" saveVehicles={savedVehicleCount} savedMoney={savedMoney} savedPlowed={savedPlowed}"
                  + $" houseHits={DescribeHits(new Vector3(-24f, 2.2f, -78f), 1.9f)}"
                  + $" siloHits={DescribeHits(new Vector3(18f, 5f, -90f), 1.5f)}"
                  + $" fenceHits={DescribeHits(new Vector3(-20f, 0.65f, -58f), 0.5f)}"
                  + $" silo={DescribeTransform(farmSilo)}"
                : "no context";

            Debug.Log(ok
                ? "FARM3D_SMOKE_OK font=" + (font != null ? font.name : "<null>")
                  + " " + details + " hint=" + hint
                : "FARM3D_SMOKE_FAIL font=" + (font != null ? font.name : "<null>")
                  + " " + details + " hint=" + hint);

            Game.Shutdown();
            SaveSystem.ResetRootOverride();

            try
            {
                if (Directory.Exists(smokeSaveRoot))
                {
                    Directory.Delete(smokeSaveRoot, true);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Farm3D smoke: could not clean save folder: " + exception.Message);
            }

            if (!ok)
            {
                throw new Exception("Farm3D smoke test failed.");
            }
        }

        private static string DescribeTransform(Transform target)
        {
            if (target == null)
            {
                return "none";
            }

            Collider[] colliders = target.GetComponentsInChildren<Collider>();
            string result = "pos=" + target.position + " cols=" + colliders.Length;

            foreach (Collider collider in colliders)
            {
                result += " " + collider.GetType().Name + ":" + collider.bounds;
            }

            return result;
        }

        private static string DescribeHits(Vector3 center, float radius)
        {
            Collider[] hits = Physics.OverlapSphere(center, radius);
            if (hits.Length == 0)
            {
                return "none";
            }

            var names = new List<string>(hits.Length);
            foreach (Collider hit in hits)
            {
                names.Add(hit.name);
            }

            return string.Join("|", names);
        }

        private static bool HasFourWheels(VehicleController vehicle)
        {
            if (vehicle == null)
            {
                return false;
            }

            VehicleWheelVisual wheels = vehicle.GetComponent<VehicleWheelVisual>();
            return wheels != null && wheels.WheelCount == 4;
        }

        private static bool TrailerHasFourWheels(TrailerController trailer)
        {
            if (trailer == null)
            {
                return false;
            }

            VehicleWheelVisual wheels = trailer.GetComponent<VehicleWheelVisual>();
            return wheels != null && wheels.WheelCount == 4;
        }

        private static bool AnimatorLoops(Animator animator)
        {            RuntimeAnimatorController controller = animator != null
                ? animator.runtimeAnimatorController
                : null;
            if (controller == null)
            {
                return false;
            }

            AnimationClip[] clips = controller.animationClips;
            if (clips == null || clips.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] == null || !clips[i].isLooping)
                {
                    return false;
                }
            }

            return true;
        }

        private static void ConfigureProject()
        {
            PlayerSettings.companyName = "Kawwi";
            PlayerSettings.productName = "Farm3D Low-Poly";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
        }

        private static void ImportTmpEssentials()
        {
            const string settingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
            if (File.Exists(settingsPath))
            {
                return;
            }

            try
            {
                string packagePath = Path.GetFullPath("Packages/com.unity.ugui");
                if (!Directory.Exists(packagePath))
                {
                    packagePath = Path.Combine(
                        EditorApplication.applicationContentsPath,
                        "Resources/PackageManager/BuiltInPackages/com.unity.ugui");
                }

                string packageFile = Path.Combine(
                    packagePath, "Package Resources", "TMP Essential Resources.unitypackage");

                Debug.Log("Farm3D: TMP package path = " + packageFile + " exists=" + File.Exists(packageFile));
                if (!File.Exists(packageFile))
                {
                    Debug.LogWarning("Farm3D: TMP Essentials package not found at " + packageFile);
                    return;
                }

                UnityEditor.AssetPackage.Package.Import(packageFile, false);
                Debug.Log("Farm3D: TMP package import returned.");
                AssetDatabase.Refresh();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Farm3D: TMP Essentials import failed: " + exception.Message);
            }
        }

        private static void Rebuild()
        {
            Directory.CreateDirectory("Assets/Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var bootstrap = new GameObject("Bootstrap");
            bootstrap.AddComponent<Bootstrap>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }
}
