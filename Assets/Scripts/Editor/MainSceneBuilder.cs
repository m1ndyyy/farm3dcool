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
    /// The scene contains Bootstrap and the edit-time PreviewWorld helper;
    /// the live world itself is built from code.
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

        [MenuItem("Tools/Farm3D/Rebuild Editor Preview")]
        public static void RebuildEditorPreview()
        {
            Game.DestroyEditorPreview();
            Game.BuildEditorPreview();
            Debug.Log("Farm3D: editor scene preview rebuilt.");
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
                             && context.Environment != null
                             && context.UI.Panels != null
                             && context.UI.Menu != null;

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

            EnvironmentSystem environment = context != null ? context.Environment : null;
            bool environmentOk = environment != null
                                 && environment.Sun != null
                                 && !string.IsNullOrEmpty(environment.WeatherName)
                                 && environment.Daylight01 >= 0f
                                 && context.Clock != null
                                 && Mathf.Abs(
                                     context.Clock.WeatherGrowthMultiplier
                                     - environment.WeatherGrowthMultiplier) < 0.001f;

            bool clockOk = false;
            if (context != null && context.Clock != null)
            {
                float hourBefore = context.Clock.Hour;
                float scaleBefore = context.Clock.TimeScale;
                context.Clock.TimeScale = 1f;
                context.Clock.Tick(1f);
                float hourAfter = context.Clock.Hour;
                clockOk = context.Clock.SecondsPerHour >= 90f
                          && hourAfter > hourBefore
                          && hourAfter - hourBefore < 0.02f;
                context.Clock.SetHour(hourBefore);
                context.Clock.TimeScale = scaleBefore;
                context.Environment?.RefreshNow();
            }

            Transform boundary = context != null && context.World != null
                ? context.World.Find("Boundary Walls")
                : null;
            bool boundaryOk = boundary != null
                              && boundary.childCount == 4
                              && Physics.CheckSphere(
                                  new Vector3(0f, 5f, WorldBounds.WallHalfExtent),
                                  1f)
                              && Physics.CheckSphere(
                                  new Vector3(WorldBounds.WallHalfExtent, 5f, 0f),
                                  1f)
                              && WorldBounds.Contains(Vector3.zero)
                              && !WorldBounds.Contains(new Vector3(200f, 0f, 0f));

            int pushableProps = 0;
            float lightestPropKg = float.MaxValue;
            if (farmstead != null)
            {
                Rigidbody[] propBodies = farmstead.GetComponentsInChildren<Rigidbody>();
                for (int i = 0; i < propBodies.Length; i++)
                {
                    if (propBodies[i] != null && !propBodies[i].isKinematic)
                    {
                        pushableProps++;
                        lightestPropKg = Mathf.Min(lightestPropKg, propBodies[i].mass);
                    }
                }
            }

            MassBody playerMass = context != null && context.Player != null
                ? context.Player.GetComponent<MassBody>()
                : null;
            VehicleController massTractor = context != null && context.Vehicles != null
                ? context.Vehicles.Tractor
                : null;
            // The yard scatters only hay bales now (three of them), so the
            // pushable budget is counted against those.
            bool massOk = pushableProps >= 3
                          && lightestPropKg >= 20f
                          && playerMass != null
                          && playerMass.MassKg >= 60f
                          && massTractor != null
                          && massTractor.MassKg >= 4000f
                          && massTractor.GetComponent<MassBody>() != null;

            bool themeOk = UITheme.Paper.r < 0.2f
                           && UITheme.PaperAlt.r < 0.25f
                           && UITheme.Ink.r > 0.8f;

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
            bool exitOk = false;
            bool gHitchOk = false;
            bool hitchFarOk = false;
            bool hitchDockOk = false;
            bool wheelAnimOk = false;
            bool pushOk = false;
            bool machineShoveOk = false;
            bool trailerWheelOk = false;
            bool attachmentCollisionOk = false;
            bool implementCollisionOk = false;
            bool serviceOk = false;
            bool trailerSaleOk = false;
            bool grainFilledOk = false;
            bool grainClearedOk = false;
            bool moneyGainOk = false;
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
                        || implement.GetComponent<BoxCollider>() == null
                        || implement.GetComponent<MachineShove>() == null
                        || implement.gameObject.layer != VehicleController.AttachmentLayer)
                    {
                        implementsParked = false;
                    }
                }

                bool machinesHaveShove = tractor != null
                                         && combine != null
                                         && trailer != null
                                         && tractor.GetComponent<MachineShove>() != null
                                         && combine.GetComponent<MachineShove>() != null
                                         && trailer.GetComponent<MachineShove>() != null
                                         && trailer.gameObject.layer == VehicleController.AttachmentLayer;

                vehiclesOk = tractor != null
                             && combine != null
                             && trailer != null
                             && vehicles.Implements.Count == 3
                             && tractor.Worker == null
                             && vehicles.ActiveImplement == null
                             && !trailer.IsAttached
                             && trailer.GetComponent<BoxCollider>() != null
                             && implementsParked
                             && machinesHaveShove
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
                    bool tractorRollsForward = WheelRollsForward(
                        tractorWheels,
                        tractor.transform,
                        out _);
                    wheelAnimOk = tractorWheels.WheelSpinAngle > 0.1f
                                  && tractorWheels.SteerAngleDegrees > 0.1f
                                  && tractorRollsForward;
                    vehicles.ExitVehicle();

                    vehicles.Enter(combine);
                    combine.Tick(0.1f, 1f, 1f);
                    combineWheels.Tick(0.1f);
                    bool combineRollsForward = WheelRollsForward(
                        combineWheels,
                        combine.transform,
                        out _);
                    wheelAnimOk = wheelAnimOk
                                  && combineWheels.FrontWheelSpinAngle > 0.1f
                                  && combineWheels.RearWheelSpinAngle > 0.1f
                                  && combineWheels.FrontSteerAngleDegrees <= 0.001f
                                  && combineWheels.RearSteerAngleDegrees < -0.1f
                                  && combineWheels.SpinningWheelCount == 4
                                  && combineRollsForward;
                    vehicles.ExitVehicle();
                }

                Transform looseProps = context.World != null
                    ? context.World.Find("Farmstead/Hay Bales")
                    : null;
                // The yard only scatters hay bales now, so the first bale is
                // the pushable prop these contact checks run against.
                Transform pushCrate = looseProps != null && looseProps.childCount > 0
                    ? looseProps.GetChild(0)
                    : null;
                if (pushCrate != null)
                {
                    Rigidbody crateBody = pushCrate.GetComponent<Rigidbody>();
                    Vector3 crateHome = pushCrate.position;
                    Quaternion crateHomeRotation = pushCrate.rotation;
                    float maxPushMass = 0f;
                    void TrackPush(float mass)
                    {
                        maxPushMass = Mathf.Max(maxPushMass, mass);
                    }

                    if (crateBody != null)
                    {
                        crateBody.linearVelocity = Vector3.zero;
                        crateBody.angularVelocity = Vector3.zero;
                        crateBody.interpolation = RigidbodyInterpolation.None;
                    }

                    pushCrate.position = new Vector3(0f, 0.46f, 5f);
                    pushCrate.rotation = Quaternion.identity;
                    Physics.SyncTransforms();
                    Vector3 crateStart = pushCrate.position;

                    SimulationMode previousMode = Physics.simulationMode;
                    bool manualPhysics = !Application.isPlaying;
                    if (manualPhysics)
                    {
                        Physics.simulationMode = SimulationMode.Script;
                    }

                    Vector3 handStart = crateStart;
                    if (crateBody != null)
                    {
                        crateBody.position = crateStart;
                        crateBody.rotation = Quaternion.identity;
                        crateBody.linearVelocity = Vector3.zero;
                        crateBody.angularVelocity = Vector3.zero;
                        crateBody.WakeUp();
                        Physics.SyncTransforms();
                        for (int i = 0; i < 60; i++)
                        {
                            PushUtility.PushByPlayer(
                                crateBody,
                                Vector3.forward,
                                crateBody.position,
                                70f,
                                3f);
                            if (manualPhysics)
                            {
                                Physics.Simulate(1f / 60f);
                            }
                        }
                    }

                    float handMoved = crateBody != null
                        ? Vector3.Distance(crateBody.position, handStart)
                        : 0f;

                    if (crateBody != null)
                    {
                        crateBody.position = crateStart;
                        crateBody.rotation = Quaternion.identity;
                        crateBody.linearVelocity = Vector3.zero;
                        crateBody.angularVelocity = Vector3.zero;
                        Physics.SyncTransforms();
                    }

                    tractor.OnPushed += TrackPush;
                    vehicles.TeleportVehicle(tractor, new Vector3(0f, 0f, -6f), 0f);
                    for (int i = 0; i < 100; i++)
                    {
                        tractor.Tick(0.05f, 1f, 0f);
                        if (manualPhysics)
                        {
                            Physics.Simulate(0.05f);
                        }
                    }

                    tractor.OnPushed -= TrackPush;
                    if (manualPhysics)
                    {
                        Physics.simulationMode = previousMode;
                    }

                    Vector3 crateEnd = crateBody != null ? crateBody.position : pushCrate.position;
                    float crateMoved = Vector3.Distance(crateEnd, crateStart);
                    pushOk = crateMoved > 0.5f
                             && maxPushMass > 20f
                             && handMoved > 0.5f;
                    Debug.Log("FARM3D_PUSH moved=" + crateMoved.ToString("0.00")
                              + " hand=" + handMoved.ToString("0.00")
                              + " mass=" + maxPushMass
                              + " crate=" + crateEnd
                              + " tractor=" + tractor.transform.position);

                    if (crateBody != null)
                    {
                        crateBody.linearVelocity = Vector3.zero;
                        crateBody.angularVelocity = Vector3.zero;
                        crateBody.interpolation = RigidbodyInterpolation.Interpolate;
                    }

                    pushCrate.SetPositionAndRotation(crateHome, crateHomeRotation);
                    Physics.SyncTransforms();
                }

                var start = new Vector3(
                    vehicleField.Center.x,
                    0f,
                    vehicleField.Origin.z + 8f);

                Vector3 boardingPoint = context.Player.transform.position;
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
                    vehicles.ActiveImplement?.FollowTick(0.1f);
                }

                vehicles.SetWorkLowered(false);
                vehiclePlowed = vehicleField.CountSoil(SoilState.Plowed);

                vehicles.TeleportVehicle(tractor, start, 0f);
                vehicles.SelectImplement(1);
                vehicles.SetWorkLowered(true);
                for (int i = 0; i < 90; i++)
                {
                    tractor.Tick(0.1f, 1f, 0f);
                    vehicles.ActiveImplement?.FollowTick(0.1f);
                }

                vehicles.SetWorkLowered(false);
                vehicleSown = vehicleField.CountSoil(SoilState.Sown);

                context.Clock.AdvanceHours(100);

                vehicles.ExitVehicle();
                bool exitedTractor = !vehicles.IsDriving
                                     && context.Player != null
                                     && context.Player.gameObject.activeSelf;

                exitOk = exitedTractor
                         && !vehicles.LastExitWasFallback
                         && WorldBounds.Contains(vehicles.LastExitPlayerPosition)
                         && Vector3.Distance(
                             vehicles.LastExitVehiclePosition,
                             vehicles.LastExitPlayerPosition) < 8f
                         && Vector3.Distance(
                             boardingPoint,
                             vehicles.LastExitPlayerPosition) > 1f;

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

                // The grain block must appear inside the bed as soon as the
                // combine transfers liters into the trailer.
                TrailerGrainVisual grainVisual = trailer.GetComponent<TrailerGrainVisual>();
                grainFilledOk = grainVisual != null && grainVisual.IsVisible;

                vehicles.ExitVehicle();

                vehicles.PlaceTrailerNear(tractor.transform.position + new Vector3(0f, 0f, -2f));
                vehicles.AttachTrailer();
                vehicles.TeleportVehicle(tractor, new Vector3(60f, 0f, 50f), 0f);
                trailer.FollowTick(0.016f);
                VehicleWheelVisual trailerWheels = trailer.GetComponent<VehicleWheelVisual>();
                float trailerSpinBefore = trailerWheels != null
                    ? trailerWheels.FrontWheelSpinAngle
                    : 0f;
                for (int i = 0; i < 6; i++)
                {
                    tractor.Tick(0.1f, 1f, 0f);
                    trailer.FollowTick(0.1f);
                }

                if (trailerWheels != null)
                {
                    trailerWheels.Tick(0.1f);
                    bool trailerRollsForward = WheelRollsForward(
                        trailerWheels,
                        trailer.transform,
                        out _);
                    trailerWheelOk = trailer.IsAttached
                                     && trailer.MeasuredSpeedMps > 0.5f
                                     && trailerWheels.FrontWheelSpinAngle
                                        > trailerSpinBefore + 1f
                                     && trailerRollsForward;
                }

                bool trailerPushOk = false;
                bool trailerBlockOk = false;
                bool headerPushOk = false;
                bool headerBlockOk = false;
                float trailerContactMoved = 0f;
                float headerContactMoved = 0f;
                BoxCollider trailerHull = trailer.Hull;
                Transform headerTransform = combine.transform.Find("Combine Header");
                BoxCollider headerCollider = headerTransform != null
                    ? headerTransform.GetComponent<BoxCollider>()
                    : null;
                Rigidbody contactBody = pushCrate != null
                    ? pushCrate.GetComponent<Rigidbody>()
                    : null;

                if (pushCrate != null
                    && contactBody != null
                    && trailerHull != null
                    && headerCollider != null)
                {
                    SimulationMode contactMode = Physics.simulationMode;
                    bool manualContactPhysics = !Application.isPlaying;
                    if (manualContactPhysics)
                    {
                        Physics.simulationMode = SimulationMode.Script;
                    }

                    Vector3 contactHome = pushCrate.position;
                    Quaternion contactHomeRotation = pushCrate.rotation;
                    contactBody.interpolation = RigidbodyInterpolation.None;

                    // Reverse the hitched rig: the trailer hull must push a
                    // crate behind it before the chassis can arrive.
                    vehicles.TeleportVehicle(tractor, new Vector3(120f, 0f, 60f), 0f);
                    trailer.FollowTick(0.02f);
                    Physics.SyncTransforms();
                    Bounds hullBounds = trailerHull.bounds;
                    ResetProp(
                        pushCrate,
                        contactBody,
                        new Vector3(hullBounds.center.x, 0.46f, hullBounds.min.z - 1.2f),
                        Quaternion.identity);
                    Vector3 trailerCrateStart = pushCrate.position;
                    for (int i = 0; i < 40; i++)
                    {
                        tractor.Tick(0.1f, -1f, 0f);
                        trailer.FollowTick(0.1f);
                        if (manualContactPhysics)
                        {
                            Physics.Simulate(0.1f);
                        }
                    }

                    trailerContactMoved = Vector3.Distance(
                        pushCrate.position,
                        trailerCrateStart);
                    trailerPushOk = trailerContactMoved > 0.3f;

                    // The same hull must stop at a static wall.
                    ResetProp(pushCrate, contactBody, contactHome, contactHomeRotation);
                    vehicles.TeleportVehicle(tractor, new Vector3(120f, 0f, 60f), 0f);
                    trailer.FollowTick(0.02f);
                    Physics.SyncTransforms();
                    hullBounds = trailerHull.bounds;
                    GameObject trailerWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    trailerWall.name = "Smoke Trailer Wall";
                    trailerWall.layer = 0;
                    trailerWall.transform.position = new Vector3(
                        hullBounds.center.x,
                        1.2f,
                        hullBounds.min.z - 2f);
                    trailerWall.transform.localScale = new Vector3(7f, 2.4f, 0.6f);
                    Physics.SyncTransforms();
                    Collider trailerWallCollider = trailerWall.GetComponent<Collider>();
                    for (int i = 0; i < 35; i++)
                    {
                        tractor.Tick(0.1f, -1f, 0f);
                        trailer.FollowTick(0.1f);
                    }

                    trailerBlockOk = Mathf.Abs(tractor.SpeedMps) < 0.2f
                                     && trailerWallCollider != null
                                     && !trailerHull.bounds.Intersects(trailerWallCollider.bounds);
                    UnityEngine.Object.DestroyImmediate(trailerWall);

                    // Drive the combine into a crate placed in front of the
                    // header. The chassis is still metres away, so only the
                    // header collider can contact the crate.
                    vehicles.TeleportVehicle(combine, new Vector3(120f, 0f, 40f), 0f);
                    CombineHarvester contactHarvester = combine.GetComponent<CombineHarvester>();
                    contactHarvester?.SetLowered(true);
                    Physics.SyncTransforms();
                    Bounds headerBounds = headerCollider.bounds;
                    ResetProp(
                        pushCrate,
                        contactBody,
                        new Vector3(headerBounds.center.x, 0.46f, headerBounds.max.z + 1.2f),
                        Quaternion.identity);
                    Vector3 headerCrateStart = pushCrate.position;
                    for (int i = 0; i < 35; i++)
                    {
                        combine.Tick(0.1f, 1f, 0f);
                        if (manualContactPhysics)
                        {
                            Physics.Simulate(0.1f);
                        }
                    }

                    headerContactMoved = Vector3.Distance(
                        pushCrate.position,
                        headerCrateStart);
                    headerPushOk = headerContactMoved > 0.3f;

                    // The header must stop at a static wall as well.
                    ResetProp(pushCrate, contactBody, contactHome, contactHomeRotation);
                    vehicles.TeleportVehicle(combine, new Vector3(120f, 0f, 40f), 0f);
                    Physics.SyncTransforms();
                    headerBounds = headerCollider.bounds;
                    GameObject headerWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    headerWall.name = "Smoke Header Wall";
                    headerWall.layer = 0;
                    headerWall.transform.position = new Vector3(
                        headerBounds.center.x,
                        1.2f,
                        headerBounds.max.z + 2f);
                    headerWall.transform.localScale = new Vector3(7f, 2.4f, 0.6f);
                    Physics.SyncTransforms();
                    Collider headerWallCollider = headerWall.GetComponent<Collider>();
                    for (int i = 0; i < 35; i++)
                    {
                        combine.Tick(0.1f, 1f, 0f);
                    }

                    headerBlockOk = Mathf.Abs(combine.SpeedMps) < 0.2f
                                    && headerWallCollider != null
                                    && !headerCollider.bounds.Intersects(headerWallCollider.bounds);
                    UnityEngine.Object.DestroyImmediate(headerWall);

                    contactHarvester?.SetLowered(false);
                    ResetProp(pushCrate, contactBody, contactHome, contactHomeRotation);
                    contactBody.interpolation = RigidbodyInterpolation.Interpolate;
                    if (manualContactPhysics)
                    {
                        Physics.simulationMode = contactMode;
                    }

                    Debug.Log("FARM3D_CONTACT trailerPush=" + trailerContactMoved.ToString("0.00")
                              + " trailerBlock=" + trailerBlockOk
                              + " headerPush=" + headerContactMoved.ToString("0.00")
                              + " headerBlock=" + headerBlockOk
                              + " hull=" + trailerHull.bounds.size
                              + " header=" + headerCollider.bounds.size);
                }

                attachmentCollisionOk =
                    trailer.gameObject.layer == VehicleController.AttachmentLayer
                    && headerTransform != null
                    && headerCollider != null
                    && !headerCollider.isTrigger
                    && headerCollider.gameObject.layer == VehicleController.AttachmentLayer
                    && pushableProps > 0
                    && !Physics.GetIgnoreLayerCollision(
                        VehicleController.AttachmentLayer,
                        MassBody.PushableLayer)
                    && Physics.GetIgnoreLayerCollision(
                        VehicleController.VehicleLayer,
                        MassBody.PushableLayer)
                    && trailerPushOk
                    && trailerBlockOk
                    && headerPushOk
                    && headerBlockOk;

                float trailerYawBefore = trailer.transform.eulerAngles.y;
                vehicles.TeleportVehicle(tractor, tractor.transform.position, 30f);
                trailer.FollowTick(0.016f);
                hitchOk = trailer.IsAttached
                          && trailer.Tractor == tractor
                          && trailer.transform.parent != tractor.transform
                          && vehicles.ActiveTrailer == trailer
                          && Vector3.Distance(
                              trailer.HitchPoint,
                              trailer.transform.position) < 0.1f
                          && Mathf.Abs(Mathf.DeltaAngle(
                              trailerYawBefore,
                              trailer.transform.eulerAngles.y)) < 10f;
                vehicles.DetachTrailer();

                // Parked machines are kinematic, so a normal solver contact
                // can never move them. This checks the dedicated ram shove.
                MachineShove trailerShove = trailer.GetComponent<MachineShove>();
                if (trailerShove != null)
                {
                    float maxShovedMass = 0f;
                    void TrackShove(float mass)
                    {
                        maxShovedMass = Mathf.Max(maxShovedMass, mass);
                    }

                    trailer.Teleport(new Vector3(60f, 0f, 56.5f), 0f);
                    vehicles.TeleportVehicle(tractor, new Vector3(60f, 0f, 50f), 0f);
                    Physics.SyncTransforms();
                    Vector3 shoveStart = trailer.transform.position;
                    tractor.OnShoved += TrackShove;
                    for (int i = 0; i < 40; i++)
                    {
                        tractor.Tick(0.1f, 1f, 0f);
                    }

                    tractor.OnShoved -= TrackShove;
                    trailerShove.Tick(0.5f);
                    Physics.SyncTransforms();
                    float shoveMoved = Vector3.Distance(
                        trailer.transform.position,
                        shoveStart);
                    machineShoveOk = maxShovedMass > 1000f && shoveMoved > 0.05f;
                    Debug.Log("FARM3D_SHOVE moved=" + shoveMoved.ToString("0.00")
                              + " mass=" + maxShovedMass.ToString("0")
                              + " tractor=" + tractor.transform.position
                              + " trailer=" + trailer.transform.position);
                }

                ImplementController hitchImplement = vehicles.Implements.Count > 0
                    ? vehicles.Implements[0]
                    : null;
                if (hitchImplement != null)
                {
                    // Park the trailer far away: the single rear slot picks the
                    // nearest candidate, and the trailer was detached right
                    // next to the tractor a moment ago.
                    trailer.Teleport(new Vector3(120f, 0f, 120f), 0f);
                    // Drop whatever is in the single rear slot first, so the
                    // test exercises attaching the parked plow itself.
                    vehicles.SelectImplement(-1);
                    for (int i = 0; i < vehicles.Implements.Count; i++)
                    {
                        ImplementController other = vehicles.Implements[i];
                        if (other != hitchImplement)
                        {
                            other.transform.position = new Vector3(
                                110f + i * 8f,
                                0.05f,
                                110f);
                        }
                    }

                    // Put the plow behind the tractor (local -Z is the hitch),
                    // 4 m from the tractor origin.
                    // First the same plow at 9 m: the drawbar must stay out of
                    // reach there, so G refuses and nothing gets coupled.
                    vehicles.TeleportVehicle(
                        tractor,
                        hitchImplement.transform.position + new Vector3(0f, 0f, 9f),
                        0f);
                    Physics.SyncTransforms();
                    hitchFarOk = !vehicles.ToggleRearAttachment(tractor)
                                 && !hitchImplement.IsAttached;

                    vehicles.TeleportVehicle(
                        tractor,
                        hitchImplement.transform.position + new Vector3(0f, 0f, 4f),
                        0f);
                    Physics.SyncTransforms();
                    bool attached = vehicles.ToggleRearAttachment(tractor)
                                    && hitchImplement.IsAttached
                                    && hitchImplement.Tractor == tractor
                                    && ReferenceEquals(tractor.Worker, hitchImplement)
                                    && vehicles.ActiveImplement == hitchImplement;

                    // The coupling must slide on smoothly instead of teleporting:
                    // right after G the implement is still short of the drawbar,
                    // a few frames later it sits exactly on it.
                    hitchDockOk = attached
                                  && Vector3.Distance(
                                      hitchImplement.HitchPoint,
                                      hitchImplement.transform.position) > 0.5f;
                    for (int i = 0; i < 8 && hitchDockOk; i++)
                    {
                        hitchImplement.FollowTick(0.05f);
                    }

                    hitchDockOk = hitchDockOk
                                  && Vector3.Distance(
                                      hitchImplement.HitchPoint,
                                      hitchImplement.transform.position) < 0.05f;

                    bool released = vehicles.ToggleRearAttachment(tractor)
                                    && !hitchImplement.IsAttached
                                    && tractor.Worker == null;
                    gHitchOk = attached && released && hitchFarOk && hitchDockOk;

                    // The attached implement must block like a hitched
                    // trailer: its real hull stops the tractor before the wall.
                    bool implementContactOk = false;
                    BoxCollider implementHull = hitchImplement.Hull;
                    if (implementHull != null)
                    {
                        SimulationMode contactMode = Physics.simulationMode;
                        bool manualContactPhysics = !Application.isPlaying;
                        if (manualContactPhysics)
                        {
                            Physics.simulationMode = SimulationMode.Script;
                        }

                        vehicles.TeleportVehicle(tractor, new Vector3(120f, 0f, 60f), 0f);
                        hitchImplement.FollowTick(0.02f);
                        Physics.SyncTransforms();
                        Bounds implementBounds = implementHull.bounds;
                        GameObject implementWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        implementWall.name = "Smoke Implement Wall";
                        implementWall.layer = 0;
                        implementWall.transform.position = new Vector3(
                            implementBounds.center.x,
                            1.2f,
                            implementBounds.min.z - 2f);
                        implementWall.transform.localScale = new Vector3(7f, 2.4f, 0.6f);
                        Physics.SyncTransforms();
                        Collider implementWallCollider = implementWall.GetComponent<Collider>();
                        int contactFrames = 0;
                        while (Mathf.Abs(tractor.SpeedMps) > 0.2f && contactFrames++ < 100)
                        {
                            tractor.Tick(0.1f, -1f, 0f);
                            hitchImplement.FollowTick(0.1f);
                        }

                        implementContactOk = Mathf.Abs(tractor.SpeedMps) < 0.2f
                                            && implementWallCollider != null
                                            && !implementHull.bounds.Intersects(implementWallCollider.bounds);
                        UnityEngine.Object.DestroyImmediate(implementWall);

                        if (manualContactPhysics)
                        {
                            Physics.simulationMode = contactMode;
                        }
                    }

                    implementCollisionOk = implementContactOk;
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

                // After the sale the bed must be visibly empty again and the
                // "+N руб." flash has to be showing next to the wallet line.
                grainClearedOk = grainFilledOk
                                 && trailer.GetComponent<TrailerGrainVisual>() != null
                                 && !trailer.GetComponent<TrailerGrainVisual>().IsVisible;
                moneyGainOk = context.UI != null
                              && context.UI.Hud != null
                              && context.UI.Hud.GainText.StartsWith("+");

                vehicleCycleOk = vehiclesOk
                                 && enteredTractor
                                 && exitedTractor
                                 && exitOk
                                 && enteredCombine
                                 && vehiclePlowed > 0
                                 && vehicleSown > 0
                                 && combineHarvested > 0f
                                 && trailerLiters > 0f
                                 && hitchOk
                                 && gHitchOk
                                 && wheelAnimOk
                                 && trailerWheelOk
                                 && attachmentCollisionOk
                                 && machineShoveOk
                                 && pushOk
                                 && serviceOk
                                 && trailerSaleOk
                                 && grainFilledOk
                                 && grainClearedOk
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
                        && context.UI.Hud.HintText.Contains("WASD")
                        && context.UI.Hud.ContextText.Length > 0
                        && context.UI.Hud.StageText.Contains("STAGE 5")
                        && context.UI.Hud.ToastText.Contains("Продано")
                        && moneyGainOk
                        && context.UI.Hud.ClockText.Length > 0;
            }

            bool shopOk = false;
            bool panelsOk = false;
            bool menuOk = false;
            bool calendarOk = false;
            bool environmentPanelOk = false;
            bool moneyGrantOk = false;
            bool savesOk = false;
            bool autosaveOk = false;
            bool marketOk = false;
            bool onlineOk = false;
            bool ratingOk = false;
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

                if (context.Online != null)
                {
                    float localWheat = context.Market.GetLocalMultiplier("wheat");
                    context.Market.SetExternalMultipliers(
                        new Dictionary<string, float> { { "wheat", 1.1f } });
                    bool applied = Mathf.Abs(
                                       context.Market.GetExternalMultiplier("wheat") - 1.1f) < 0.001f
                                   && Mathf.Abs(
                                       context.Market.GetMultiplier("wheat")
                                       - Mathf.Clamp(localWheat * 1.1f, 0.70f, 1.40f)) < 0.001f
                                   && context.Online.StatusText.Length > 0;
                    context.Market.SetExternalMultipliers(null);
                    bool reset = Mathf.Abs(
                        context.Market.GetExternalMultiplier("wheat") - 1f) < 0.001f;
                    onlineOk = applied && reset;
                }

                GamePanels panels = context.UI.Panels;
                ClockSaveData environmentSnapshot = context.Clock.Capture();
                panels.OpenShop();
                bool shopOpen = panels.IsOpen
                                && panels.Current == GamePanel.Shop
                                && UIManager.IsModalOpen;
                panels.OpenMarket();
                bool marketOpen = panels.Current == GamePanel.Market;
                panels.OpenCalendar();
                bool calendarOpen = panels.Current == GamePanel.Calendar;

                bool environmentReady = panels.EnvironmentControlsReady;
                panels.SetTimeOfDay(12f);
                bool timeChanged = Mathf.Abs(context.Clock.Hour - 12f) < 0.01f;
                panels.SetWeather(FarmWeather.Rain);
                bool weatherChanged = context.Environment != null
                                      && context.Environment.CurrentWeather == FarmWeather.Rain
                                      && context.Environment.WeatherOverrideActive;
                panels.SetSeason(12);
                bool seasonChanged = context.Clock.Month == 12
                                     && context.Clock.SeasonName == "Зима";
                string environmentStatus = panels.EnvironmentStatusText;
                panels.UseAutomaticWeather();
                bool weatherAuto = context.Environment != null
                                   && !context.Environment.WeatherOverrideActive;
                context.Clock.Restore(environmentSnapshot);
                context.Environment?.RefreshNow();
                panels.RefreshAll();
                environmentPanelOk = environmentReady
                                     && timeChanged
                                     && weatherChanged
                                     && seasonChanged
                                     && weatherAuto
                                     && environmentStatus.Contains("Погода")
                                     && environmentStatus.Contains("Сезон");

                int moneyBeforeGrant = context.Wallet.Money;
                panels.GrantMoney();
                moneyGrantOk = context.Wallet.Money == moneyBeforeGrant + 100000;
                context.Wallet.Restore(moneyBeforeGrant);
                panels.RefreshAll();

                panels.OpenHelp();
                bool helpOpen = panels.Current == GamePanel.Help;
                panels.OpenMap();
                bool mapOpen = panels.Current == GamePanel.Map;
                panels.OpenSaves();
                bool savesPanelOpen = panels.Current == GamePanel.Saves;
                panels.OpenRating();
                bool ratingOpen = panels.Current == GamePanel.Rating;
                bool ratingRowsOk = context.Rating != null
                                    && context.Rating.Bots != null
                                    && context.Rating.Bots.Count > 0
                                    && context.Rating.GetPlayerRank() >= 1;
                panels.Close();
                bool closed = !panels.IsOpen && !UIManager.IsModalOpen;

                panelsOk = shopOpen && marketOpen && calendarOpen && helpOpen
                           && mapOpen && savesPanelOpen && ratingOpen && closed
                           && ratingRowsOk;

                ratingOk = ratingOpen && ratingRowsOk;

                MainMenu menu = context.UI.Menu;
                if (menu != null)
                {
                    menu.Show();
                    bool menuShown = menu.IsOpen && UIManager.IsModalOpen;
                    menu.Hide();
                    menuOk = menuShown
                             && !menu.IsOpen
                             && !UIManager.IsModalOpen
                             && context.UI.Hud.gameObject.activeSelf;
                }

                FieldGrid calendarField = vehicleField ?? field;
                if (calendarField != null)
                {
                    int testX = calendarField.CellsX / 2;
                    int testZ = calendarField.CellsZ / 2;
                    calendarField.Apply(
                        FieldOperation.Plow, testX, testZ, 1, null, out _);
                    int testSown = calendarField.Apply(
                        FieldOperation.Sow, testX, testZ, 1, "wheat", out _);
                    int skippedHours = panels.SkipToMaturity();
                    FieldCell testCell = calendarField.GetCell(testX, testZ);
                    calendarOk = testSown > 0
                                 && skippedHours > 0
                                 && testCell.GrowthStage >= FieldGrid.GrowthStages - 1;
                }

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
                      && environmentOk && boundaryOk && massOk && themeOk
                      && clockOk
                      && shopOk && panelsOk && menuOk && calendarOk
                      && environmentPanelOk && moneyGrantOk
                      && savesOk && autosaveOk && marketOk && onlineOk
                      && implementCollisionOk
                      && ratingOk;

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
                  + $" env={environmentOk} clock={clockOk} boundary={boundaryOk} mass={massOk} props={pushableProps} theme={themeOk}"
                  + $" cycle={cycleOk} hud={hudOk} font={fontOk} collision={collisionOk}"
                  + $" vehicles={vehiclesOk} vehicleCycle={vehicleCycleOk} exit={exitOk}"
                  + $" vPlowed={vehiclePlowed} vSown={vehicleSown} vHarvest={combineHarvested:0}"
                  + $" trailer={trailerLiters:0} vSale={vehicleSale} hitch={hitchOk} gHitch={gHitchOk} gHitchFar={hitchFarOk} gDock={hitchDockOk} wheels={wheelAnimOk} trailerWheels={trailerWheelOk} attachCollide={attachmentCollisionOk} implementCollide={implementCollisionOk} shove={machineShoveOk} push={pushOk}"
                  + $" service={serviceOk} trailerSale={trailerSaleOk} grain={grainFilledOk}/{grainClearedOk} gain={moneyGainOk} vFuel={combineFuelAfterWork:0.0}"
                  + $" shop={shopOk} owned={shopOwnedBefore}->{shopOwnedAfter}"
                  + $" panels={panelsOk} menu={menuOk} calendar={calendarOk} envPanel={environmentPanelOk} grant={moneyGrantOk} saves={savesOk} autosave={autosaveOk} market={marketOk} online={onlineOk}"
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

        [MenuItem("Tools/Farm3D/Validate Editor Preview")]
        public static void ValidateEditorPreview()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Scene scene = SceneManager.GetActiveScene();
            Game.DestroyEditorPreview();
            Game.BuildEditorPreview(true);

            Transform root = Game.Context != null ? Game.Context.Root : null;
            int renderers = root != null ? root.GetComponentsInChildren<Renderer>().Length : 0;
            int colliders = root != null ? root.GetComponentsInChildren<Collider>().Length : 0;
            bool ok = Game.Ready
                      && root != null
                      && root.name == Game.EditorPreviewRootName
                      && Game.Context.World != null
                      && Game.Context.Vehicles != null
                      && Game.Context.Fields != null
                      && Game.Context.Player != null
                      && Game.Context.Camera != null
                      && root.Find("World/Farmstead") != null
                      && renderers > 100
                      && colliders > 50;

            Debug.Log("FARM3D_PREVIEW_OK=" + ok
                      + " ready=" + Game.Ready
                      + " root=" + (root != null ? root.name : "<null>")
                      + " renderers=" + renderers
                      + " colliders=" + colliders
                      + " roots=" + scene.rootCount
                      + " dirty=" + scene.isDirty);

            Game.DestroyEditorPreview();
            if (!ok)
            {
                throw new Exception("Farm3D editor preview validation failed.");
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

        /// <summary>
        /// Samples the top of the first wheel for one tick. A forward-moving
        /// machine must carry that point toward its nose; a negative dot means
        /// the tyre is visibly rolling backwards.
        /// </summary>
        private static bool WheelRollsForward(
            VehicleWheelVisual wheels,
            Transform vehicleRoot,
            out float forwardDot)
        {
            forwardDot = 0f;
            Transform pivot = wheels != null ? wheels.GetWheelPivot(0) : null;
            if (pivot == null || vehicleRoot == null)
            {
                return false;
            }

            var marker = new GameObject("Wheel Roll Marker");
            marker.transform.SetParent(pivot, true);
            marker.transform.position = pivot.position + vehicleRoot.up * 0.4f;
            Vector3 before = marker.transform.position;
            wheels.Tick(0.1f);
            forwardDot = Vector3.Dot(marker.transform.position - before, vehicleRoot.forward);
            UnityEngine.Object.DestroyImmediate(marker);
            return forwardDot > 0.005f;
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

        /// <summary>
        /// Puts a dynamic prop back at an exact pose with no residual motion.
        /// Used by the contact smoke tests so each collision starts cleanly.
        /// </summary>
        private static void ResetProp(
            Transform prop,
            Rigidbody body,
            Vector3 position,
            Quaternion rotation)
        {
            if (prop == null)
            {
                return;
            }

            if (body != null)
            {
                body.position = position;
                body.rotation = rotation;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.WakeUp();
            }

            prop.SetPositionAndRotation(position, rotation);
            Physics.SyncTransforms();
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
            bootstrap.AddComponent<PreviewWorld>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }
}
