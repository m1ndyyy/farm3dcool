using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Farm3D.Core;
using Farm3D.Economy;
using Farm3D.Fields;
using Farm3D.Player;
using Farm3D.UI;
using Farm3D.Vehicles;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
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
                             && context.Finance != null
                             && context.Loan != null
                             && context.Land != null
                             && context.Fields != null
                             && context.SellPoint != null
                             && context.SellPoints != null
                             && context.SellPoints.Count == 3
                             && context.Storage != null
                             && context.StoragePoint != null
                             && context.Shop != null
                             && context.ShopPoint != null
                             && context.ServiceStation != null
                             && context.SaveManager != null
                             && context.Interaction != null
                             && context.Vehicles != null
                             && context.Environment != null
                             && context.UI.Panels != null
                             && context.UI.Menu != null;

            bool runtimeOk = Application.targetFrameRate == -1
                             && QualitySettings.vSyncCount == 0;

            // Sound bank and loop health: the engine tail must stay as loud as
            // the middle of the clip, otherwise the loop audibly drops out.
            if (context != null && context.Audio != null)
            {
                // Advance the mix once so the music source gets a chance to
                // start before the diagnostic is read.
                context.Audio.Tick(0.2f);
            }

            bool audioOk = context != null
                           && context.Audio != null
                           && context.Audio.ClipCount >= 14
                           && context.Audio.EngineTailRatio > 0.5f
                           && context.Audio.EngineMinRatio > 0.35f
                           && context.Audio.HasMusic;
            string audioDetail = context != null && context.Audio != null
                ? $"clips={context.Audio.ClipCount} tail={context.Audio.EngineTailRatio:0.00}"
                  + $" min={context.Audio.EngineMinRatio:0.00} music={context.Audio.HasMusic}"
                : "clips=0 tail=0";
            string canopyDetail = "skip";

            bool landOk = false;
            bool loanOk = false;
            bool financeOk = false;
            bool landSignModelOk = false;
            if (context != null
                && context.Wallet != null
                && context.Clock != null
                && context.Finance != null
                && context.Loan != null
                && context.Land != null
                && context.Fields != null
                && context.Root != null)
            {
                LandPlot plotC = context.Land.GetPlot("C");
                LandPlot plotD = context.Land.GetPlot("D");
                int cPrice = plotC != null ? plotC.Price : 0;
                int dPrice = plotD != null ? plotD.Price : 0;
                bool cForSale = plotC != null && !plotC.IsOwned;
                bool dForSale = plotD != null && !plotD.IsOwned;
                Transform saleSignC = context.Root.Find("Land For Sale C");
                Transform saleSignD = context.Root.Find("Land For Sale D");
                bool saleSignsBefore = saleSignC != null && saleSignD != null;
                // Stage 9: the sale sign post/board are cached low-poly meshes;
                // the board keeps shadows off like the old primitive cube.
                landSignModelOk = saleSignsBefore
                                  && IsLowPolyProp(saleSignC.Find("Post"), null, true, null, "Sale Sign Post")
                                  && IsLowPolyProp(saleSignC.Find("Board"), null, false, null, "Sale Sign Board")
                                  && IsLowPolyProp(saleSignD.Find("Post"), null, true, null, "Sale Sign Post")
                                  && IsLowPolyProp(saleSignD.Find("Board"), null, false, null, "Sale Sign Board");

                int moneyBeforeLoan = context.Wallet.Money;
                bool borrowed = context.Loan.Borrow(50000);
                bool loanCredited = borrowed
                                    && context.Wallet.Money == moneyBeforeLoan + 50000
                                    && context.Loan.Debt == 50000;
                bool overLimitRejected = !context.Loan.Borrow(200000)
                                         && context.Loan.Debt == 50000;

                int debtBeforeInterest = context.Loan.Debt;
                context.Clock.AdvanceHours(24);
                int interest = Mathf.Max(
                    1,
                    Mathf.CeilToInt(debtBeforeInterest * context.Loan.DailyInterestRate));
                bool interestOk = context.Loan.Debt == debtBeforeInterest + interest
                                  && context.Loan.TotalInterestAccrued == interest;

                int moneyBeforeLand = context.Wallet.Money;
                bool boughtC = context.Land.TryBuy("C");
                bool boughtD = context.Land.TryBuy("D");
                int landSpent = cPrice + dPrice;
                bool landWalletOk = boughtC
                                    && boughtD
                                    && context.Wallet.Money == moneyBeforeLand - landSpent;
                bool landOwned = plotC != null
                                 && plotC.Field != null
                                 && plotC.Field.IsOwned
                                 && plotD != null
                                 && plotD.Field != null
                                 && plotD.Field.IsOwned;
                bool saleSignsGone = context.Root.Find("Land For Sale C") == null
                                     && context.Root.Find("Land For Sale D") == null;

                FinanceCategoryTotal landTotal =
                    context.Finance.GetCategory(FinanceCategory.Land);
                FinanceCategoryTotal loanTotal =
                    context.Finance.GetCategory(FinanceCategory.Loan);
                FinanceCategoryTotal interestTotal =
                    context.Finance.GetCategory(FinanceCategory.Interest);

                financeOk = context.Finance.TotalIncome == 50000
                            && context.Finance.TotalExpense == landSpent + interest
                            && landTotal != null
                            && landTotal.Expense == landSpent
                            && loanTotal != null
                            && loanTotal.Income == 50000
                            && interestTotal != null
                            && interestTotal.Expense == interest;

                landOk = cForSale
                         && dForSale
                         && saleSignsBefore
                         && landWalletOk
                         && landOwned
                         && saleSignsGone;

                loanOk = loanCredited && overLimitRejected && interestOk;
            }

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
            Transform natureBatches = nature != null ? nature.Find("Batches") : null;
            int natureBatchCount = natureBatches != null
                ? natureBatches.GetComponentsInChildren<MeshRenderer>().Length
                : 0;
            int natureRendererCount = nature != null
                ? nature.GetComponentsInChildren<Renderer>().Length
                : 0;
            // Before batching the nature layer had 684 separate renderers
            // (70 trees x 4 parts, 34 rocks, 50 bushes x 2 and 90 grass x 3).
            bool natureBatchesOk = natureBatches != null
                                   && natureBatchCount > 0
                                   && natureBatchCount < 400
                                   && natureRendererCount == natureBatchCount;
            bool meshInstancingOk = Palette.Wood.enableInstancing
                                    && Palette.LeafA.enableInstancing
                                    && Palette.LeafB.enableInstancing
                                    && Palette.Rock.enableInstancing;

            Transform farmSilo = farmstead != null ? farmstead.Find("Farm Silo") : null;
            Transform farmSign = farmstead != null ? farmstead.Find("Farm Sign") : null;
            bool farmsteadOk = farmstead != null
                               && farmstead.Find("Farm House") != null
                               && farmstead.Find("Open Barn") != null
                               && farmSilo != null
                               && farmstead.Find("Fence") != null
                               && farmSign != null
                               && farmstead.Find("Hay Bales") != null;

            // Fence, gate sign and hay bales must use the custom low-poly prop
            // meshes (one merged mesh per fence run) rather than raw cubes and
            // cylinders from CreatePrimitive.
            Transform farmFence = farmstead != null ? farmstead.Find("Fence") : null;
            Transform farmHayBales = farmstead != null ? farmstead.Find("Hay Bales") : null;
            Transform farmSignModel = farmSign != null ? farmSign.Find("Sign Model") : null;
            bool propModelsOk = false;
            string propModelsDetail = "<none>";
            if (farmFence != null && farmHayBales != null && farmSignModel != null)
            {
                int fenceSegments = 0;
                bool fenceMeshes = true;
                Renderer[] fenceRenderers = farmFence.GetComponentsInChildren<Renderer>();
                for (int i = 0; i < fenceRenderers.Length; i++)
                {
                    MeshFilter filter = fenceRenderers[i] != null
                        ? fenceRenderers[i].GetComponent<MeshFilter>()
                        : null;
                    if (filter == null
                        || filter.sharedMesh == null
                        || filter.sharedMesh.name != "Fence Segment"
                        || fenceRenderers[i].transform.parent != farmFence
                        || fenceRenderers[i].GetComponent<BoxCollider>() == null)
                    {
                        fenceMeshes = false;
                        continue;
                    }

                    fenceSegments++;
                }

                MeshFilter signFilter = farmSignModel.GetComponent<MeshFilter>();
                MeshRenderer signRenderer = farmSignModel.GetComponent<MeshRenderer>();
                bool signOk = signFilter != null
                              && signFilter.sharedMesh != null
                              && signFilter.sharedMesh.name == "Farm Sign"
                              && signRenderer != null
                              && signRenderer.sharedMaterials.Length == 2;

                int baleMeshes = 0;
                for (int i = 0; i < farmHayBales.childCount; i++)
                {
                    Transform straw = farmHayBales.GetChild(i).Find("Straw");
                    MeshFilter baleFilter = straw != null ? straw.GetComponent<MeshFilter>() : null;
                    if (baleFilter != null
                        && baleFilter.sharedMesh != null
                        && baleFilter.sharedMesh.name == "Hay Bale"
                        && baleFilter.sharedMesh.subMeshCount == 2)
                    {
                        baleMeshes++;
                    }
                }

                propModelsOk = fenceMeshes
                               && fenceSegments >= 6
                               && fenceSegments == farmFence.childCount
                               && signOk
                               && farmHayBales.childCount == 3
                               && baleMeshes == 3;
                propModelsDetail = $"fence={fenceSegments} sign={signOk} bales={baleMeshes}";
            }

            // Stage 9: roads, pads, signs, barrels, the service station, the
            // farm storage, the shop and the sales points are cached low-poly
            // prop meshes with the same collider shape/material and shadow
            // flags their primitives had. Every prop has one MeshRenderer.
            bool propMeshOk = false;
            string propMeshDetail = "<none>";
            if (context != null && context.World != null && context.Root != null)
            {
                var propFailures = new List<string>();
                int propChecks = 0;
                void ExpectModelProp(
                    string label,
                    Transform target,
                    System.Type colliderType,
                    bool castShadows,
                    PhysicsMaterial colliderMaterial = null,
                    string expectedMesh = null)
                {
                    propChecks++;
                    if (!IsLowPolyProp(
                            target,
                            colliderType,
                            castShadows,
                            colliderMaterial,
                            expectedMesh))
                    {
                        propFailures.Add(label);
                    }
                }

                Transform worldRoot = context.World;
                Transform serviceRoot = context.Root.Find("Service Station");
                Transform storageRoot = context.Root.Find("Farm Storage");
                Transform farmSale = context.Root.Find("Sale Point Ферма");
                Transform elevatorSale = context.Root.Find("Sale Point Элеватор");
                Transform millSale = context.Root.Find("Sale Point Мельница");
                Transform shopRoot = worldRoot.Find("Machinery Shop");
                Transform officeRoot = shopRoot != null ? shopRoot.Find("Shop Office") : null;
                Transform entranceRoot = shopRoot != null ? shopRoot.Find("Shop Entrance") : null;
                Transform hangarRoot = shopRoot != null ? shopRoot.Find("Hangar 1") : null;
                Transform millBody = millSale != null ? millSale.Find("Mill Body") : null;

                // WorldBuilder roads and yard slabs: shadows off, no colliders.
                ExpectModelProp("road", worldRoot.Find("Road"), null, false);
                ExpectModelProp("driveway", worldRoot.Find("Driveway"), null, false);
                ExpectModelProp("yard", worldRoot.Find("Yard"), null, false);

                // ShopArea pads, office walls and hangar structure.
                ExpectModelProp("shopRoad", shopRoot != null ? shopRoot.Find("Shop Access Road") : null, null, false);
                ExpectModelProp("shopApron", shopRoot != null ? shopRoot.Find("Shop Apron") : null, null, false);
                ExpectModelProp("hangarApron", shopRoot != null ? shopRoot.Find("Hangar Apron") : null, null, false);
                ExpectModelProp("officeFloor", officeRoot != null ? officeRoot.Find("Office Floor") : null, null, false);
                ExpectModelProp("officeWall", officeRoot != null ? officeRoot.Find("Office Back Wall") : null, typeof(BoxCollider), true);
                ExpectModelProp("counterTop", officeRoot != null ? officeRoot.Find("Counter Top") : null, null, true);
                ExpectModelProp("entranceBeam", entranceRoot != null ? entranceRoot.Find("Entrance Beam") : null, typeof(BoxCollider), true);
                ExpectModelProp("hangarPad", hangarRoot != null ? hangarRoot.Find("Hangar Pad") : null, null, false);
                ExpectModelProp("hangarRoof", hangarRoot != null ? hangarRoot.Find("Roof") : null, typeof(BoxCollider), true);

                // Service station: the rounded diesel tank keeps a capsule
                // collider with the ground physics material; the pad keeps
                // shadows off and the barrels are mesh-backed without colliders.
                ExpectModelProp("servicePad", serviceRoot != null ? serviceRoot.Find("Service Pad") : null, null, false);
                ExpectModelProp("servicePost", serviceRoot != null ? serviceRoot.Find("Post Front L") : null, typeof(BoxCollider), true, PhysicsMaterials.Ground);
                ExpectModelProp("oilBarrel", serviceRoot != null ? serviceRoot.Find("Oil Barrel A") : null, null, true);
                ExpectModelProp("dieselTank", serviceRoot != null ? serviceRoot.Find("Diesel Tank") : null, typeof(CapsuleCollider), true, PhysicsMaterials.Ground);
                ExpectModelProp("dieselCap", serviceRoot != null ? serviceRoot.Find("Diesel Tank Cap") : null, null, true);

                // Farm storage: apron shadow off, hopper keeps a BoxCollider with
                // the default physics material like the old primitive cube.
                ExpectModelProp("storageApron", storageRoot != null ? storageRoot.Find("Storage Apron") : null, null, false);
                ExpectModelProp("grainHeap", storageRoot != null ? storageRoot.Find("Grain Heap") : null, null, true);
                ExpectModelProp("storageHopper", storageRoot != null ? storageRoot.Find("Intake Hopper") : null, typeof(BoxCollider), true);
                ExpectModelProp("storagePost", storageRoot != null ? storageRoot.Find("Storage Sign Post") : null, null, true);
                ExpectModelProp("storageBoard", storageRoot != null ? storageRoot.Find("Storage Sign Board") : null, null, true);

                // Sales points: pads shadow off, signs mesh-backed, the elevator
                // intake box and the mill tower keep their colliders, the mill
                // blades/axle stay separate decorative meshes and the whole
                // mill body still carries BuildingOcclusionFade.
                ExpectModelProp("farmPad", farmSale != null ? farmSale.Find("Sale Pad") : null, null, false);
                ExpectModelProp("farmSignPost", farmSale != null ? farmSale.Find("Sign Post") : null, null, true, null, "Sale Point Sign Post");
                ExpectModelProp("farmSignBoard", farmSale != null ? farmSale.Find("Sign Board") : null, null, true, null, "Sale Point Sign Board");
                ExpectModelProp("elevatorPad", elevatorSale != null ? elevatorSale.Find("Sale Pad") : null, null, false);
                ExpectModelProp("elevatorHopper", elevatorSale != null ? elevatorSale.Find("Intake Hopper") : null, null, true);
                ExpectModelProp("millPad", millSale != null ? millSale.Find("Sale Pad") : null, null, false);
                ExpectModelProp("millTower", millBody != null ? millBody.Find("Mill Tower") : null, typeof(CapsuleCollider), true);
                ExpectModelProp("millCap", millBody != null ? millBody.Find("Mill Cap") : null, null, true);
                ExpectModelProp("millDoor", millBody != null ? millBody.Find("Mill Door") : null, null, true);
                ExpectModelProp("millBlades", millBody != null ? millBody.Find("Mill Blades/Mill Blade 0") : null, null, true, null, "Mill Blade");
                ExpectModelProp("millAxle", millBody != null ? millBody.Find("Mill Blades/Mill Axle") : null, null, true);

                // Capsule colliders must match the old primitive cylinder volume.
                CapsuleCollider tankCapsule = serviceRoot != null && serviceRoot.Find("Diesel Tank") != null
                    ? serviceRoot.Find("Diesel Tank").GetComponent<CapsuleCollider>()
                    : null;
                bool tankShapeOk = tankCapsule != null
                                   && tankCapsule.direction == 1
                                   && Mathf.Abs(tankCapsule.radius - 1.15f) < 0.01f
                                   && Mathf.Abs(tankCapsule.height - 2.5f) < 0.01f
                                   && Mathf.Abs(tankCapsule.center.y) < 0.01f;
                CapsuleCollider towerCapsule = millBody != null && millBody.Find("Mill Tower") != null
                    ? millBody.Find("Mill Tower").GetComponent<CapsuleCollider>()
                    : null;
                bool towerShapeOk = towerCapsule != null
                                    && towerCapsule.direction == 1
                                    && Mathf.Abs(towerCapsule.radius - 1.5f) < 0.01f
                                    && Mathf.Abs(towerCapsule.height - 8f) < 0.01f;
                bool millFadeOk = millBody != null
                                  && millBody.GetComponent<BuildingOcclusionFade>() != null;
                if (!tankShapeOk)
                {
                    propFailures.Add("tankShape");
                }

                if (!towerShapeOk)
                {
                    propFailures.Add("towerShape");
                }

                if (!millFadeOk)
                {
                    propFailures.Add("millFade");
                }

                propMeshOk = propFailures.Count == 0;
                propMeshDetail = propMeshOk
                    ? $"props={propChecks} tankCapsule={tankShapeOk} towerCapsule={towerShapeOk} millFade={millFadeOk}"
                    : "failed=" + string.Join(",", propFailures);
            }

            Transform shopArea = context != null && context.World != null
                ? context.World.Find("Machinery Shop")
                : null;
            Transform shopOffice = shopArea != null ? shopArea.Find("Shop Office") : null;
            Transform shopEntrance = shopArea != null ? shopArea.Find("Shop Entrance") : null;
            Transform hangarOne = shopArea != null ? shopArea.Find("Hangar 1") : null;
            TextMeshPro hangarLabel = hangarOne != null
                ? hangarOne.GetComponentInChildren<TextMeshPro>()
                : null;
            Physics.SyncTransforms();
            int builtHangars = 0;
            bool shopBaysClear = ShopArea.Bays.Length == ShopArea.BayCount;
            for (int i = 0; i < ShopArea.BayCount; i++)
            {
                if (shopArea != null && shopArea.Find("Hangar " + (i + 1)) != null)
                {
                    builtHangars++;
                }

                if (!ShopArea.IsBayClear(ShopArea.Bays[i]))
                {
                    shopBaysClear = false;
                }
            }

            bool shopAreaOk = shopArea != null
                              && shopOffice != null
                              && shopEntrance != null
                              && builtHangars == ShopArea.BayCount
                              && shopBaysClear
                              && hangarLabel != null
                              && hangarLabel.text.Contains("АНГАР")
                              && shopOffice.GetComponentInChildren<TextMeshPro>() != null
                              && context != null
                              && context.ShopPoint != null
                              && Vector3.Distance(
                                  context.ShopPoint.transform.position,
                                  ShopArea.ShopPointPosition) < 0.1f
                              && Vector3.Distance(
                                  context.ShopPoint.transform.position,
                                  new Vector3(10f, 0f, -88f)) > 30f;

            // Roofs of the shop hangars fade out while the camera focus is
            // inside the bay and come back after the player drives out.
            bool hangarRoofOk = false;
            string hangarRoofDetail = "<none>";
            if (hangarOne != null && ShopArea.Bays.Length > 0)
            {
                HangarRoofFade roofFade = hangarOne.GetComponent<HangarRoofFade>();
                if (roofFade != null)
                {
                    Vector3 inside = ShopArea.Bays[0].ClearCenter;
                    Vector3 outside = inside + new Vector3(0f, 0f, 40f);

                    var roof = hangarOne.Find("Roof").GetComponent<Renderer>();
                    var originalMaterial = roof.sharedMaterial;
                    roofFade.UpdateVisibility(outside);
                    bool solidOutside = !roofFade.IsHidden && originalMaterial != null;

                    roofFade.UpdateVisibility(inside);
                    bool hiddenInside = roofFade.IsHidden
                                        && roof.sharedMaterial.shader.name == "Farm3D/RoofFade"
                                        && Mathf.Abs(roof.sharedMaterial.color.a - HangarRoofFade.HiddenAlpha) < .01f;

                    roofFade.UpdateVisibility(outside);
                    bool restored = !roofFade.IsHidden && roof.sharedMaterial == originalMaterial;

                    hangarRoofOk = solidOutside && hiddenInside && restored;
                    hangarRoofDetail = $"solid={solidOutside} hidden={hiddenInside} restored={restored}";
                }
            }

            // Solid buildings fade while they cover the camera ray to the
            // focus and restore their original materials afterwards.
            bool buildingFadeOk = false;
            string buildingFadeDetail = "<none>";
            BuildingOcclusionFade officeFade = shopOffice != null
                ? shopOffice.GetComponent<BuildingOcclusionFade>()
                : null;
            if (officeFade != null && officeFade.Targets != null && officeFade.Targets.Length > 0)
            {
                Bounds officeBounds = officeFade.WorldBounds;
                Vector3 officeFocus = officeBounds.center
                                      + new Vector3(0f, 0f, officeBounds.extents.z + 5f);
                Vector3 officeCamera = officeBounds.center
                                       - new Vector3(0f, 0f, officeBounds.extents.z + 15f);
                officeFade.Tick(30f, officeCamera, officeFocus);
                bool officeHidden = officeFade.IsHidden
                                    && officeFade.Alpha <= officeFade.HiddenAlpha + 0.01f
                                    && officeFade.Targets[0].sharedMaterial.shader.name == "Farm3D/RoofFade";

                Vector3 clearFocus = officeBounds.center
                                     - new Vector3(0f, 0f, officeBounds.extents.z + 5f);
                Vector3 clearCamera = clearFocus - new Vector3(0f, 0f, 20f);
                officeFade.Tick(30f, clearCamera, clearFocus);
                bool officeRestored = !officeFade.IsHidden && officeFade.Alpha > 0.99f;
                bool labelsIntact = Array.TrueForAll(
                    officeFade.Targets,
                    renderer => renderer != null && renderer.GetComponent<TMP_Text>() == null);
                buildingFadeOk = officeHidden && officeRestored && labelsIntact
                                 && officeFade.Targets.Length >= 3;
                buildingFadeDetail = $"officeTargets={officeFade.Targets.Length} hidden={officeHidden} restored={officeRestored} labels={labelsIntact} alpha={officeFade.Alpha:0.00}";
            }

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
            bool startDaylightOk = environment != null && environment.Daylight01 >= 0.7f;
            bool environmentOk = environment != null
                                 && environment.Sun != null
                                 && !string.IsNullOrEmpty(environment.WeatherName)
                                 && startDaylightOk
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
            Transform islandGround = context != null && context.World != null
                ? context.World.Find("Ground")
                : null;
            Transform islandWater = context != null && context.World != null
                ? context.World.Find("Water")
                : null;
            // The map is an island now: the coast is a ring of many invisible
            // walls instead of four square ones, and the ground is a mesh.
            Vector3 coastNorth = IslandShape.CoastPoint(Mathf.PI * 0.5f);
            bool boundaryOk = boundary != null
                              && boundary.childCount >= IslandShape.Segments / 2
                              && Physics.CheckSphere(
                                  new Vector3(coastNorth.x, 5f, coastNorth.z),
                                  1.5f)
                              && !Physics.CheckSphere(new Vector3(0f, 5f, 0f), 1f)
                              && islandGround != null
                              && islandGround.GetComponent<MeshFilter>() != null
                              && islandGround.GetComponent<MeshCollider>() != null
                              && islandWater != null
                              && islandWater.GetComponent<Collider>() == null
                              && WorldBounds.Contains(Vector3.zero)
                              && !WorldBounds.Contains(new Vector3(400f, 0f, 0f))
                              && IslandShape.Contains(0f, 0f)
                              && !IslandShape.Contains(400f, 0f);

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

            bool iconsOk = true;
            foreach (FarmIcon icon in Enum.GetValues(typeof(FarmIcon)))
            {
                Sprite sprite = FarmIcons.Get(icon);
                if (sprite == null || sprite.texture == null || sprite.rect.width < 1f)
                {
                    iconsOk = false;
                }
            }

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

            // Every catalog crop has to map to its own plant silhouette, so a
            // new crop cannot silently fall back to the wheat mesh.
            bool cropVarietyOk = context != null && context.Crops != null;
            if (cropVarietyOk)
            {
                string[] requiredCrops =
                {
                    "wheat", "barley", "oats", "canola", "corn",
                    "sorghum", "sunflower", "soy", "beet", "grass"
                };
                var shapes = new HashSet<CropShape>();
                for (int i = 0; i < requiredCrops.Length; i++)
                {
                    CropDefinition crop = context.Crops.Get(requiredCrops[i]);
                    if (crop == null || !shapes.Add(CropMeshFactory.ShapeFor(crop.Id)))
                    {
                        cropVarietyOk = false;
                    }
                }
            }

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
            bool cropOptimizationOk = false;
            string cropOptimizationDetail = "<skipped>";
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
                    CropVisualizer clumps = context.Fields.Visualizers[3];
                    clumps.RefreshNow();

                    // A sown cell must draw a full field stand, not a few
                    // isolated stalks: 30-36 multi-stalk clumps per cell in
                    // drill rows at the ripe stage.
                    cropClumpsOk = clumps.InstanceCount > 0
                                   && clumps.InstanceCount
                                      >= clumps.VisibleCells * CropVisualizer.MinClumpsPerCell
                                   && clumps.InstanceCount
                                      <= clumps.VisibleCells * CropVisualizer.MaxClumpsPerCell;

                    // Chunks must cache their draw arrays, cull against a
                    // camera, keep both colour tones, and switch to the 4x4
                    // enlarged far stand when zoomed far out.
                    bool cropLastDrawOk = clumps.LastDraw.Chunks == clumps.ChunkCount
                                          && clumps.LastDraw.VisibleChunks == clumps.ChunkCount
                                          && clumps.LastDraw.CulledChunks == 0
                                          && clumps.LastDraw.DrawCalls == clumps.ChunkCount
                                          && clumps.LastDraw.Instances == clumps.InstanceCount
                                          && clumps.LastDraw.FarChunks == 0;
                    bool cropLayoutOk = clumps.ChunkCount > 1
                                        && clumps.InstanceCount
                                           >= clumps.VisibleCells * CropVisualizer.MinClumpsPerCell
                                        && clumps.InstanceCount
                                           <= clumps.VisibleCells * CropVisualizer.MaxClumpsPerCell
                                        && clumps.ColorVariantCount >= 2
                                        && clumps.FarInstanceCount
                                           == clumps.VisibleCells * CropVisualizer.FarClumpsPerCell;

                    var probeGo = new GameObject("Crop Optimization Probe");
                    probeGo.hideFlags = HideFlags.HideAndDontSave;
                    var probeCamera = probeGo.AddComponent<Camera>();
                    probeCamera.enabled = false;
                    probeCamera.orthographic = true;
                    probeCamera.aspect = 1f;
                    probeCamera.nearClipPlane = 0.1f;
                    probeCamera.farClipPlane = 200f;
                    probeCamera.orthographicSize = 5f;
                    probeCamera.transform.position = field.Origin
                                                    + new Vector3(16f, 30f, 16f);
                    probeCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    CropVisualizer.VisibilityStats nearStats =
                        clumps.MeasureForCamera(probeCamera);

                    probeCamera.orthographicSize = 20f;
                    probeCamera.transform.position = field.Center
                                                    + new Vector3(0f, 30f, 0f);
                    CropVisualizer.VisibilityStats farStats =
                        clumps.MeasureForCamera(probeCamera);
                    UnityEngine.Object.DestroyImmediate(probeGo);

                    bool cropCullingOk = nearStats.VisibleChunks >= 1
                                         && nearStats.VisibleChunks < clumps.ChunkCount
                                         && nearStats.CulledChunks
                                            == clumps.ChunkCount - nearStats.VisibleChunks
                                         && !nearStats.FarLod
                                         && nearStats.NearChunks == nearStats.VisibleChunks
                                         && nearStats.FarChunks == 0
                                         && nearStats.Instances > 0;
                    bool cropFarLodOk = farStats.FarLod
                                        && farStats.FarChunks == farStats.VisibleChunks
                                        && farStats.NearChunks == 0
                                        && farStats.Instances > 0
                                        && farStats.Instances <= clumps.FarInstanceCount
                                        && farStats.Instances < clumps.InstanceCount;

                    cropOptimizationOk = cropLastDrawOk
                                         && cropLayoutOk
                                         && cropCullingOk
                                         && cropFarLodOk;
                    cropOptimizationDetail = $"chunks={clumps.ChunkCount}"
                                             + $" cells={clumps.VisibleCells}"
                                             + $" inst={clumps.InstanceCount}"
                                             + $" farInst={clumps.FarInstanceCount}"
                                             + $" culled={nearStats.CulledChunks}"
                                             + $" nearVis={nearStats.VisibleChunks}"
                                             + $" nearInst={nearStats.Instances}"
                                             + $" farVis={farStats.VisibleChunks}"
                                             + $" farDraw={farStats.Instances}"
                                             + $" farLod={farStats.FarLod}";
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

                var residue = context.Fields.Visualizers[3];
                residue.RefreshNow();
                bool stubbleOk = residue.StubbleCells == harvestedCells && residue.InstanceCount == harvestedCells;
                Debug.Log($"FARM3D_STUBBLE tiles={residue.StubbleCells} harvested={harvestedCells}");
                cycleOk = stubbleOk && plowed == cellCount
                          && sown == cellCount
                          && fertilized == cellCount * 2
                          && grown
                          && harvestedCells == cellCount
                          && harvestedLiters > 0f
                          && earned > 0
                          && after == before + earned
                          && context.Cargo.TotalLiters <= 0.01f;
            }

            // Stage 9: the batched nature chunks are culled per camera by
            // toggling Renderer.enabled only. A disabled probe camera lets the
            // smoke test measure distance and frustum culling deterministically.
            bool natureCullOk = false;
            string natureCullDetail = "<skipped>";
            NatureRenderCuller natureCuller = nature != null
                ? nature.GetComponent<NatureRenderCuller>()
                : null;
            if (natureCuller != null && natureBatches != null)
            {
                int batchChildren = natureBatches.childCount;
                NatureRenderCuller.CullStats restoredStats = natureCuller.MeasureForCamera(null);
                bool setupOk = natureCuller.RendererCount == natureRendererCount
                               && natureRendererCount == natureBatchCount
                               && restoredStats.Total == natureRendererCount
                               && restoredStats.Visible == natureRendererCount
                               && restoredStats.Culled == 0;

                var natureProbeGo = new GameObject("Nature Cull Probe");
                natureProbeGo.hideFlags = HideFlags.HideAndDontSave;
                var natureProbe = natureProbeGo.AddComponent<Camera>();
                natureProbe.enabled = false;
                natureProbe.orthographic = true;
                natureProbe.aspect = 1f;
                natureProbe.nearClipPlane = 0.1f;
                natureProbe.farClipPlane = 200f;
                natureProbe.orthographicSize = 80f;

                natureProbe.transform.position = new Vector3(1000f, 100f, 1000f);
                natureProbe.transform.rotation = Quaternion.identity;
                NatureRenderCuller.CullStats farStats = natureCuller.MeasureForCamera(natureProbe);
                bool farOk = farStats.Total == natureRendererCount
                             && farStats.Visible == 0
                             && farStats.DistanceCulled == natureRendererCount
                             && farStats.Culled == natureRendererCount;

                // A top-down camera over the map centre: some chunks are in
                // view, the rest are rejected by the frustum while every
                // renderer stays well inside the 210 m distance limit.
                natureProbe.transform.position = new Vector3(0f, 80f, 0f);
                natureProbe.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                NatureRenderCuller.CullStats partialStats = natureCuller.MeasureForCamera(natureProbe);
                Renderer[] natureRenderers = nature.GetComponentsInChildren<Renderer>();
                int activeRenderers = 0;
                for (int i = 0; i < natureRenderers.Length; i++)
                {
                    if (natureRenderers[i] != null && natureRenderers[i].enabled)
                    {
                        activeRenderers++;
                    }
                }

                bool partialOk = partialStats.Total == natureRendererCount
                                 && partialStats.Visible > 0
                                 && partialStats.Visible < natureRendererCount
                                 && partialStats.FrustumCulled > 0
                                 && partialStats.Visible + partialStats.Culled == natureRendererCount
                                 && activeRenderers == partialStats.Visible
                                 && nature.GetComponentsInChildren<Renderer>(true).Length
                                    == natureRendererCount
                                 && nature.gameObject.activeInHierarchy
                                 && natureBatches.gameObject.activeSelf
                                 && natureBatches.childCount == batchChildren;

                UnityEngine.Object.DestroyImmediate(natureProbeGo);
                NatureRenderCuller.CullStats restoreStats = natureCuller.MeasureForCamera(null);
                Renderer[] restoredRenderers = nature.GetComponentsInChildren<Renderer>(true);
                int restoredEnabled = 0;
                for (int i = 0; i < restoredRenderers.Length; i++)
                {
                    if (restoredRenderers[i] != null && restoredRenderers[i].enabled)
                    {
                        restoredEnabled++;
                    }
                }

                natureCuller.SetAllVisible();
                bool restoreOk = restoreStats.Total == natureRendererCount
                                 && restoreStats.Visible == natureRendererCount
                                 && restoreStats.Culled == 0
                                 && restoredRenderers.Length == natureRendererCount
                                 && restoredEnabled == natureRendererCount
                                 && natureBatches.childCount == batchChildren;
                natureCullOk = setupOk && farOk && partialOk && restoreOk;
                natureCullDetail = $"renderers={natureRendererCount}"
                                   + $" far={farStats.Visible}/{farStats.DistanceCulled}"
                                   + $" partial={partialStats.Visible}/{partialStats.FrustumCulled}"
                                   + $" restored={restoredEnabled}/{restoredRenderers.Length}";
            }

            bool vehiclesOk = false;
            bool vehicleCycleOk = false;
            bool seatedPoseOk = false;
            bool standPoseOk = false;
            bool combineSeatOk = false;
            bool hitchOk = false;
            bool detachSpeedOk = false;
            string detachSpeedInfo = "<skipped>";
            bool detachReverseOk = false;
            string detachReverseInfo = "<skipped>";
            bool exitOk = false;
            bool gHitchOk = false;
            bool hitchFarOk = false;
            bool hitchDockOk = false;
            bool wheelAnimOk = false;
            bool pushOk = false;
            bool machineShoveOk = false;
            bool trailerWheelOk = false;
            bool attachmentCollisionOk = false;
            bool trailerSwingOk = false;
            bool trailerMeshOk = false;
            bool implementCollisionOk = false;
            bool chassisSweepOk = false;
            bool reverseClearanceOk = false;
            string reverseInfo = "<skipped>";
            bool impactWearOk = false;
            string impactWearInfo = "<skipped>";
            bool headlightsOk = false;
            bool baleHullsOk = false;
            bool serviceOk = false;
            bool serviceStationOk = false;
            bool trailerSaleOk = false;
            bool grainFilledOk = false;
            bool grainFloorOk = false;
            bool grainClearedOk = false;
            bool augerOk = false;
            bool moneyGainOk = false;
            int vehiclePlowed = 0;
            int vehicleSown = 0;
            int vehicleSale = 0;
            float combineHarvested = 0f;
            float trailerLiters = 0f;
            float grainFloorY = 0f;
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
                                      && context.Player.gameObject.activeSelf
                                      && vehicles.PlayerSeated
                                      && context.Player.transform.IsChildOf(tractor.transform);

                // The model has to switch from the walk rig to the procedural
                // seat pose and the pelvis has to land on the actual cushion.
                PlayerVisual seatedVisual = context.Player != null
                    ? context.Player.GetComponentInChildren<PlayerVisual>(true)
                    : null;
                Animator seatedAnimator = seatedVisual != null
                    ? seatedVisual.GetComponent<Animator>()
                    : null;
                float seatHipDelta = seatedVisual != null
                    ? seatedVisual.HipsPosition.y
                      - (vehicles.LastSeatWorldPosition.y + seatedVisual.HipsAboveSeatMeters)
                    : 999f;
                seatedPoseOk = enteredTractor
                               && seatedVisual != null
                               && seatedVisual.IsSeated
                               && seatedAnimator != null
                               && !seatedAnimator.enabled
                               && Mathf.Abs(seatHipDelta) < 0.06f;
                Debug.Log("FARM3D_SEAT seated=" + seatedPoseOk
                          + " hipDelta=" + seatHipDelta.ToString("0.000")
                          + " seatY=" + vehicles.LastSeatWorldPosition.y.ToString("0.00")
                          + " hipsY=" + (seatedVisual != null
                              ? seatedVisual.HipsPosition.y.ToString("0.00")
                              : "<none>")
                          + " animator=" + (seatedAnimator != null && seatedAnimator.enabled));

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
                                     && context.Player.gameObject.activeSelf
                                     && !vehicles.PlayerSeated
                                     && !context.Player.transform.IsChildOf(tractor.transform);

                // Exiting has to return the rig to the animated Idle pose.
                standPoseOk = seatedVisual != null
                              && !seatedVisual.IsSeated
                              && seatedAnimator != null
                              && seatedAnimator.enabled;
                Debug.Log("FARM3D_SEAT stand=" + standPoseOk
                          + " animator=" + (seatedAnimator != null && seatedAnimator.enabled));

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
                combineSeatOk = enteredCombine
                                && seatedVisual != null
                                && seatedVisual.IsSeated
                                && seatedAnimator != null
                                && !seatedAnimator.enabled
                                && Mathf.Abs(
                                    seatedVisual.HipsPosition.y
                                    - (vehicles.LastSeatWorldPosition.y
                                       + seatedVisual.HipsAboveSeatMeters)) < 0.06f;
                Debug.Log("FARM3D_SEAT combine=" + combineSeatOk
                          + " seatY=" + vehicles.LastSeatWorldPosition.y.ToString("0.00")
                          + " hipsY=" + (seatedVisual != null
                              ? seatedVisual.HipsPosition.y.ToString("0.00")
                              : "<none>"));
                vehicles.SetWorkLowered(true);
                for (int i = 0; i < 90; i++)
                {
                    combine.Tick(0.1f, 1f, 0f);
                }

                vehicles.SetWorkLowered(false);
                CombineHarvester harvester = combine.GetComponent<CombineHarvester>();
                combineHarvested = harvester != null ? harvester.Tank.TotalLiters : 0f;
                combineFuelAfterWork = combine.FuelL;

                // The auger is mounted on the top-left flank and swings 90
                // degrees out over the left side, so the unloading trailer is
                // parked four metres to the left with the spout over the bed.
                Vector3 unloadSpot = combine.transform.position
                                     - combine.transform.right * 4.0f;
                trailer.Teleport(unloadSpot, combine.transform.eulerAngles.y);
                Physics.SyncTransforms();
                vehicles.UnloadCombine();
                trailerLiters = trailer.Cargo.TotalLiters;

                // The grain block must appear inside the bed as soon as the
                // combine transfers liters into the trailer.
                TrailerGrainVisual grainVisual = trailer.GetComponent<TrailerGrainVisual>();
                grainFilledOk = grainVisual != null && grainVisual.IsVisible;
                grainFloorY = grainVisual != null ? grainVisual.FloorY : 0f;
                // The pile must start on the bed floor (about 0.96 m in this
                // trailer), not on the chassis below it.
                grainFloorOk = grainFilledOk
                               && grainFloorY > 0.80f
                               && grainFloorY < 1.30f;

                // The unloading auger has to swing out of its folded pose and
                // pour while the tank empties: it used to be missing, so the
                // transfer was invisible.
                GrainAuger auger = harvester != null ? harvester.Auger : null;
                if (auger != null)
                {
                    bool spoutOk = auger.TryGetSpout(out _);
                    for (int i = 0; i < 20; i++)
                    {
                        auger.Tick(0.05f);
                    }

                    // Mid-animation: the tube swung out to the side and is
                    // over the trailer, the stream is visible and the tank
                    // transfer happened.
                    bool gotMidSpout = auger.TryGetSpout(out Vector3 spout);
                    bool overTrailer = spoutOk
                                       && gotMidSpout
                                       && Mathf.Abs(spout.x - trailer.transform.position.x) < 1.6f
                                       && Mathf.Abs(spout.z - trailer.transform.position.z) < 3.2f;
                    augerOk = overTrailer
                              && trailerLiters > 0.5f
                              && auger.IsDeployed
                              && auger.PipeVisible
                              && Mathf.Abs(auger.SwingAngle) <= 2f
                              && auger.StreamParticleCount > 0
                              && auger.Streaming;
                    Debug.Log("FARM3D_AUGER mid spout=" + (gotMidSpout ? spout.ToString("0.00") : "<none>")
                              + " local=" + (gotMidSpout ? combine.transform.InverseTransformPoint(spout).ToString("0.00") : "<none>")
                              + " trailer=" + trailer.transform.position.ToString("0.00")
                              + " over=" + overTrailer + " deployed=" + auger.IsDeployed
                              + " visible=" + auger.PipeVisible
                              + " angle=" + auger.SwingAngle.ToString("0.0")
                              + " streaming=" + auger.Streaming + " drops=" + auger.StreamParticleCount
                              + " progress=" + auger.DeployProgress.ToString("0.00"));

                    for (int i = 0; i < 60; i++)
                    {
                        auger.Tick(0.05f);
                    }

                    // After the pour the tube swings back to the left edge of
                    // the grain tank behind the cab, so its spout must sit on
                    // the rear-left half of the hull instead of hanging over
                    // the header, the cab or open air.
                    bool hiddenSpoutOk = auger.TryGetSpout(out Vector3 hiddenSpout);
                    Vector3 localSpout = combine.transform.InverseTransformPoint(hiddenSpout);
                    bool stowedOk = hiddenSpoutOk
                                    && auger.IsHidden
                                    && auger.PipeVisible
                                    && auger.SlideProgress <= 0.01f
                                    && Mathf.Abs(auger.SwingAngle + 90f) <= 1f
                                    && localSpout.x < -0.6f
                                    && localSpout.x > -1.8f
                                    && localSpout.z < -1.6f
                                    && localSpout.z > -3.4f;
                    augerOk &= stowedOk && !auger.Streaming && !auger.IsDeployed;
                    Debug.Log("FARM3D_AUGER hidden spout="
                              + (hiddenSpoutOk ? hiddenSpout.ToString("0.00") : "<none>")
                              + " local=" + (hiddenSpoutOk ? localSpout.ToString("0.00") : "<none>")
                              + " stowed=" + stowedOk + " hidden=" + auger.IsHidden
                              + " visible=" + auger.PipeVisible
                              + " angle=" + auger.SwingAngle.ToString("0.0")
                              + " swing=" + auger.SlideProgress.ToString("0.00")
                              + " streaming=" + auger.Streaming
                              + " deployed=" + auger.IsDeployed
                              + " progress=" + auger.DeployProgress.ToString("0.00"));
                }
                else
                {
                    augerOk = false;
                }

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

                    // Swing test: the trailer is transform-driven, so a turn
                    // can wedge its side into a wall. Depenetration must shove
                    // it back out instead of letting it clip through.
                    vehicles.TeleportVehicle(tractor, new Vector3(120f, 0f, 60f), 0f);
                    trailer.FollowTick(0.02f);
                    Physics.SyncTransforms();
                    Bounds swingHull = trailerHull.bounds;
                    GameObject swingWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    swingWall.name = "Smoke Swing Wall";
                    swingWall.layer = 0;
                    swingWall.transform.position = new Vector3(
                        swingHull.center.x + swingHull.extents.x * 0.5f,
                        1.2f,
                        swingHull.center.z);
                    swingWall.transform.localScale = new Vector3(2f, 2.4f, 4f);
                    Physics.SyncTransforms();
                    Collider swingWallCollider = swingWall.GetComponent<Collider>();
                    bool swingOverlapped = trailerHull.bounds.Intersects(swingWallCollider.bounds);
                    trailer.FollowTick(0.05f);
                    Physics.SyncTransforms();
                    bool swingCleared = !trailerHull.bounds.Intersects(swingWallCollider.bounds);
                    trailerSwingOk = swingOverlapped && swingCleared;
                    UnityEngine.Object.DestroyImmediate(swingWall);

                    // A real building uses a non-convex MeshCollider. Reverse
                    // the rig into the silo: the full-size hull and the pose
                    // sweep must stop the trailer at the curved wall instead
                    // of letting the model pass through it. A shallow overlap
                    // afterwards must also be pushed back out.
                    Transform meshBuilding = farmstead != null
                        ? farmstead.Find("Farm Silo")
                        : null;
                    MeshCollider buildingCollider = meshBuilding != null
                        ? meshBuilding.GetComponentInChildren<MeshCollider>()
                        : null;
                    if (buildingCollider != null)
                    {
                        Bounds buildingBounds = buildingCollider.bounds;
                        Vector3 meshStart = new Vector3(
                            buildingBounds.center.x,
                            0f,
                            buildingBounds.min.z - 8f);
                        vehicles.TeleportVehicle(tractor, meshStart, 180f);
                        trailer.transform.position = trailer.HitchPoint;
                        trailer.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                        Physics.SyncTransforms();

                        bool startClear = !Physics.ComputePenetration(
                            trailerHull,
                            trailerHull.transform.position,
                            trailerHull.transform.rotation,
                            buildingCollider,
                            buildingCollider.transform.position,
                            buildingCollider.transform.rotation,
                            out _,
                            out _);
                        float gapBefore = buildingBounds.min.z - trailerHull.bounds.max.z;
                        Vector3 tractorBeforeDrive = tractor.transform.position;

                        for (int i = 0; i < 80; i++)
                        {
                            tractor.Tick(0.1f, -1f, 0f);
                            trailer.FollowTick(0.1f);
                        }

                        Physics.SyncTransforms();
                        bool drivePenetrating = Physics.ComputePenetration(
                            trailerHull,
                            trailerHull.transform.position,
                            trailerHull.transform.rotation,
                            buildingCollider,
                            buildingCollider.transform.position,
                            buildingCollider.transform.rotation,
                            out _,
                            out _);
                        float gapAfter = buildingBounds.min.z - trailerHull.bounds.max.z;
                        float driveDistance = Vector3.Distance(
                            tractorBeforeDrive,
                            tractor.transform.position);
                        bool driveOk = startClear
                                       && !buildingCollider.convex
                                       && !drivePenetrating
                                       && driveDistance > 0.5f
                                       && gapAfter > -0.05f
                                       && gapAfter < 0.6f;

                        // Nudge the stopped rig 0.3 m into the silo; the
                        // depenetration fallback must push it back out.
                        tractor.transform.position += Vector3.forward * 0.3f;
                        trailer.transform.position = trailer.HitchPoint;
                        Physics.SyncTransforms();
                        bool shallowStart = Physics.ComputePenetration(
                            trailerHull,
                            trailerHull.transform.position,
                            trailerHull.transform.rotation,
                            buildingCollider,
                            buildingCollider.transform.position,
                            buildingCollider.transform.rotation,
                            out _,
                            out _);
                        Vector3 recoveryStart = tractor.transform.position;
                        trailer.FollowTick(0.05f);
                        Physics.SyncTransforms();
                        bool recovered = !Physics.ComputePenetration(
                            trailerHull,
                            trailerHull.transform.position,
                            trailerHull.transform.rotation,
                            buildingCollider,
                            buildingCollider.transform.position,
                            buildingCollider.transform.rotation,
                            out _,
                            out _);
                        float recoveryPush = Vector3.Distance(
                            recoveryStart,
                            tractor.transform.position);
                        bool recoveryOk = shallowStart
                                          && recovered
                                          && recoveryPush > 0.05f;

                        trailerMeshOk = driveOk && recoveryOk;
                        Debug.Log("FARM3D_MESH drive=" + driveOk
                                  + " clear0=" + startClear
                                  + " pen=" + drivePenetrating
                                  + " gap0=" + gapBefore.ToString("0.00")
                                  + " gap=" + gapAfter.ToString("0.00")
                                  + " moved=" + driveDistance.ToString("0.00")
                                  + " shallow=" + shallowStart
                                  + " recovered=" + recovered
                                  + " push=" + recoveryPush.ToString("0.00")
                                  + " hull=" + trailerHull.bounds.size);

                        vehicles.TeleportVehicle(
                            tractor,
                            new Vector3(120f, 0f, 60f),
                            0f);
                        trailer.FollowTick(0.02f);
                    }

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
                    // Turn against a wall, then start with the header embedded
                    // by 15 cm and demand a normal-speed reverse escape.
                    for (int i = 0; i < 12; i++) combine.Tick(.05f, 1f, 1f);
                    Physics.SyncTransforms();
                    bool turnClear = !Physics.ComputePenetration(headerCollider, headerTransform.position,
                        headerTransform.rotation, headerWallCollider, headerWall.transform.position,
                        headerWall.transform.rotation, out _, out _);
                    Vector3 trapped = combine.transform.position;
                    trapped.z += headerWallCollider.bounds.min.z - headerCollider.bounds.max.z + .15f;
                    combine.Teleport(trapped, combine.transform.eulerAngles.y);
                    Physics.SyncTransforms();
                    for (int i = 0; i < 12; i++) combine.Tick(.05f, -1f, 0f);
                    Physics.SyncTransforms();
                    bool escaped = headerCollider.bounds.max.z < headerWallCollider.bounds.min.z - .35f;
                    headerBlockOk &= turnClear && escaped;
                    Debug.Log($"FARM3D_ESCAPE turn={turnClear} reverse={escaped} speed={combine.SpeedMps}");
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
                              + " trailerMesh=" + trailerMeshOk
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
                    && trailerSwingOk
                    && trailerMeshOk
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

                // G while rolling must release the trailer without treating
                // its hull, still touching the rear, as a wall. Before the
                // geometric overlap guard the first sweep stopped the tractor
                // dead. The rig is rebuilt at a clean spot first: dragging an
                // attached trailer across the map would be read as a sweep
                // collision and pull the tractor back.
                vehicles.DetachTrailer();
                vehicles.TeleportVehicle(tractor, new Vector3(60f, 0f, 50f), 0f);
                trailer.Teleport(new Vector3(60f, 0f, 46.5f), 0f);
                vehicles.AttachTrailer();
                for (int i = 0; i < 12; i++)
                {
                    trailer.FollowTick(0.1f);
                }

                for (int i = 0; i < 24; i++)
                {
                    tractor.Tick(0.1f, 1f, 0f);
                    trailer.FollowTick(0.1f);
                }

                float speedBeforeDetach = Mathf.Abs(tractor.SpeedMps);
                Vector3 positionBeforeDetach = tractor.transform.position;
                vehicles.DetachTrailer();
                for (int i = 0; i < 12; i++)
                {
                    tractor.Tick(0.1f, 1f, 0f);
                }

                float movedAfterDetach = Vector3.Distance(
                    tractor.transform.position,
                    positionBeforeDetach);
                detachSpeedOk = speedBeforeDetach > 3f
                                && movedAfterDetach > 1.5f
                                && Mathf.Abs(tractor.SpeedMps) > 1f;
                detachSpeedInfo = $"speed={speedBeforeDetach:0.0}"
                                  + $" moved={movedAfterDetach:0.0}"
                                  + $" after={tractor.SpeedMps:0.0}";
                Debug.Log("FARM3D_DETACH " + detachSpeedInfo);

                // Detach while standing, reverse into the abandoned trailer and
                // then pull forward again. The overlap guard must not expire
                // while the boxes still touch, otherwise reversing wedges the
                // tractor inside the hull and no direction can free it.
                vehicles.DetachTrailer();
                vehicles.TeleportVehicle(tractor, new Vector3(60f, 0f, 50f), 0f);
                trailer.Teleport(new Vector3(60f, 0f, 46.5f), 0f);
                vehicles.AttachTrailer();
                for (int i = 0; i < 12; i++)
                {
                    trailer.FollowTick(0.1f);
                }

                // Reverse into the abandoned trailer until the chassis touches
                // its hull, then pull forward at the real 60 fps. Creeping out
                // of the overlap at 0.22 * step per frame used to look like a
                // permanent stall; the guard must let the tractor drive clear.
                Physics.SyncTransforms();
                vehicles.DetachTrailer();
                Physics.SyncTransforms();
                // Batch mode has no Update loop. Advance the trailer's shove
                // alongside the tractor so it can actually yield on contact.
                MachineShove trailerShove = trailer.GetComponent<MachineShove>();
                Vector3 reverseStart = tractor.transform.position;
                for (int i = 0; i < 8; i++)
                {
                    tractor.Tick(0.1f, -1f, 0f);
                    trailerShove?.Tick(.1f);
                    Physics.SyncTransforms();
                }

                Vector3 reverseEnd = tractor.transform.position;
                float reversed = Vector3.Distance(reverseStart, reverseEnd);
                for (int i = 0; i < 180; i++)
                {
                    tractor.Tick(1f / 60f, 1f, 0f);
                }

                float forwardAfterReverse = Vector3.Distance(
                    reverseEnd,
                    tractor.transform.position);
                detachReverseOk = reversed > 0.03f
                                  && forwardAfterReverse > 5f
                                  && Mathf.Abs(tractor.SpeedMps) > 4f;
                detachReverseInfo = $"back={reversed:0.00}"
                                    + $" fwd={forwardAfterReverse:0.0}"
                                    + $" after={tractor.SpeedMps:0.0}";
                Debug.Log("FARM3D_DETACH_REVERSE " + detachReverseInfo);

                // Parked machines are kinematic, so a normal solver contact
                // can never move them. This checks the dedicated ram shove.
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
                        trailerShove.Tick(.1f);
                        Physics.SyncTransforms();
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

                // The road sweep must use each machine's own chassis box.
                // Before this check the sweep was one shared 1.05 m probe, so
                // the combine rear drove straight through fences.
                BoxCollider tractorHull = tractor != null
                    ? tractor.GetComponent<BoxCollider>()
                    : null;
                BoxCollider combineHull = combine != null
                    ? combine.GetComponent<BoxCollider>()
                    : null;
                chassisSweepOk = tractorHull != null
                                 && combineHull != null
                                 && Mathf.Abs(tractor.BodyHalfExtents.z - tractorHull.size.z * 0.5f) < 0.01f
                                 && Mathf.Abs(combine.BodyHalfExtents.z - combineHull.size.z * 0.5f) < 0.01f
                                 && Mathf.Abs(tractor.BodyHalfExtents.x - tractorHull.size.x * 0.5f) < 0.01f
                                 && Mathf.Abs(combine.BodyHalfExtents.x - combineHull.size.x * 0.5f) < 0.01f
                                 // The combine is the longer machine, so the two
                                 // probes must differ instead of sharing a size.
                                 && combine.BodyHalfExtents.z - tractor.BodyHalfExtents.z > 0.2f;

                reverseClearanceOk = ReversesIntoWallWithoutClipping(
                    vehicles, combine, out reverseInfo);

                impactWearOk = ImpactWearOk(
                    vehicles, tractor, vehicleField, out impactWearInfo);

                headlightsOk = MachineLightsSwitchOk(tractor)
                               && MachineLightsSwitchOk(combine);

                baleHullsOk = BaleHullSizesOk(context.World != null
                    ? context.World.Find("Farmstead/Hay Bales")
                    : null);

                int moneyBeforeService = context.Wallet.Money;
                serviceOk = vehicles.Service(combine)
                            && combine.FuelL >= combine.FuelCapacityL - 0.01f
                            && combine.WearPercent <= 0.01f
                            && context.Wallet.Money <= moneyBeforeService;
                bool serviceSoundOk = context.Audio != null
                                      && context.Audio.LastOneShot == "Service";

                int moneyBeforeStation = context.Wallet.Money;
                combine.RestoreState(combine.FuelCapacityL * 0.5f, 25f);
                bool stationRefuelOk = vehicles.RefuelAtStation(combine)
                                       && combine.FuelL >= combine.FuelCapacityL - 0.01f
                                       && combine.WearPercent > 24f;
                bool stationRepairOk = vehicles.RepairAtStation(combine)
                                       && combine.WearPercent <= 0.01f;

                // Temporarily park the combine on the station pad to verify
                // that the zone exposes it to the service panel.
                bool stationListsCombine = false;
                bool stationRangeOk = false;
                bool canopyFadeOk = false;
                if (context.ServiceStation != null)
                {
                    HangarRoofFade canopy = context.ServiceStation.CanopyFade;
                    if (canopy != null)
                    {
                        Vector3 canopyFocus = context.ServiceStation.transform.position;
                        canopy.UpdateVisibility(canopyFocus);
                        bool canopyHidden = canopy.IsHidden;
                        canopy.UpdateVisibility(canopyFocus + new Vector3(0f, 0f, 40f));
                        bool canopyRestored = !canopy.IsHidden;
                        canopyFadeOk = canopyHidden && canopyRestored;
                        canopyDetail = $"hidden={canopyHidden} restored={canopyRestored}";
                    }

                    Vector3 probePosition = combine.transform.position;
                    Quaternion probeRotation = combine.transform.rotation;
                    combine.transform.position = context.ServiceStation.transform.position;
                    combine.transform.rotation = probeRotation;
                    Physics.SyncTransforms();

                    IReadOnlyList<VehicleController> stationFleet = context.ServiceStation.NearbyVehicles;
                    for (int i = 0; i < stationFleet.Count; i++)
                    {
                        if (stationFleet[i] == combine)
                        {
                            stationListsCombine = true;
                        }
                    }

                    combine.transform.position = probePosition;
                    combine.transform.rotation = probeRotation;
                    Physics.SyncTransforms();

                    stationRangeOk = context.ServiceStation.IsInRange(
                                         context.ServiceStation.transform.position)
                                     && !context.ServiceStation.IsInRange(Vector3.zero);
                }

                serviceStationOk = stationRangeOk
                                   && stationListsCombine
                                   && stationRefuelOk
                                   && stationRepairOk
                                   && serviceSoundOk
                                   && canopyFadeOk
                                   && context.Wallet.Money < moneyBeforeStation;

                vehicles.PlaceTrailerNear(context.SellPoint.transform.position);
                int moneyBeforeSale = context.Wallet.Money;
                vehicleSale = context.SellPoint.SellAll();
                trailerSaleOk = vehicleSale > 0
                                && trailer.Cargo.TotalLiters <= 0.01f
                                && context.Wallet.Money == moneyBeforeSale + vehicleSale
                                && context.Audio != null
                                && context.Audio.LastOneShot == "Sale";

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
                                 && seatedPoseOk
                                 && standPoseOk
                                 && combineSeatOk
                                 && exitOk
                                 && enteredCombine
                                 && vehiclePlowed > 0
                                 && vehicleSown > 0
                                 && combineHarvested > 0f
                                 && trailerLiters > 0f
                                 && hitchOk
                                 && detachSpeedOk
                                 && detachReverseOk
                                 && gHitchOk
                                 && wheelAnimOk
                                 && trailerWheelOk
                                 && attachmentCollisionOk
                                 && machineShoveOk
                                 && pushOk
                                 && serviceOk
                                 && trailerSaleOk
                                 && grainFilledOk
                                 && grainFloorOk
                                 && grainClearedOk
                                 && augerOk
                                 && !vehicles.IsDriving
                                 && context.Player.gameObject.activeSelf
                                 && !vehicles.PlayerSeated;
            }

            bool hudOk = false;
            bool hudDiagOk = false;
            bool uiF4Ok = false;
            string uiF4Detail = "<none>";
            if (context != null && context.UI != null && context.UI.Hud != null && context.Wallet != null)
            {
                context.UI.Hud.RefreshNow();
                hudOk = context.UI.Hud.MoneyText == Format.Money(context.Wallet.Money)
                        && context.UI.Hud.ToolText.Contains("Плуг")
                        && context.UI.Hud.CargoText.Contains("0 л")
                        && context.UI.Hud.DateText.Contains("марта")
                        && context.UI.Hud.HintText.Contains("WASD")
                        && context.UI.Hud.ContextText.Length > 0
                        && context.UI.Hud.transform.Find("Stage Badge") == null
                        && context.UI.Hud.ToastText.Contains("Продано")
                        && moneyGainOk
                        && context.UI.Hud.ClockText.Length > 0;

                // The FPS card is opt-in: hidden on start, shown by F2, hidden
                // again by a second press.
                hudDiagOk = !context.UI.Hud.DiagnosticsVisible;
                context.UI.Hud.ToggleDiagnostics();
                hudDiagOk = hudDiagOk && context.UI.Hud.DiagnosticsVisible;
                context.UI.Hud.ToggleDiagnostics();
                hudDiagOk = hudDiagOk && !context.UI.Hud.DiagnosticsVisible;

                // Stage 9: H keeps toggling only the busy HUD overlay, while F4
                // hides/restores HUD, panels and menu together via UIManager
                // without deactivating roots or closing anything.
                UIManager ui = context.UI;
                HUD hud = ui.Hud;
                GamePanels hudPanels = ui.Panels;
                MainMenu hudMenu = ui.Menu;
                CanvasGroup hudGroup = hud.GetComponent<CanvasGroup>();
                CanvasGroup panelsGroup = hudPanels != null
                    ? hudPanels.GetComponent<CanvasGroup>()
                    : null;
                CanvasGroup menuGroup = hudMenu != null
                    ? hudMenu.GetComponent<CanvasGroup>()
                    : null;
                bool hudWasVisible = hud.gameObject.activeSelf;
                bool overlayStart = hud.OverlayHidden;
                bool hudHelpOk = hudPanels != null
                                 && hudPanels.HelpText.Contains("F4")
                                 && hudPanels.HelpText.Contains("H —")
                                 && hudPanels.HelpText.Contains("часть интерфейса")
                                 && hudPanels.HelpText.Contains("весь интерфейс");
                bool hudHintOk = hud.HintText.Contains("F4")
                                 && hud.HintText.Contains("H —");

                hud.ToggleOverlay();
                bool partialHidden = hud.OverlayHidden
                                     && !hud.AllHidden
                                     && !ui.AllHidden
                                     && hud.gameObject.activeSelf
                                     && ui.HudAlpha > 0.999f;
                hud.ToggleOverlay();
                bool partialRestored = !hud.OverlayHidden
                                       && !hud.AllHidden
                                       && !ui.AllHidden
                                       && hud.gameObject.activeSelf;

                ui.ToggleAll();
                bool allHidden = ui.AllHidden
                                 && hud.AllHidden
                                 && hudPanels != null
                                 && hudPanels.InterfaceHidden
                                 && hudMenu != null
                                 && hudMenu.InterfaceHidden
                                 && ui.HudAlpha <= 0.001f
                                 && ui.PanelsAlpha <= 0.001f
                                 && ui.MenuAlpha <= 0.001f
                                 && hud.gameObject.activeSelf
                                 && hudGroup != null
                                 && !hudGroup.interactable
                                 && !hudGroup.blocksRaycasts
                                 && panelsGroup != null
                                 && !panelsGroup.interactable
                                 && !panelsGroup.blocksRaycasts
                                 && menuGroup != null
                                 && !menuGroup.interactable
                                 && !menuGroup.blocksRaycasts;

                ui.ToggleAll();
                bool allRestored = !ui.AllHidden
                                   && !hud.AllHidden
                                   && hudPanels != null
                                   && !hudPanels.InterfaceHidden
                                   && hudMenu != null
                                   && !hudMenu.InterfaceHidden
                                   && ui.HudAlpha > 0.999f
                                   && ui.PanelsAlpha > 0.999f
                                   && ui.MenuAlpha > 0.999f
                                   && hud.gameObject.activeSelf
                                   && hudGroup != null
                                   && hudGroup.interactable
                                   && hudGroup.blocksRaycasts
                                   && panelsGroup != null
                                   && panelsGroup.interactable
                                   && panelsGroup.blocksRaycasts
                                   && menuGroup != null
                                   && menuGroup.interactable
                                   && menuGroup.blocksRaycasts;

                hud.ToggleAll();
                bool wrapperHidden = ui.AllHidden
                                     && hud.AllHidden
                                     && ui.HudAlpha <= 0.001f;
                hud.ToggleAll();
                bool wrapperRestored = !ui.AllHidden
                                       && !hud.AllHidden
                                       && ui.HudAlpha > 0.999f;

                // The H overlay state must survive an F4 round trip.
                hud.ToggleOverlay();
                bool overlayWasHidden = hud.OverlayHidden;
                ui.ToggleAll();
                bool overlayKeptHidden = hud.OverlayHidden && hud.AllHidden;
                ui.ToggleAll();
                bool overlayStillHidden = hud.OverlayHidden && !hud.AllHidden;
                hud.ToggleOverlay();
                bool overlayBack = !hud.OverlayHidden;

                uiF4Ok = hudWasVisible
                         && !overlayStart
                         && hudHelpOk
                         && hudHintOk
                         && partialHidden
                         && partialRestored
                         && allHidden
                         && allRestored
                         && wrapperHidden
                         && wrapperRestored
                         && overlayWasHidden
                         && overlayKeptHidden
                         && overlayStillHidden
                         && overlayBack;
                uiF4Detail = $"help={hudHelpOk} hint={hudHintOk}"
                             + $" h={partialHidden}/{partialRestored}"
                             + $" f4={allHidden}/{allRestored}"
                             + $" wrapper={wrapperHidden}/{wrapperRestored}"
                             + $" keepH={overlayKeptHidden}/{overlayStillHidden}";
            }

            bool shopOk = false;
            bool hangarBlockOk = false;
            bool hangarSpawnOk = false;
            string hangarDetail = "skip";
            bool panelsOk = false;
            bool cropScrollOk = false;
            bool menuOk = false;
            bool uiF4PanelModalOk = false;
            bool uiF4MenuModalOk = false;
            bool calendarOk = false;
            bool environmentPanelOk = false;
            bool moneyGrantOk = false;
            bool savesOk = false;
            bool autosaveOk = false;
            bool saveScreenOk = false;
            bool migrationOk = false;
            bool timedAutosaveOk = false;
            bool saveInfoOk = false;
            bool newestSaveOk = false;
            bool marketOk = false;
            bool onlineOk = false;
            bool ratingOk = false;
            bool siloOk = false;
            bool tierOk = false;
            string tierDetail = "skipped";
            string saveDetail = "skip";
            float savedStockCorn = 0f;
            float savedMillSold = 0f;
            int shopOwnedBefore = 0;
            int shopOwnedAfter = 0;
            int savedMoney = 0;
            int savedPlowed = 0;
            float savedHour = 0f;
            int savedVehicleCount = 0;
            int savedDebt = 0;
            int savedFinanceIncome = 0;
            bool savedLandOwned = false;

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

                SellPoint farmPoint = context.GetSalesPoint("farm");
                SellPoint elevatorPoint = context.GetSalesPoint("elevator");
                SellPoint millPoint = context.GetSalesPoint("mill");
                bool salesNetworkOk = context.SellPoints != null
                                      && context.SellPoints.Count == 3
                                      && farmPoint != null
                                      && elevatorPoint != null
                                      && millPoint != null;

                bool pricingOk = false;
                if (salesNetworkOk)
                {
                    float farmSpot = farmPoint.GetPricePer1000L("wheat");
                    float elevatorSpot = elevatorPoint.GetPricePer1000L("wheat");
                    float millSpot = millPoint.GetPricePer1000L("wheat");
                    float farmBulk = farmPoint.GetPricePer1000L("wheat", 30000f);
                    float elevatorBulk = elevatorPoint.GetPricePer1000L("wheat", 30000f);
                    float millBulk = millPoint.GetPricePer1000L("wheat", 30000f);
                    pricingOk = millSpot > farmSpot + 1f
                                && farmSpot > elevatorSpot + 1f
                                && elevatorBulk > farmBulk + 1f
                                && farmBulk > millBulk + 1f;
                }

                var storageHold = new CargoHold(20000f);
                storageHold.Add("wheat", 5000f);
                float deposited = context.Storage.DepositFrom(storageHold);
                bool depositOk = Mathf.Abs(deposited - 5000f) < 0.5f
                                 && Mathf.Abs(context.Storage.GetLiters("wheat") - 5000f) < 0.5f
                                 && storageHold.TotalLiters < 0.5f;
                float withdrawn = context.Storage.WithdrawTo("wheat", storageHold, 2000f);
                bool withdrawOk = Mathf.Abs(withdrawn - 2000f) < 0.5f
                                  && Mathf.Abs(context.Storage.GetLiters("wheat") - 3000f) < 0.5f
                                  && Mathf.Abs(storageHold.GetLiters("wheat") - 2000f) < 0.5f;
                storageHold.Clear();
                float filled = context.Storage.WithdrawFill(storageHold);
                bool fillOk = Mathf.Abs(filled - 3000f) < 0.5f
                              && context.Storage.TotalLiters < 0.5f
                              && Mathf.Abs(storageHold.GetLiters("wheat") - 3000f) < 0.5f;

                storageHold.Clear();
                storageHold.Add("corn", 4321f);
                context.Storage.DepositCrop(storageHold, "corn");
                bool stockStored = Mathf.Abs(context.Storage.GetLiters("corn") - 4321f) < 0.5f;

                float soldBefore = millPoint != null ? millPoint.GetSoldToday("wheat") : 0f;
                int moneyBeforeSale = context.Wallet.Money;
                context.Cargo.Clear();
                context.Cargo.Add("wheat", 100f);
                int millSale = millPoint != null ? millPoint.SellAll() : 0;
                bool saleOk = millSale > 0
                              && context.Wallet.Money > moneyBeforeSale
                              && millPoint != null
                              && Mathf.Abs(millPoint.GetSoldToday("wheat") - (soldBefore + 100f)) < 0.5f;

                ClockSaveData daySnapshot = context.Clock.Capture();
                context.Clock.AdvanceHours(24);
                bool dailyResetOk = farmPoint != null
                                    && elevatorPoint != null
                                    && millPoint != null
                                    && farmPoint.TotalSoldToday < 0.5f
                                    && elevatorPoint.TotalSoldToday < 0.5f
                                    && millPoint.TotalSoldToday < 0.5f;
                context.Clock.Restore(daySnapshot);

                savedStockCorn = context.Storage.GetLiters("corn");
                siloOk = salesNetworkOk
                         && pricingOk
                         && depositOk
                         && withdrawOk
                         && fillOk
                         && stockStored
                         && saleOk
                         && dailyResetOk;

                GamePanels panels = context.UI.Panels;
                ClockSaveData environmentSnapshot = context.Clock.Capture();
                panels.OpenShop();
                bool shopOpen = panels.IsOpen
                                && panels.Current == GamePanel.Shop
                                && UIManager.IsModalOpen;

                // F4 while a panel is open hides the whole UI but must keep
                // that panel open on the same page, and restore it afterwards.
                context.UI.SetAllHidden(true);
                bool shopHiddenOk = context.UI.AllHidden
                                    && panels.IsOpen
                                    && panels.Current == GamePanel.Shop
                                    && panels.InterfaceHidden
                                    && panels.CanvasAlpha <= 0.001f
                                    && context.UI.HudAlpha <= 0.001f
                                    && context.UI.MenuAlpha <= 0.001f
                                    && context.UI.Hud != null
                                    && context.UI.Hud.AllHidden
                                    && UIManager.IsModalOpen
                                    && !context.UI.Hud.gameObject.activeSelf;
                context.UI.SetAllHidden(false);
                bool shopRestoredOk = !context.UI.AllHidden
                                      && panels.IsOpen
                                      && panels.Current == GamePanel.Shop
                                      && !panels.InterfaceHidden
                                      && panels.CanvasAlpha > 0.999f
                                      && context.UI.HudAlpha > 0.999f
                                      && context.UI.MenuAlpha > 0.999f
                                      && context.UI.Hud != null
                                      && !context.UI.Hud.AllHidden
                                      && UIManager.IsModalOpen
                                      && !context.UI.Hud.gameObject.activeSelf;
                uiF4PanelModalOk = shopHiddenOk && shopRestoredOk;

                panels.OpenMarket();
                bool marketOpen = panels.Current == GamePanel.Market;
                bool marketScrollOk = panels.MarketScrollReady;
                panels.OpenWarehouse();
                bool warehouseOpen = panels.Current == GamePanel.Warehouse;
                bool warehouseScrollOk = panels.WarehouseScrollReady;
                cropScrollOk = marketScrollOk && warehouseScrollOk;
                panels.OpenFinance();
                bool financeOpen = panels.Current == GamePanel.Finance
                                   && panels.FinanceReady
                                   && panels.FinanceSummaryText.Contains("чистый капитал");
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
                panels.OpenService();
                bool servicePanelOpen = panels.Current == GamePanel.Service;
                panels.Close();
                bool closed = !panels.IsOpen && !UIManager.IsModalOpen;

                panelsOk = shopOpen && marketOpen && warehouseOpen && financeOpen && calendarOpen && helpOpen
                           && mapOpen && savesPanelOpen && ratingOpen && servicePanelOpen && closed
                           && ratingRowsOk && cropScrollOk;

                ratingOk = ratingOpen && ratingRowsOk;

                MainMenu menu = context.UI.Menu;
                if (menu != null)
                {
                    menu.Show();
                    bool menuShown = menu.IsOpen && UIManager.IsModalOpen;
                    bool menuArtOk = menu.BackdropReady && menu.ButtonCount >= 5;

                    // F4 over the main menu hides the menu without closing it
                    // and restores the batch-mode fade (alpha 1) afterwards.
                    context.UI.SetAllHidden(true);
                    bool menuHiddenOk = context.UI.AllHidden
                                        && menu.IsOpen
                                        && menu.InterfaceHidden
                                        && menu.CanvasAlpha <= 0.001f
                                        && context.UI.MenuAlpha <= 0.001f
                                        && context.UI.HudAlpha <= 0.001f
                                        && context.UI.PanelsAlpha <= 0.001f
                                        && UIManager.IsModalOpen
                                        && context.UI.Hud != null
                                        && !context.UI.Hud.gameObject.activeSelf;
                    context.UI.SetAllHidden(false);
                    bool menuRestoredOk = !context.UI.AllHidden
                                          && menu.IsOpen
                                          && !menu.InterfaceHidden
                                          && menu.CanvasAlpha > 0.999f
                                          && context.UI.MenuAlpha > 0.999f
                                          && context.UI.HudAlpha > 0.999f
                                          && context.UI.PanelsAlpha > 0.999f
                                          && UIManager.IsModalOpen
                                          && context.UI.Hud != null
                                          && !context.UI.Hud.gameObject.activeSelf;
                    uiF4MenuModalOk = menuHiddenOk && menuRestoredOk;

                    menu.Hide();
                    menuOk = menuShown
                             && menuArtOk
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

                MachineDefinition blockedTractor = context.Shop.Catalog != null
                    ? context.Shop.Catalog.Get("tractor_blue")
                    : null;
                VehicleController testTractor = context.Vehicles.Tractor;
                Vector3 tractorHome = testTractor != null
                    ? testTractor.transform.position
                    : Vector3.zero;
                float tractorHomeYaw = testTractor != null
                    ? testTractor.transform.eulerAngles.y
                    : 0f;

                bool occupiedBayDetected = false;
                bool occupiedBayReleased = false;
                if (testTractor != null && ShopArea.Bays.Length > 0)
                {
                    context.Vehicles.TeleportVehicle(
                        testTractor,
                        ShopArea.Bays[0].SpawnPosition,
                        ShopArea.Bays[0].Yaw);
                    Physics.SyncTransforms();
                    occupiedBayDetected = !ShopArea.IsBayClear(ShopArea.Bays[0])
                                          && context.Vehicles.ClearHangarCount
                                          == ShopArea.Bays.Length - 1;
                    context.Vehicles.TeleportVehicle(testTractor, tractorHome, tractorHomeYaw);
                    Physics.SyncTransforms();
                    occupiedBayReleased = ShopArea.IsBayClear(ShopArea.Bays[0]);
                }

                // A machine parked on the drive-out strip also counts as an
                // obstruction: the bay is skipped even though its interior is
                // free, so the delivered machine cannot be boxed in.
                bool exitBlockDetected = false;
                if (ShopArea.Bays.Length > 0)
                {
                    GameObject exitBlocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    exitBlocker.name = "Smoke Exit Blocker";
                    exitBlocker.transform.SetParent(context.Root, false);
                    exitBlocker.transform.position = ShopArea.Bays[0].ExitCenter;
                    exitBlocker.transform.localScale = new Vector3(1.6f, 1.6f, 1.6f);
                    Physics.SyncTransforms();
                    exitBlockDetected = !ShopArea.IsBayClear(ShopArea.Bays[0])
                                        && context.Vehicles.ClearHangarCount
                                        == ShopArea.Bays.Length - 1;
                    RuntimeUtility.Destroy(exitBlocker);
                    Physics.SyncTransforms();
                }

                // A blocked bay must reject delivery without creating or
                // charging anything. Every bay is blocked for this probe.
                int blockedTractorBefore = context.Shop.OwnedCount("tractor_blue");
                int implementsBeforeBlock = context.Vehicles.Implements.Count;
                int moneyBeforeBlock = context.Wallet.Money;
                var bayBlockers = new List<GameObject>();
                for (int i = 0; i < ShopArea.Bays.Length; i++)
                {
                    GameObject blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    blocker.name = "Smoke Bay Blocker " + (i + 1);
                    blocker.transform.SetParent(context.Root, false);
                    blocker.transform.position = ShopArea.Bays[i].ClearCenter;
                    blocker.transform.localScale = new Vector3(1.6f, 1.6f, 1.6f);
                    bayBlockers.Add(blocker);
                }

                Physics.SyncTransforms();
                bool blockedPurchaseRejected = blockedTractor != null
                                               && !context.Vehicles.Purchase(
                                                   blockedTractor,
                                                   out string blockedReason)
                                               && !string.IsNullOrEmpty(blockedReason)
                                               && context.Shop.OwnedCount("tractor_blue") == blockedTractorBefore
                                               && context.Vehicles.Implements.Count == implementsBeforeBlock
                                               && context.Wallet.Money == moneyBeforeBlock;

                for (int i = 0; i < bayBlockers.Count; i++)
                {
                    RuntimeUtility.Destroy(bayBlockers[i]);
                }

                Physics.SyncTransforms();
                bool baysFreeAgain = true;
                for (int i = 0; i < ShopArea.Bays.Length; i++)
                {
                    if (!ShopArea.IsBayClear(ShopArea.Bays[i]))
                    {
                        baysFreeAgain = false;
                    }
                }

                hangarBlockOk = occupiedBayDetected
                                && occupiedBayReleased
                                && exitBlockDetected
                                && blockedPurchaseRejected
                                && baysFreeAgain;
                hangarDetail = "occupied=" + occupiedBayDetected
                               + " released=" + occupiedBayReleased
                               + " exit=" + exitBlockDetected
                               + " rejected=" + blockedPurchaseRejected
                               + " clear=" + baysFreeAgain;

                int moneyBeforeBuy = context.Wallet.Money;
                shopOwnedBefore = context.Shop.OwnedCount("plow");
                bool duplicateRejected = !context.Shop.Buy("plow");
                shopOwnedAfter = context.Shop.OwnedCount("plow");
                shopOk = duplicateRejected && shopOwnedBefore == 1
                         && shopOwnedAfter == shopOwnedBefore
                         && context.Wallet.Money == moneyBeforeBuy && hangarBlockOk;
                context.Wallet.Add(ShopSystem.DrawPrice);
                shopOk &= context.Shop.Draw() && context.Shop.DrawCount == 1
                          && context.Wallet.Money == moneyBeforeBuy + context.Shop.LastPrize;
                context.Wallet.Restore(moneyBeforeBuy);

                autosaveOk = SaveSystem.GetInfo(SaveSystem.AutoSlot).Exists;

                // Tier progression: a newer tier replaces the machine it
                // supersedes instead of taking a second hangar bay, and the
                // trade-in pays back half of the old machine's list price.
                // Runs before the save block so the snapshot and the recorded
                // wallet/finance values already include the trade-in refund.
                MachineDefinition baseTractor = context.Shop.Catalog != null
                    ? context.Shop.Catalog.Get("tractor")
                    : null;
                MachineDefinition blueTractor = context.Shop.Catalog != null
                    ? context.Shop.Catalog.Get("tractor_blue")
                    : null;
                if (blueTractor != null)
                {
                    int tractorsBefore = context.Shop.OwnedCount("tractor");
                    int blueBefore = context.Shop.OwnedCount("tractor_blue");
                    bool replaced = tractorsBefore > 0;
                    int refund = replaced && baseTractor != null
                        ? Mathf.RoundToInt(baseTractor.Price * 0.5f)
                        : 0;
                    int tierMoneyBefore = context.Wallet.Money;
                    context.Wallet.Add(400000);
                    int tierCash = context.Wallet.Money;
                    bool tierBought = context.Shop.Buy(blueTractor.Id);
                    VehicleController blueVehicle = context.Vehicles.Tractors.Count > 0
                        ? context.Vehicles.Tractors[context.Vehicles.Tractors.Count - 1]
                        : null;
                    int expectedMoney = tierCash - blueTractor.Price + refund;

                    hangarSpawnOk = blueVehicle != null && Vector3.Distance(
                        blueVehicle.transform.position, ShopArea.Bays[0].SpawnPosition) < 0.25f
                        && ShopArea.FitsInsideBay(ShopArea.Bays[0], CollectMachineBounds(blueVehicle.gameObject));
                    shopOk &= hangarSpawnOk;
                    tierOk = tierBought
                             && context.Shop.OwnedCount("tractor_blue") == blueBefore + 1
                             && context.Shop.OwnedCount("tractor")
                                == tractorsBefore - (replaced ? 1 : 0)
                             && context.Wallet.Money == expectedMoney
                             && blueVehicle != null
                             && blueVehicle.MachineId == "tractor_blue";
                    tierDetail = "bought=" + tierBought
                                 + " blue=" + context.Shop.OwnedCount("tractor_blue")
                                 + " base=" + context.Shop.OwnedCount("tractor")
                                 + " refund=" + refund
                                 + " money=" + context.Wallet.Money
                                 + " id=" + (blueVehicle != null ? blueVehicle.MachineId : "<null>");
                    context.Wallet.Restore(tierMoneyBefore);
                }

                // All tiers must use the same body and a separately painted header.
                var yellow = context.Shop.Catalog.Get("combine_yellow");
                GameObject yellowCombineModel = ModelLibrary.Load(yellow.ModelPath);
                bool yellowModelOk = yellow.ModelPath == context.Shop.Catalog.Get("combine_red").ModelPath
                                     && yellowCombineModel != null && !yellowCombineModel.activeInHierarchy
                                     && yellowCombineModel.GetComponentInChildren<MeshRenderer>(true) != null;
                var probe = new GameObject("Machine model smoke probe");
                int checkedModels = 0;
                void CheckModel(string path)
                {
                    var template = ModelLibrary.Load(path);
                    var copy = ModelLibrary.Attach(path, probe.transform);
                    bool valid = template != null && !template.activeInHierarchy
                                 && copy != null && copy.activeInHierarchy
                                 && copy.GetComponentInChildren<Renderer>() != null;
                    if (!valid) Debug.LogError("Invalid vehicle template or instance: " + path);
                    yellowModelOk &= valid;
                    checkedModels++;
                    RuntimeUtility.Destroy(copy);
                }
                foreach (var spec in context.Shop.Catalog.Machines) CheckModel(spec.ModelPath);
                CheckModel(context.Shop.Catalog.Get(MachineCatalog.Lamba).ModelPath);
                CheckModel(context.Shop.Catalog.Get(MachineCatalog.Rusty).ModelPath);
                CheckModel("Models/Vehicles/CombineHeader");
                RuntimeUtility.Destroy(probe);
                tierDetail += $" checkedModels={checkedModels}";
                tierOk = tierOk && yellowModelOk;
                tierDetail += " yellowModel=" + yellowModelOk;

                savedMoney = context.Wallet.Money;
                savedHour = context.Clock.Hour;
                savedPlowed = vehicleField != null
                    ? vehicleField.CountSoil(SoilState.Plowed)
                    : 0;
                savedDebt = context.Loan != null ? context.Loan.Debt : 0;
                savedFinanceIncome = context.Finance != null
                    ? context.Finance.TotalIncome
                    : 0;
                savedLandOwned = context.Land != null
                                 && context.Land.IsOwned("C")
                                 && context.Land.IsOwned("D");

                // Calendar and field tests above advance time and clear the
                // daily sale counters, so seed the mill counter again right
                // before the snapshot. This proves the v3 sales block survives
                // save/load with its volume penalty intact.
                SellPoint savedMill = context.GetSalesPoint("mill");
                if (savedMill != null)
                {
                    savedMill.RestoreSales(new SalesPointSaveData
                    {
                        Id = "mill",
                        SoldToday = new List<CargoEntry>
                        {
                            new CargoEntry("wheat", 777f)
                        }
                    });
                }

                savedMillSold = savedMill != null ? savedMill.GetSoldToday("wheat") : 0f;
                savedStockCorn = context.Storage.GetLiters("corn");

                // Stage 8: v1 predates land ownership, v2 predates the silo
                // and the three sales points. Write raw legacy JSON so the
                // migration sees genuinely missing sections, not empty DTOs
                // produced by today's serializer.
                bool migrationV1Ok;
                bool migrationV2Ok;
                try
                {
                    string legacyV1 =
                        "{\"Version\":1,\"Money\":1500,"
                        + "\"Clock\":{\"Year\":1,\"Month\":3,\"Day\":1,\"Hour\":9.5,\"TimeScale\":1},"
                        + "\"Fields\":[{\"Id\":\"A\",\"Cells\":[]},{\"Id\":\"B\",\"Cells\":[]},"
                        + "{\"Id\":\"C\",\"Cells\":[]},{\"Id\":\"D\",\"Cells\":[]}]}";
                    File.WriteAllText(SaveSystem.SlotPath(1), legacyV1, new UTF8Encoding(false));

                    SaveSlotInfo legacyInfo = SaveSystem.GetInfo(1);
                    SaveData migratedV1 = SaveSystem.Read(1, out _);
                    migrationV1Ok = migratedV1 != null
                                    && migratedV1.Version == SaveSystem.CurrentVersion
                                    && migratedV1.SourceVersion == 1
                                    && migratedV1.OwnedFieldIds != null
                                    && migratedV1.OwnedFieldIds.Count == 4
                                    && migratedV1.Storage != null
                                    && migratedV1.Storage.Entries != null
                                    && migratedV1.Sales != null
                                    && migratedV1.Sales.Points != null
                                    && legacyInfo.Exists
                                    && legacyInfo.SourceVersion == 1
                                    && legacyInfo.IsLegacy;

                    string legacyV2 =
                        "{\"Version\":2,\"Money\":2500,"
                        + "\"OwnedFieldIds\":[\"A\",\"B\"],"
                        + "\"Fields\":[{\"Id\":\"A\",\"Cells\":[]},{\"Id\":\"B\",\"Cells\":[]}]}";
                    File.WriteAllText(SaveSystem.SlotPath(2), legacyV2, new UTF8Encoding(false));

                    SaveData migratedV2 = SaveSystem.Read(2, out _);
                    migrationV2Ok = migratedV2 != null
                                    && migratedV2.Version == SaveSystem.CurrentVersion
                                    && migratedV2.SourceVersion == 2
                                    && migratedV2.OwnedFieldIds != null
                                    && migratedV2.OwnedFieldIds.Count == 2
                                    && migratedV2.Storage != null
                                    && migratedV2.Sales != null;

                    SaveSystem.Delete(1);
                    SaveSystem.Delete(2);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("Farm3D smoke: legacy save migration failed: " + exception);
                    migrationV1Ok = false;
                    migrationV2Ok = false;
                }

                migrationOk = migrationV1Ok && migrationV2Ok;

                // The real-time autosave timer must write the autosave slot
                // without waiting three minutes in the smoke test.
                SaveSystem.Delete(SaveSystem.AutoSlot);
                context.SaveManager.AutoSaveEnabled = true;
                context.SaveManager.TickAutoSave(SaveManager.AutoSaveIntervalSeconds + 1f);
                timedAutosaveOk = SaveSystem.GetInfo(SaveSystem.AutoSlot).Exists
                                  && context.SaveManager.AutoSaveStatusText.Contains("через");
                autosaveOk = autosaveOk && timedAutosaveOk;

                saveScreenOk = context.UI.Panels.SaveScreenReady;

                SaveData snapshot = SaveSystem.Capture(context);
                savedVehicleCount = snapshot != null && snapshot.Vehicles != null
                    ? snapshot.Vehicles.Vehicles.Count
                    : 0;

                bool captureOk = snapshot != null
                                 && snapshot.Version == SaveSystem.CurrentVersion
                                 && snapshot.Fields != null
                                 && snapshot.Fields.Count == 4
                                 && snapshot.OwnedFieldIds != null
                                 && snapshot.OwnedFieldIds.Count >= 3
                                 && snapshot.Market != null
                                 && snapshot.Market.Crops.Count > 0
                                 && snapshot.Loan != null
                                 && snapshot.Loan.Debt == savedDebt
                                 && snapshot.Finance != null
                                 && snapshot.Finance.TotalIncome == savedFinanceIncome
                                 && snapshot.Storage != null
                                 && snapshot.Storage.Entries.Exists(
                                     entry => entry != null
                                              && entry.CropId == "corn"
                                              && Mathf.Abs(entry.Liters - savedStockCorn) < 0.5f)
                                 && snapshot.Sales != null
                                 && snapshot.Sales.Points.Count == 3
                                 && savedVehicleCount >= 3
                                 && snapshot.Vehicles.ImplementIds.Count == 3
                                 && snapshot.DrawCount == 1 && (snapshot.LastPrize > 0 || !string.IsNullOrEmpty(snapshot.LastVehicle));

                bool writeOk = SaveSystem.Write(1, snapshot, out string writeError)
                               && SaveSystem.Write(2, snapshot, out _)
                               && SaveSystem.Write(3, snapshot, out _);
                bool slotsOk = SaveSystem.GetInfo(1).Exists
                               && SaveSystem.GetInfo(2).Exists
                               && SaveSystem.GetInfo(3).Exists;

                SaveSlotInfo slotInfo = SaveSystem.GetInfo(1);
                saveInfoOk = slotInfo.Exists
                             && slotInfo.Version == SaveSystem.CurrentVersion
                             && slotInfo.SourceVersion == SaveSystem.CurrentVersion
                             && Mathf.Abs(slotInfo.StorageLiters - savedStockCorn) < 0.5f
                             && slotInfo.SalesLiters >= savedMillSold - 0.5f
                             && slotInfo.Debt == savedDebt
                             && slotInfo.OwnedFields >= 3
                             && !string.IsNullOrEmpty(slotInfo.SavedAt);
                int newestSlot = SaveSystem.FindNewestSlot();
                newestSaveOk = newestSlot >= 0 && SaveSystem.GetInfo(newestSlot).Exists;

                SaveData loadedData = SaveSystem.Read(1, out _);
                bool readOk = loadedData != null
                              && loadedData.Version == SaveSystem.CurrentVersion
                              && loadedData.Money == savedMoney
                              && loadedData.Fields != null
                              && loadedData.Fields.Count == 4
                              && loadedData.OwnedFieldIds != null
                              && loadedData.OwnedFieldIds.Count >= 3
                              && loadedData.Loan != null
                              && loadedData.Loan.Debt == savedDebt
                              && loadedData.Finance != null
                              && loadedData.Finance.TotalIncome == savedFinanceIncome
                              && loadedData.Storage != null
                              && loadedData.Storage.Entries.Exists(
                                  entry => entry != null
                                           && entry.CropId == "corn"
                                           && Mathf.Abs(entry.Liters - savedStockCorn) < 0.5f)
                              && loadedData.Sales != null
                              && loadedData.Sales.Points != null
                              && loadedData.Sales.Points.Exists(
                                  point => point != null && point.Id == "mill");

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
                context.Shop.RestoreDraws(0, 0);
                bool loaded = context.SaveManager.Load(1);
                bool loadOk = loaded && context.Shop.DrawCount == 1
                              && context.Shop.LastPrize == snapshot.LastPrize
                              && (context.Shop.LastVehicle ?? "") == (snapshot.LastVehicle ?? "")
                              && context.Wallet.Money == savedMoney
                              && Mathf.Abs(context.Clock.Hour - savedHour) < 0.01f
                              && context.Vehicles.Tractors.Count >= 1
                              && context.Vehicles.Combines.Count >= 1
                              && context.Vehicles.Trailers.Count >= 1
                              && context.Loan.Debt == savedDebt
                              && context.Finance.TotalIncome == savedFinanceIncome
                              && Mathf.Abs(context.Storage.GetLiters("corn") - savedStockCorn) < 0.5f
                              && context.GetSalesPoint("mill") != null
                              && Mathf.Abs(context.GetSalesPoint("mill").GetSoldToday("wheat") - savedMillSold) < 0.5f
                              && savedLandOwned
                              && context.Land.IsOwned("C")
                              && context.Land.IsOwned("D")
                              && (vehicleField == null
                                  || (fieldMutated
                                      && vehicleField.CountSoil(SoilState.Plowed) == savedPlowed));

                foreach (string model in new[] { "combine_blue", "combine_red", "combine_yellow" })
                {
                    MachineDefinition spec = context.Shop.Catalog.Get(model);
                    if (!context.Vehicles.Purchase(spec, out string reason))
                    {
                        tierDetail += " failed=" + model + " " + reason;
                        shopOk = false;
                        break;
                    }
                    var machine = context.Vehicles.Combines[context.Vehicles.Combines.Count - 1];
                    var cutter = machine.transform.Find("Combine Header").GetComponent<BoxCollider>();
                    bool noStaticAuger = false;
                    foreach (var filter in machine.GetComponentsInChildren<MeshFilter>())
                        if (filter.sharedMesh != null && filter.sharedMesh.name.EndsWith(" Without Auger"))
                            noStaticAuger = true;
                    shopOk &= noStaticAuger;
                    bool painted = false;
                    foreach (var renderer in cutter.GetComponentsInChildren<Renderer>())
                    foreach (var mat in renderer.sharedMaterials)
                        if (mat != null && mat.name.Contains(spec.PaintHex)) painted = true;
                    shopOk &= painted;
                    tierDetail += $" headerPaint={painted}";
                    float width = cutter.bounds.size.x;
                    var tank = machine.GetComponent<CombineHarvester>().Tank;
                    int alerts = context.Audio.OneShotCount;
                    tank.Add("wheat", tank.CapacityL * .89f);
                    bool threshold = context.Audio.OneShotCount == alerts;
                    tank.Add("wheat", tank.CapacityL * .02f);
                    tank.Add("wheat", tank.CapacityL * .04f);
                    threshold &= context.Audio.OneShotCount == alerts + 1 && context.Audio.LastOneShot == "TankWarning";
                    tank.Clear();
                    tank.Add("wheat", tank.CapacityL);
                    threshold &= context.Audio.OneShotCount == alerts + 2;
                    tank.Clear();
                    audioOk &= threshold;
                    tierDetail += $" tankAlert={threshold}";
                    context.Vehicles.Enter(machine);
                    context.Vehicles.ExitVehicle();
                    float exitHeight = context.Player.transform.position.y;
                    tierDetail += $" {model}={width:F2} exitY={exitHeight:F2}";
                    shopOk &= width > 0f && width <= spec.WorkingWidth + 0.01f
                              && exitHeight < 1f && !context.Vehicles.LastExitWasFallback;
                }

                VehiclesSaveData upgradedFleet = context.Vehicles.Capture();
                savesOk = context.Vehicles.Restore(snapshot.Vehicles)
                          && context.Vehicles.Combines[0].MachineId == "combine"
                          && context.Vehicles.Restore(upgradedFleet)
                          && context.Vehicles.Combines[0].MachineId == "combine_yellow";
                tierDetail += " restoredTier=" + savesOk;

                // Replay the same losing jackpot roll twice. The second must award the car.
                var previousRandom = UnityEngine.Random.state;
                UnityEngine.Random.InitState(2077);
                var jackpot = UnityEngine.Random.state;
                for (int attempt = 0; attempt < 10000; attempt++)
                {
                    jackpot = UnityEngine.Random.state;
                    if (UnityEngine.Random.Range(0,100) == 99 && UnityEngine.Random.Range(0,2) == 1) break;
                }
                context.Shop.RestoreDraws(0,0);
                context.Wallet.Add(5 * ShopSystem.DrawPrice);
                var carRoll = UnityEngine.Random.state;
                for (int attempt = 0; attempt < 10000; attempt++)
                {
                    carRoll = UnityEngine.Random.state;
                    if (UnityEngine.Random.Range(0,100) == 99 && UnityEngine.Random.Range(0,2) == 0) break;
                }
                UnityEngine.Random.state = carRoll;
                bool carFirst = context.Shop.Draw() && context.Shop.LastVehicle == MachineCatalog.Lamba
                                && context.Shop.Claim();
                UnityEngine.Random.state = carRoll;
                carFirst &= context.Shop.Draw() && context.Shop.LastVehicle == MachineCatalog.Rusty
                            && context.Shop.Claim() && context.Shop.HasCar && context.Shop.HasTractorPrize;
                UnityEngine.Random.state = carRoll;
                carFirst &= context.Shop.Draw() && !context.Shop.Pending && context.Shop.LastPrize == 15000;
                tierDetail += $" carFirst={carFirst}";
                shopOk &= carFirst;
                shopOk &= context.Vehicles.Restore(upgradedFleet);
                context.Shop.RestoreDraws(0,0);
                shopOk &= ShopSystem.VehiclePrize(true, false, true) == MachineCatalog.Rusty
                          && ShopSystem.VehiclePrize(true, false, false) == MachineCatalog.Rusty
                          && ShopSystem.VehiclePrize(true, true, true) == null;
                UnityEngine.Random.state = jackpot;
                context.Camera.Restore(0f, 17f);
                bool diagonal = context.Camera.Yaw == 45f && context.Camera.Zoom == 17f;
                context.Camera.Restore(315f, 14f);
                diagonal &= context.Camera.Yaw == 315f;
                tierDetail += $" diagonal={diagonal}";
                bool rusty = context.Shop.Draw() && context.Shop.LastVehicle == MachineCatalog.Rusty
                             && !context.Shop.Draw() && context.Shop.Claim() && context.Shop.Guaranteed;
                UnityEngine.Random.state = jackpot;
                bool carWon = context.Shop.Draw() && context.Shop.LastVehicle == MachineCatalog.Lamba
                              && context.Shop.Claim() && context.Shop.HasCar && !context.Shop.Claim();
                UnityEngine.Random.state = previousRandom;
                bool carSaved = false;
                if (carWon)
                {
                    var carWheels = context.Vehicles.Car.GetComponent<VehicleWheelVisual>();
                    bool carRigOk = carWheels != null && carWheels.WheelCount == 4
                        && carWheels.FrontWheelCount == 2 && carWheels.RearWheelCount == 2;
                    for (int w = 0; carRigOk && w < carWheels.WheelCount; w++)
                    {
                        var pivot = carWheels.GetWheelPivot(w);
                        carRigOk = pivot != null && carWheels.IsFrontWheel(w) == carWheels.IsSteerableWheel(w)
                            && pivot.GetComponent<MeshFilter>().sharedMesh.subMeshCount == 3;
                    }
                    shopOk &= carRigOk;
                    tierDetail += $" carRig={carRigOk}";
                    context.Vehicles.Enter(context.Vehicles.Car);
                    context.Audio.Tick(.2f);
                    audioOk &= context.Audio.UsingV12;
                    tierDetail += $" V12={context.Audio.UsingV12}";
                    var fleet = context.Vehicles.Capture();
                    context.Vehicles.Restore(snapshot.Vehicles);
                    carSaved = context.Vehicles.Car == null && context.Vehicles.Restore(fleet)
                               && context.Vehicles.Car != null
                               && context.Vehicles.ActiveVehicle == context.Vehicles.Car
                               && context.Vehicles.Car.MaxSpeedMps > 30f;
                    context.Vehicles.ExitVehicle();
                    carSaved &= context.Player.gameObject.activeSelf;
                }
                tierDetail += $" rusty={rusty} car={carWon} carSaved={carSaved}";
                shopOk &= rusty && carWon && carSaved && diagonal;

                bool deleteOk = SaveSystem.Delete(1)
                                && SaveSystem.Delete(2)
                                && SaveSystem.Delete(3)
                                && !SaveSystem.GetInfo(1).Exists;

                savesOk = savesOk && captureOk && writeOk && slotsOk && readOk && loadOk && deleteOk
                          && saveScreenOk && migrationOk && timedAutosaveOk && saveInfoOk && newestSaveOk;
                saveDetail = $"capture={captureOk} write={writeOk} slots={slotsOk} read={readOk} load={loadOk} delete={deleteOk}"
                             + $" ui={saveScreenOk} migrate={migrationOk} timedAuto={timedAutosaveOk}"
                             + $" info={saveInfoOk} newest={newestSaveOk}"
                             + $" stock={savedStockCorn:0} loadedStock={(context.Storage != null ? context.Storage.GetLiters("corn") : -1f):0}"
                             + $" mill={savedMillSold:0} loadedMill={(context.GetSalesPoint("mill") != null ? context.GetSalesPoint("mill").GetSoldToday("wheat") : -1f):0}";

                if (!writeOk)
                {
                    Debug.LogWarning("Farm3D smoke: save write failed: " + writeError);
                }
            }

            bool cropsOk = cropsReady && cropClumpsOk && cropVarietyOk;
            bool optimizationOk = cropOptimizationOk && natureBatchesOk && meshInstancingOk
                                  && natureCullOk;
            bool weatherScheduleOk = WeatherScheduleOk(environment, context != null ? context.Clock : null);
            bool seasonGroundOk = SeasonGroundOk(environment, context != null ? context.Clock : null);
            bool precipitationOk = PrecipitationFallsDown(environment, context != null ? context.Clock : null);
            bool ok = systemsOk && runtimeOk && audioOk && fieldsOk && cycleOk && hudOk && fontOk
                      && modelsOk && farmsteadOk && propModelsOk && propMeshOk && landSignModelOk && shopAreaOk && hangarRoofOk && buildingFadeOk && labelsOk && collisionOk && farmerOk
                      && cropsOk && natureOk && vehiclesOk && vehicleCycleOk
                      && optimizationOk
                      && seatedPoseOk && standPoseOk && combineSeatOk
                      && environmentOk && weatherScheduleOk && seasonGroundOk && precipitationOk
                      && boundaryOk && massOk && themeOk && iconsOk
                      && clockOk
                      && landOk && loanOk && financeOk
                      && shopOk && panelsOk && menuOk && calendarOk
                      && environmentPanelOk && moneyGrantOk
                      && savesOk && autosaveOk && marketOk && onlineOk
                      && siloOk
                      && implementCollisionOk
                      && chassisSweepOk && reverseClearanceOk
                      && impactWearOk
                      && headlightsOk && baleHullsOk && hudDiagOk
                      && uiF4Ok && uiF4PanelModalOk && uiF4MenuModalOk
                      && serviceStationOk
                      && tierOk
                      && ratingOk;

            string hint = context != null && context.UI != null && context.UI.Hud != null
                ? context.UI.Hud.HintText
                : "<no hud>";
            string details = context != null && context.Wallet != null
                ? $"money={context.Wallet.Money} earned={earned} liters={harvestedLiters:0}"
                  + $" target={Application.targetFrameRate} vSync={QualitySettings.vSyncCount}"
                  + $" plowed={plowed} sown={sown} fert={fertilized} harvested={harvestedCells}"
                  + $" models={modelsOk} farmstead={farmsteadOk} propModels={propModelsOk}[{propModelsDetail}] propMesh={propMeshOk}[{propMeshDetail}] landSignModel={landSignModelOk} shopArea={shopAreaOk} hangarRoof={hangarRoofOk} roofDetail=[{hangarRoofDetail}] buildingFade={buildingFadeOk}[{buildingFadeDetail}] labels={labelsOk} colliders={worldColliders}"
                  + $" farmer={farmerOk} avatar={(farmerAnimator != null && farmerAnimator.avatar != null && farmerAnimator.avatar.isValid)}"
                  + $" crops={(context.Fields != null ? context.Fields.Visualizers.Count : 0)} clumps={cropClumpsOk} types={cropVarietyOk}"
                  + $" optimization={optimizationOk}[natureBatches={natureBatchCount}/{natureRendererCount} instancing={meshInstancingOk} crop={cropOptimizationDetail} natureCull=[{natureCullDetail}]]"
                  + $" nature={natureOk} systems={systemsOk} runtime={runtimeOk} fields={fieldsOk}"
                  + $" env={environmentOk} startLight={startDaylightOk} weather={weatherScheduleOk} ground={seasonGroundOk} precip={precipitationOk} clock={clockOk} boundary={boundaryOk} mass={massOk} props={pushableProps} theme={themeOk} icons={iconsOk}"
                  + $" cycle={cycleOk} hud={hudOk} uiF4={uiF4Ok}[{uiF4Detail}] uiF4Panel={uiF4PanelModalOk} uiF4Menu={uiF4MenuModalOk} font={fontOk} collision={collisionOk}"
                  + $" vehicles={vehiclesOk} vehicleCycle={vehicleCycleOk} exit={exitOk}"
                  + $" seat={seatedPoseOk} stand={standPoseOk} combineSeat={combineSeatOk}"
                  + $" vPlowed={vehiclePlowed} vSown={vehicleSown} vHarvest={combineHarvested:0}"
                  + $" trailer={trailerLiters:0} vSale={vehicleSale} hitch={hitchOk} detach={detachSpeedOk}[{detachSpeedInfo}] detachRev={detachReverseOk}[{detachReverseInfo}] gHitch={gHitchOk} gHitchFar={hitchFarOk} gDock={hitchDockOk} wheels={wheelAnimOk} trailerWheels={trailerWheelOk} attachCollide={attachmentCollisionOk} implementCollide={implementCollisionOk} shove={machineShoveOk} push={pushOk}"
                  + $" sweep={chassisSweepOk} reverse={reverseClearanceOk} impact={impactWearOk} impactInfo=[{impactWearInfo}] lights={headlightsOk} bales={baleHullsOk} diag={hudDiagOk} revInfo={reverseInfo} trailerSwing={trailerSwingOk} trailerMesh={trailerMeshOk}"
                  + $" bodyBox={(context.Vehicles != null && context.Vehicles.Combine != null ? context.Vehicles.Combine.BodyHalfExtents.ToString() : "<none>")}"
                  + $" service={serviceOk} serviceStation={serviceStationOk} canopy=[{canopyDetail}] trailerSale={trailerSaleOk} grain={grainFilledOk}/{grainClearedOk} grainFloor={grainFloorOk}[y={grainFloorY:0.00}] auger={augerOk} gain={moneyGainOk} vFuel={combineFuelAfterWork:0.0}"
                  + $" audio={audioOk}[{audioDetail}]"
                  + $" shop={shopOk} owned={shopOwnedBefore}->{shopOwnedAfter} hangarBlock={hangarBlockOk} hangarSpawn={hangarSpawnOk} hangar=[{hangarDetail}]"
                    + $" tier=[{tierDetail}]"
                  + $" land={landOk} loan={loanOk} debt={savedDebt} finance={financeOk}"
                  + $" panels={panelsOk} cropScroll={cropScrollOk} menu={menuOk} calendar={calendarOk} envPanel={environmentPanelOk} grant={moneyGrantOk} saves={savesOk} autosave={autosaveOk} saveUi={saveScreenOk} migration={migrationOk} market={marketOk} online={onlineOk} silo={siloOk} stock={savedStockCorn:0} millSold={savedMillSold:0}"
                  + $" saveVehicles={savedVehicleCount} savedMoney={savedMoney} savedPlowed={savedPlowed} saveDetail=[{saveDetail}]"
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

        /// <summary>
        /// Stage 9 prop smoke helper: a converted prop has to be one cached
        /// mesh renderer with the requested shadow mode, the exact collider
        /// type/material (or no collider at all) and a collider matching the
        /// mesh bounds. Passing expectedMesh overrides the default check that
        /// the cached mesh carries the object name.
        /// </summary>
        private static bool IsLowPolyProp(
            Transform target,
            System.Type colliderType,
            bool castShadows,
            PhysicsMaterial colliderMaterial = null,
            string expectedMesh = null)
        {
            if (target == null)
            {
                return false;
            }

            MeshFilter filter = target.GetComponent<MeshFilter>();
            MeshRenderer renderer = target.GetComponent<MeshRenderer>();
            if (filter == null || filter.sharedMesh == null || renderer == null)
            {
                return false;
            }

            if (target.GetComponents<Renderer>().Length != 1
                || target.GetComponents<MeshRenderer>().Length != 1)
            {
                return false;
            }

            string meshName = expectedMesh ?? target.name;
            if (filter.sharedMesh.name != meshName)
            {
                return false;
            }

            ShadowCastingMode expectedShadows = castShadows
                ? ShadowCastingMode.On
                : ShadowCastingMode.Off;
            if (renderer.shadowCastingMode != expectedShadows
                || renderer.sharedMaterials.Length == 0
                || renderer.sharedMaterials[0] == null)
            {
                return false;
            }

            Collider[] colliders = target.GetComponents<Collider>();
            if (colliderType == null)
            {
                return colliders.Length == 0;
            }

            if (colliders.Length != 1)
            {
                return false;
            }

            Collider collider = colliders[0];
            if (collider == null
                || collider.GetType() != colliderType
                || !collider.enabled
                || collider.sharedMaterial != colliderMaterial)
            {
                return false;
            }

            Bounds bounds = filter.sharedMesh.bounds;
            if (collider is BoxCollider box)
            {
                return (box.center - bounds.center).sqrMagnitude <= 1e-6f
                       && (box.size - bounds.size).sqrMagnitude <= 1e-6f;
            }

            if (collider is CapsuleCollider capsule)
            {
                float radius = Mathf.Max(bounds.extents.x, bounds.extents.z);
                float height = Mathf.Max(bounds.size.y, radius * 2f);
                return capsule.direction == 1
                       && (capsule.center - bounds.center).sqrMagnitude <= 1e-6f
                       && Mathf.Abs(capsule.radius - radius) <= 0.001f
                       && Mathf.Abs(capsule.height - height) <= 0.001f;
            }

            return false;
        }

        private static Bounds CollectMachineBounds(GameObject root)
        {
            if (root == null)
            {
                return new Bounds(Vector3.zero, Vector3.zero);
            }

            bool hasBounds = false;
            Bounds bounds = default;
            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider collider = colliders[i];
                if (collider == null || collider.isTrigger || !collider.enabled)
                {
                    continue;
                }

                if (!hasBounds)
                {
                    bounds = collider.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(collider.bounds);
                }
            }

            return hasBounds
                ? bounds
                : new Bounds(root.transform.position, Vector3.one);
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

        /// <summary>
        /// Two crash probes: a low-speed bump must cost at most a couple of
        /// percent, while a full-speed head-on hit must land near the 15% cap.
        /// </summary>
        private static bool ImpactWearOk(
            VehicleManager vehicles,
            VehicleController machine,
            FieldGrid field,
            out string info)
        {
            info = "<no machine>";
            if (vehicles == null || machine == null || field == null)
            {
                return false;
            }

            Vector3 homePosition = machine.transform.position;
            float homeYaw = machine.transform.eulerAngles.y;
            float homeFuel = machine.FuelL;
            float homeWear = machine.WearPercent;
            // The field is kept free of trees and rocks, so it doubles as a
            // clean crash lane for the smoke probes.
            Vector3 runway = new Vector3(field.Center.x, 0f, field.Origin.z + 8f);
            bool ok = false;

            try
            {
                RunImpactProbe(vehicles, machine, runway, 1.1f, 40, out float lowWear, out float lowSpeed);
                RunImpactProbe(vehicles, machine, runway, 30f, 80, out float highWear, out float highSpeed);

                bool lowOk = lowWear > 0.05f && lowWear <= 2.5f && lowSpeed < 5f;
                bool highOk = highWear >= 10f
                              && highWear <= VehicleController.MaxImpactWearPercent + 0.01f
                              && highSpeed >= 9f;
                ok = lowOk && highOk;
                info = $"low={lowWear:0.0}@{lowSpeed:0.0}"
                       + $" high={highWear:0.0}@{highSpeed:0.0}";
            }
            finally
            {
                machine.SetDriverActive(false);
                vehicles.TeleportVehicle(
                    machine,
                    new Vector3(homePosition.x, 0f, homePosition.z),
                    homeYaw);
                machine.RestoreState(homeFuel, homeWear);
                Physics.SyncTransforms();
            }

            return ok;
        }

        private static void RunImpactProbe(
            VehicleManager vehicles,
            VehicleController machine,
            Vector3 start,
            float gap,
            int maxFrames,
            out float wear,
            out float speed)
        {
            wear = 0f;
            speed = 0f;
            machine.SetDriverActive(false);
            vehicles.TeleportVehicle(machine, start, 0f);
            machine.RestoreState(machine.FuelL, 0f);
            Physics.SyncTransforms();

            BoxCollider hull = machine.GetComponent<BoxCollider>();
            GameObject wall = null;
            try
            {
                Bounds bounds = hull.bounds;
                wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name = "Smoke Impact Wall";
                wall.layer = 0;
                wall.transform.position = new Vector3(
                    bounds.center.x,
                    1.2f,
                    bounds.max.z + gap + 0.3f);
                wall.transform.localScale = new Vector3(7f, 2.4f, 0.6f);
                Physics.SyncTransforms();

                for (int i = 0; i < maxFrames; i++)
                {
                    machine.Tick(0.1f, 1f, 0f);
                    Physics.SyncTransforms();
                    if (machine.LastImpactWear > 0f)
                    {
                        wear = machine.LastImpactWear;
                        speed = machine.LastImpactSpeedMps;
                        break;
                    }
                }
            }
            finally
            {
                if (wall != null)
                {
                    UnityEngine.Object.DestroyImmediate(wall);
                }
            }
        }

        /// <summary>
        /// Drives a machine backwards into a wall and requires the sweep to
        /// stop it before the chassis box reaches the obstacle. This is the
        /// exact bug players hit when the combine reversed into fences.
        /// </summary>
        private static bool ReversesIntoWallWithoutClipping(
            VehicleManager vehicles,
            VehicleController machine,
            out string info)
        {
            info = "<no machine>";
            if (vehicles == null || machine == null)
            {
                return false;
            }

            BoxCollider hull = machine.GetComponent<BoxCollider>();
            if (hull == null)
            {
                info = "<no hull>";
                return false;
            }

            SimulationMode previousMode = Physics.simulationMode;
            bool manualPhysics = !Application.isPlaying;
            if (manualPhysics)
            {
                Physics.simulationMode = SimulationMode.Script;
            }

            Vector3 homePosition = machine.transform.position;
            Quaternion homeRotation = machine.transform.rotation;
            GameObject wall = null;
            bool ok = false;

            try
            {
                // An empty patch of the map, well away from the farmstead and
                // the field blocks used by the other checks.
                // The previous seeder test leaves a tool on the x=120 lane.
                vehicles.TeleportVehicle(machine, new Vector3(134f, 0f, 112f), 0f);
                Physics.SyncTransforms();

                Bounds hullBounds = hull.bounds;
                wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name = "Smoke Reverse Wall";
                wall.layer = 0;
                wall.transform.position = new Vector3(
                    hullBounds.center.x,
                    1.2f,
                    hullBounds.min.z - 9f);
                wall.transform.localScale = new Vector3(7f, 2.4f, 0.6f);
                Physics.SyncTransforms();
                Collider wallCollider = wall.GetComponent<Collider>();

                // Full reverse until the machine stops: a combine only creeps
                // backwards at about 1.5 m/s, so the sweep needs a few hundred
                // steps to reach the wall and prove it does not clip through.
                int frames = 0;
                while (frames++ < 600)
                {
                    machine.Tick(0.1f, -1f, 0f);
                    Physics.SyncTransforms();
                    if (Mathf.Abs(machine.SpeedMps) < 0.2f
                        && Mathf.Abs(hull.bounds.min.z - wallCollider.bounds.max.z) < 0.3f)
                    {
                        break;
                    }
                }

                bool stopped = Mathf.Abs(machine.SpeedMps) < 0.2f;
                bool clear = wallCollider != null
                             && !hull.bounds.Intersects(wallCollider.bounds);
                // It has to actually travel towards the wall, otherwise a
                // machine that never moved would pass the test by standing still.
                bool moved = machine.transform.position.z < 112f - 4f;
                float wallGap = hull.bounds.min.z - wallCollider.bounds.max.z;
                float stopZ = machine.transform.position.z;
                float stopSpeed = machine.SpeedMps;
                // Start parallel to the wall with a shallow inward angle. Keep
                // the entire header beside the wall throughout the 60 Hz pass.
                wall.transform.localScale = new Vector3(40f, 2.4f, .6f);
                machine.Teleport(new Vector3(124f, 0f, 112f), 97f);
                Physics.SyncTransforms();
                var sideHeader = machine.transform.Find("Combine Header").GetComponent<BoxCollider>();
                float frontEdge = Mathf.Min(sideHeader.bounds.min.z, hull.bounds.min.z);
                Vector3 sideStart = machine.transform.position;
                sideStart.z += wallCollider.bounds.max.z - frontEdge + .022f;
                machine.Teleport(sideStart, 97f);
                Physics.SyncTransforms();
                int slides = 0;
                for (int i = 0; i < 105; i++)
                {
                    machine.Tick(1f / 60f, 1f, 0f);
                    if (machine.LastMoveSlid) slides++;
                    Physics.SyncTransforms();
                }
                bool freeSlide = slides > 20 && machine.SpeedMps > 3f
                                 && machine.transform.position.x - sideStart.x > 4f
                                 && sideHeader.bounds.min.z >= wallCollider.bounds.max.z - .001f;
                Debug.Log($"FARM3D_SLIDE frames={slides} speed={machine.SpeedMps} clear={freeSlide}");
                ok = stopped && clear && moved && freeSlide && wallGap < .3f;
                info = $"stop={stopped} clear={clear} moved={moved}"
                       + $" z={stopZ:0.0}"
                       + $" spd={stopSpeed:0.00}"
                       + $" gap={wallGap:0.00}"
                       + $" fuel={machine.FuelL:0}"
                       + $" near={DescribeHits(hull.bounds.center, 1.2f)}";
            }
            finally
            {
                if (wall != null)
                {
                    UnityEngine.Object.DestroyImmediate(wall);
                }

                machine.SetDriverActive(false);
                vehicles.TeleportVehicle(
                    machine,
                    new Vector3(homePosition.x, 0f, homePosition.z),
                    homeRotation.eulerAngles.y);
                Physics.SyncTransforms();

                if (manualPhysics)
                {
                    Physics.simulationMode = previousMode;
                }
            }

            return ok;
        }

        /// <summary>
        /// The forecast has to be a schedule and not a stuck switch: exactly
        /// one event per third day, it starts in daylight, lasts a bounded
        /// number of hours, then ends, and it fits the season (no rain in
        /// January, no snow in July).
        /// </summary>
        private static bool WeatherScheduleOk(EnvironmentSystem environment, GameClock clock)
        {
            if (environment == null || clock == null)
            {
                return false;
            }

            int daysPerMonth = clock.DaysPerMonth;
            int[] months = { 1, 3, 7, 10 };
            int events = 0;
            bool ok = true;

            foreach (int month in months)
            {
                for (int day = 1; day <= daysPerMonth; day++)
                {
                    int index = (month - 1) * daysPerMonth + (day - 1);
                    bool eventDay = index % EnvironmentSystem.EventPeriodDays == 0;
                    bool hasEvent = environment.TryGetScheduledEvent(
                        1,
                        month,
                        day,
                        out FarmWeather weather,
                        out float startHour,
                        out float durationHours);

                    if (hasEvent != eventDay)
                    {
                        Debug.LogWarning(
                            "Farm3D weather: day " + day + "." + month
                            + " event=" + hasEvent + " expected=" + eventDay);
                        ok = false;
                        continue;
                    }

                    if (!hasEvent)
                    {
                        continue;
                    }

                    events++;
                    ok &= startHour >= 5f && startHour <= 18.01f;
                    ok &= durationHours >= 3f && durationHours <= 48f;

                    if (month == 1 && weather == FarmWeather.Rain)
                    {
                        ok = false;
                    }

                    if (month == 7 && weather == FarmWeather.Snow)
                    {
                        ok = false;
                    }

                    // The event must really start and really end.
                    if (startHour + 0.25f < 23.9f)
                    {
                        FarmWeather atStart = environment.ForecastAt(1, month, day, startHour + 0.25f);
                        if (atStart != weather)
                        {
                            Debug.LogWarning(
                                "Farm3D weather: event on " + day + "." + month
                                + " (" + weather + ") is not active at its start.");
                            ok = false;
                        }
                    }

                    // A cloudy spell can blend into a cloudy background, so the
                    // "it ends" check only covers the three strong events.
                    if (weather != FarmWeather.Cloudy)
                    {
                        float after = startHour + durationHours + 0.5f;
                        int afterDay = day + Mathf.FloorToInt(after / 24f);
                        float afterHour = after % 24f;
                        if (afterDay <= daysPerMonth)
                        {
                            FarmWeather later = environment.ForecastAt(1, month, afterDay, afterHour);
                            if (later == weather)
                            {
                                Debug.LogWarning(
                                    "Farm3D weather: event on " + day + "." + month
                                    + " (" + weather + ", " + durationHours.ToString("0.0")
                                    + " h) did not end.");
                                ok = false;
                            }
                        }
                    }
                }
            }

            if (events < 8)
            {
                Debug.LogWarning("Farm3D weather: only " + events + " events in four months.");
                ok = false;
            }

            return ok;
        }

        /// <summary>
        /// The ground plane has to be a different colour in winter and summer.
        /// Before the repaint the tint differed by a few percent and the field
        /// looked the same all year round.
        /// </summary>
        private static bool SeasonGroundOk(EnvironmentSystem environment, GameClock clock)
        {
            if (environment == null || clock == null || !environment.GroundPaletteReady)
            {
                return false;
            }

            ClockSaveData snapshot = clock.Capture();

            clock.SetMonth(1);
            environment.RefreshNow();
            Color winter = environment.SeasonGroundLightColor;

            clock.SetMonth(7);
            environment.RefreshNow();
            Color summer = environment.SeasonGroundLightColor;

            clock.Restore(snapshot);
            environment.RefreshNow();

            float gap = Mathf.Abs(winter.r - summer.r)
                        + Mathf.Abs(winter.g - summer.g)
                        + Mathf.Abs(winter.b - summer.b);

            return gap > 0.3f && winter.b > winter.r && summer.g > summer.b;
        }

        /// <summary>
        /// Rain and snow must fall from the sky towards the ground. The old
        /// box emitter emitted along its local +Z, so the drops flew sideways
        /// and the rain looked like it was blown left to right.
        /// </summary>
        private static bool PrecipitationFallsDown(EnvironmentSystem environment, GameClock clock)
        {
            if (environment == null || clock == null)
            {
                return false;
            }

            ClockSaveData snapshot = clock.Capture();
            clock.SetHour(12f);

            bool rainOk = FallsDown(environment, FarmWeather.Rain);
            bool snowOk = FallsDown(environment, FarmWeather.Snow);

            environment.UseAutomaticWeather();
            clock.Restore(snapshot);
            environment.RefreshNow();

            if (!rainOk || !snowOk)
            {
                Debug.LogWarning("Farm3D precipitation: rain=" + rainOk + " snow=" + snowOk);
            }

            return rainOk && snowOk;
        }

        private static bool FallsDown(EnvironmentSystem environment, FarmWeather weather)
        {
            environment.SetWeather(weather);
            environment.SimulateWeather(1.2f);

            var buffer = new ParticleSystem.Particle[400];
            ParticleSystem system = FindSystem(environment, weather);
            if (system == null)
            {
                return false;
            }

            int count = system.GetParticles(buffer);
            if (count < 20)
            {
                return false;
            }

            int downward = 0;
            for (int i = 0; i < count; i++)
            {
                Vector3 velocity = buffer[i].totalVelocity + buffer[i].velocity;
                if (velocity.y < -0.05f && Mathf.Abs(velocity.y) > Mathf.Abs(velocity.x))
                {
                    downward++;
                }
            }

            return downward * 10 >= count * 9;
        }

        private static ParticleSystem FindSystem(EnvironmentSystem environment, FarmWeather weather)
        {
            string name = weather == FarmWeather.Rain ? "Rain" : "Snow";
            foreach (ParticleSystem system in environment.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (system != null && system.gameObject.name == name)
                {
                    return system;
                }
            }

            return null;
        }

        /// <summary>
        /// Walks the headlights through a full day and checks the night switch
        /// and its hysteresis. Machines must light up on their own at dusk.
        /// </summary>
        private static bool MachineLightsSwitchOk(VehicleController machine)
        {
            if (machine == null)
            {
                return false;
            }

            VehicleLights lights = machine.GetComponent<VehicleLights>();
            if (lights == null)
            {
                return false;
            }

            Light[] bulbs = machine.GetComponentsInChildren<Light>(true);
            if (bulbs.Length < 2)
            {
                return false;
            }

            bool ok = true;

            // Noon: dark.
            lights.EvaluateDaylight(1f);
            ok &= !lights.IsOn;
            for (int i = 0; i < bulbs.Length; i++)
            {
                ok &= !bulbs[i].enabled;
            }

            // Night (0.2 is below the 0.34 switch-on point): lit, and the
            // headlights must cast real shadows so bales and fences stop the
            // beam instead of letting the light pass through them.
            lights.EvaluateDaylight(0.2f);
            ok &= lights.IsOn;
            for (int i = 0; i < bulbs.Length; i++)
            {
                ok &= bulbs[i].enabled;
                ok &= bulbs[i].shadows != LightShadows.None;
                ok &= bulbs[i].shadowStrength > 0.1f;
            }

            // 0.38 sits between the two thresholds, so the lights stay on.
            lights.EvaluateDaylight(0.38f);
            ok &= lights.IsOn;

            // 0.45 is above the 0.42 switch-off point: they go out again.
            lights.EvaluateDaylight(0.45f);
            ok &= !lights.IsOn;

            // The lamps must sit inside the nose of the machine, not metres in
            // front of it: the cone has to start at the headlight, otherwise
            // the pool of light floats ahead of the tractor.
            Bounds hull = ModelLibrary.CalculateBounds(machine.gameObject);
            Vector3 hullCenter = machine.transform.InverseTransformPoint(hull.center);
            Vector3 hullExtents = hull.extents;
            for (int i = 0; i < 2; i++)
            {
                if (!lights.TryGetBeam(i, out Vector3 beam, out Vector3 aim))
                {
                    ok = false;
                    continue;
                }

                bool insideNose = beam.z <= hullCenter.z + hullExtents.z + 0.25f
                                  && beam.z >= hullCenter.z
                                  && Mathf.Abs(beam.x) <= hullExtents.x + 0.05f
                                  && beam.y >= 0.2f
                                  && beam.y <= hullCenter.y + hullExtents.y + 0.05f;
                bool aimsForward = aim.z > 0.8f && aim.y < 0f;
                ok &= insideNose && aimsForward;
            }

            lights.SetOn(false);
            if (!ok)
            {
                string detail = "Farm3D lights " + machine.name
                    + " bulbs=" + bulbs.Length
                    + " hullCenter=" + hullCenter.ToString("F2")
                    + " hullExtents=" + hullExtents.ToString("F2");
                for (int i = 0; i < bulbs.Length; i++)
                {
                    detail += " bulb" + i
                        + " shadows=" + bulbs[i].shadows
                        + " strength=" + bulbs[i].shadowStrength.ToString("F2");
                }

                for (int i = 0; i < 2; i++)
                {
                    if (lights.TryGetBeam(i, out Vector3 beam, out Vector3 aim))
                    {
                        detail += " beam" + i + "="
                            + beam.ToString("F2")
                            + " aim=" + aim.ToString("F2");
                    }
                }

                Debug.LogWarning(detail);
            }

            return ok;
        }

        /// <summary>
        /// Every scattered bale must expose a box that matches the visual
        /// cylinder (1.2 m across, 1.2 m long). The old (1, 1, 1) box was half
        /// the height, so machines and the player sank into the straw.
        /// </summary>
        private static bool BaleHullSizesOk(Transform bales)
        {
            if (bales == null || bales.childCount == 0)
            {
                return false;
            }

            for (int i = 0; i < bales.childCount; i++)
            {
                Transform bale = bales.GetChild(i);
                Collider hull = bale.GetComponent<Collider>();
                if (hull == null)
                {
                    return false;
                }

                // The bale is a barrel lying on its side, so its hull must be
                // the rounded convex shape, not a box with square corners.
                var mesh = hull as MeshCollider;
                if (mesh == null || !mesh.convex || mesh.sharedMesh == null)
                {
                    return false;
                }

                // Measured along the bale's own axes: hull.bounds is a world
                // AABB, so a bale rotated by its yaw would read up to 1/sqrt(2)
                // wider than the barrel really is. Diameter and length are both
                // 1.2 m, so every local axis must match.
                Vector3 localSize = Vector3.Scale(mesh.sharedMesh.bounds.size, bale.lossyScale);
                if (Mathf.Abs(localSize.x - 1.2f) > 0.05f
                    || Mathf.Abs(localSize.y - 1.2f) > 0.05f
                    || Mathf.Abs(localSize.z - 1.2f) > 0.05f)
                {
                    return false;
                }
            }

            return true;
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
