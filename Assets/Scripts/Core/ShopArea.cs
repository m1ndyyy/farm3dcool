using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Core
{
    /// <summary>
    /// Static description of one open hangar bay. Center is on the bay floor,
    /// ClearSize is the empty volume a delivered machine must fit inside.
    /// </summary>
    public sealed class HangarBay
    {
        /// <summary>Depth of the drive-out apron checked in front of the shed.</summary>
        public const float ExitDepth = 5f;

        public int Index { get; }
        public string DisplayName { get; }
        public Vector3 Center { get; }
        public float Yaw { get; }
        public Vector3 ClearSize { get; }

        public HangarBay(int index, string displayName, Vector3 center, float yaw, Vector3 clearSize)
        {
            Index = index;
            DisplayName = displayName;
            Center = center;
            Yaw = yaw;
            ClearSize = clearSize;
        }

        /// <summary>Spawn pose: bottom-center on the bay floor, facing the open side (+Z).</summary>
        public Vector3 SpawnPosition => new Vector3(Center.x, 0.05f, Center.z);

        public Quaternion Rotation => Quaternion.Euler(0f, Yaw, 0f);

        public Vector3 ClearCenter =>
            new Vector3(Center.x, 0.05f + ClearSize.y * 0.5f, Center.z);

        public Bounds ClearBounds => new Bounds(ClearCenter, ClearSize);

        /// <summary>
        /// Volume just outside the open front. It must be clear too, otherwise
        /// a freshly delivered machine could be boxed in on the apron.
        /// </summary>
        public Vector3 ExitSize => new Vector3(ClearSize.x, ClearSize.y, ExitDepth);

        public Vector3 ExitCenter => new Vector3(
            Center.x,
            ClearCenter.y,
            Center.z + ClearSize.z * 0.5f + ExitDepth * 0.5f);
    }

    /// <summary>
    /// Separate machinery dealership east of the farm: an office with the shop
    /// trigger, a wide delivery apron and four open hangar bays. Purchased
    /// machines are delivered into a bay only when its clear volume and the
    /// drive-out strip in front of it are empty, so they never spawn on top of
    /// another machine or prop and cannot be boxed in.
    /// </summary>
    public static class ShopArea
    {
        public const int BayCount = 4;
        public const float BayCenterZ = -108f;

        // Interior clear volume of one bay. The combine is 4.4 m wide and its
        // header 6.16 m, so 8.6 m of clear width leaves room to drive out.
        private const float ClearWidth = 8.6f;
        private const float ClearDepth = 13.4f;
        private const float ClearHeight = 4.4f;

        // 12 m spacing leaves a visible gap between the sheds while the
        // 8.6 m clear interior still fits a combine with its 6 m header.
        private static readonly float[] BayX = { 56f, 68f, 80f, 92f };

        public static readonly HangarBay[] Bays = CreateBays();

        /// <summary>Walk-up counter position in front of the dealership office.</summary>
        public static readonly Vector3 ShopPointPosition = new Vector3(46f, 0f, -75f);

        /// <summary>Opening in the farm's east fence and the road to the shop.</summary>
        public static readonly Vector3 GateCenter = new Vector3(32f, 0f, -84f);
        public const float GateHalfWidth = 6f;

        public static Transform Build(Transform world)
        {
            var root = new GameObject("Machinery Shop").transform;
            root.SetParent(world, false);

            BuildAccessRoad(root);
            BuildLot(root);
            BuildOffice(root);
            BuildEntrance(root);

            for (int i = 0; i < Bays.Length; i++)
            {
                BuildHangar(root, Bays[i]);
            }

            return root;
        }

        private static HangarBay[] CreateBays()
        {
            var bays = new HangarBay[BayCount];
            for (int i = 0; i < bays.Length; i++)
            {
                bays[i] = new HangarBay(
                    i,
                    "Ангар " + (i + 1),
                    new Vector3(BayX[i], 0f, BayCenterZ),
                    0f,
                    new Vector3(ClearWidth, ClearHeight, ClearDepth));
            }

            return bays;
        }

        private static void BuildAccessRoad(Transform root)
        {
            // The east farm gate opens straight onto this short road.
            CreatePad(
                root,
                "Shop Access Road",
                new Vector3(37f, 0.012f, GateCenter.z),
                new Vector3(16f, 0.02f, GateHalfWidth * 2f),
                Palette.Dirt);
        }

        private static void BuildLot(Transform root)
        {
            CreatePad(
                root,
                "Shop Apron",
                new Vector3(71f, 0.011f, -92f),
                new Vector3(66f, 0.02f, 62f),
                Palette.Dirt);

            // Concrete strip in front of the hangars.
            CreatePad(
                root,
                "Hangar Apron",
                new Vector3(74f, 0.016f, -96f),
                new Vector3(48f, 0.02f, 12f),
                Palette.Concrete);
        }

        private static void BuildOffice(Transform root)
        {
            var office = new GameObject("Shop Office").transform;
            office.SetParent(root, false);
            office.position = new Vector3(46f, 0f, -67.5f);

            CreatePad(
                office,
                "Office Floor",
                new Vector3(0f, 0.03f, 0f),
                new Vector3(11.4f, 0.06f, 9.6f),
                Palette.Concrete);

            // The office opens to the south, toward the delivery apron.
            CreateCube(
                office,
                "Office Back Wall",
                new Vector3(0f, 2.3f, 4.55f),
                new Vector3(11f, 4.6f, 0.3f),
                Palette.Concrete,
                true);
            CreateCube(
                office,
                "Office Wall L",
                new Vector3(-5.35f, 2.3f, 0f),
                new Vector3(0.3f, 4.6f, 9f),
                Palette.Concrete,
                true);
            CreateCube(
                office,
                "Office Wall R",
                new Vector3(5.35f, 2.3f, 0f),
                new Vector3(0.3f, 4.6f, 9f),
                Palette.Concrete,
                true);
            CreateCube(
                office,
                "Office Roof",
                new Vector3(0f, 4.8f, 0f),
                new Vector3(11.8f, 0.3f, 10f),
                Palette.SiloRoof,
                true);

            CreateCube(
                office,
                "Shop Counter",
                new Vector3(0f, 0.6f, -4.1f),
                new Vector3(6.5f, 1.2f, 0.9f),
                Palette.Wood,
                true);
            CreateCube(
                office,
                "Counter Top",
                new Vector3(0f, 1.26f, -4.1f),
                new Vector3(6.9f, 0.12f, 1.1f),
                Palette.Straw,
                false);

            // A couple of crates make the office read as a dealership.
            CreateCube(
                office,
                "Counter Crate",
                new Vector3(-4.2f, 0.4f, -3.9f),
                new Vector3(0.9f, 0.8f, 0.9f),
                Palette.Straw,
                false);
            CreateCube(
                office,
                "Counter Barrel",
                new Vector3(4.3f, 0.55f, -3.9f),
                new Vector3(0.8f, 1.1f, 0.8f),
                Palette.Silo,
                false);

            WorldLabel.Create(
                office,
                "МАГАЗИН ТЕХНИКИ",
                new Vector3(0f, 5.5f, -4.7f),
                new Color(0.95f, 0.78f, 0.24f),
                5.2f);

            // The office becomes see-through while it covers the camera focus.
            BuildingOcclusionFade.AttachTo(office.gameObject);
        }

        private static void BuildEntrance(Transform root)
        {
            var gate = new GameObject("Shop Entrance").transform;
            gate.SetParent(root, false);
            gate.position = new Vector3(35.5f, 0f, GateCenter.z);

            CreateCube(
                gate,
                "Entrance Post L",
                new Vector3(0f, 2.55f, -GateHalfWidth - 0.6f),
                new Vector3(0.35f, 5.1f, 0.35f),
                Palette.Wood,
                true);
            CreateCube(
                gate,
                "Entrance Post R",
                new Vector3(0f, 2.55f, GateHalfWidth + 0.6f),
                new Vector3(0.35f, 5.1f, 0.35f),
                Palette.Wood,
                true);
            CreateCube(
                gate,
                "Entrance Beam",
                new Vector3(0f, 5.28f, 0f),
                new Vector3(0.35f, 0.35f, GateHalfWidth * 2f + 1.55f),
                Palette.Wood,
                true);

            WorldLabel.Create(
                gate,
                "ТЕХНИКА · АНГАРЫ",
                new Vector3(0f, 6.1f, 0f),
                new Color(0.95f, 0.78f, 0.24f),
                5f);
        }

        private static void BuildHangar(Transform root, HangarBay bay)
        {
            var hangar = new GameObject("Hangar " + (bay.Index + 1)).transform;
            hangar.SetParent(root, false);
            hangar.position = new Vector3(bay.Center.x, 0f, bay.Center.z);
            hangar.rotation = bay.Rotation;

            CreatePad(
                hangar,
                "Hangar Pad",
                new Vector3(0f, 0.03f, 0f),
                new Vector3(9.8f, 0.06f, 15.2f),
                Palette.Concrete);

            // Open front (+Z): the machine drives straight out onto the apron.
            CreateCube(
                hangar,
                "Back Wall",
                new Vector3(0f, 2.3f, -6.95f),
                new Vector3(10f, 4.6f, 0.3f),
                Palette.Concrete,
                true);
            CreateCube(
                hangar,
                "Side Wall L",
                new Vector3(-4.75f, 2.3f, 0f),
                new Vector3(0.3f, 4.6f, 14.2f),
                Palette.Concrete,
                true);
            CreateCube(
                hangar,
                "Side Wall R",
                new Vector3(4.75f, 2.3f, 0f),
                new Vector3(0.3f, 4.6f, 14.2f),
                Palette.Concrete,
                true);
            CreateCube(
                hangar,
                "Roof",
                new Vector3(0f, 4.92f, 0f),
                new Vector3(10.4f, 0.3f, 15.4f),
                Palette.SiloRoof,
                true);

            // The roof turns see-through while the camera is inside the bay,
            // so a delivered machine stays visible from the top-down camera.
            var roofFade = hangar.gameObject.AddComponent<HangarRoofFade>();
            roofFade.Configure(
                hangar.Find("Roof").GetComponent<Renderer>(),
                new Vector3(0f, 2.5f, 0f),
                new Vector3(10.4f, 5f, 15.4f));
            CreateCube(
                hangar,
                "Front Beam",
                new Vector3(0f, 4.62f, 7.05f),
                new Vector3(9.7f, 0.24f, 0.3f),
                Palette.Wood,
                true);
            CreateCube(
                hangar,
                "Front Post L",
                new Vector3(-4.75f, 2.3f, 7.05f),
                new Vector3(0.3f, 4.6f, 0.3f),
                Palette.Wood,
                true);
            CreateCube(
                hangar,
                "Front Post R",
                new Vector3(4.75f, 2.3f, 7.05f),
                new Vector3(0.3f, 4.6f, 0.3f),
                Palette.Wood,
                true);
            CreateCube(
                hangar,
                "Bay Line",
                new Vector3(0f, 0.045f, 6.45f),
                new Vector3(8.2f, 0.02f, 0.28f),
                Palette.Straw,
                false);

            WorldLabel.Create(
                hangar,
                "АНГАР " + (bay.Index + 1),
                new Vector3(0f, 5.55f, 7.1f),
                new Color(0.95f, 0.78f, 0.24f),
                4.4f);
        }

        private static void CreatePad(
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 localScale,
            Material material)
        {
            var pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pad.name = name;
            pad.transform.SetParent(parent, false);
            pad.transform.localPosition = localPosition;
            pad.transform.localScale = localScale;
            Renderer renderer = pad.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            RuntimeUtility.Destroy(pad.GetComponent<Collider>());
        }

        private static void CreateCube(
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 localScale,
            Material material,
            bool collider)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = localPosition;
            cube.transform.localScale = localScale;
            cube.GetComponent<Renderer>().sharedMaterial = material;

            if (!collider)
            {
                RuntimeUtility.Destroy(cube.GetComponent<Collider>());
            }
        }

        /// <summary>
        /// True when no collider other than the ignored vehicle (and the flat
        /// ground itself) occupies both the bay's clear volume and the apron
        /// strip in front of it.
        /// </summary>
        public static bool IsBayClear(HangarBay bay, Transform ignoreRoot = null)
        {
            if (bay == null)
            {
                return false;
            }

            return IsVolumeClear(bay.ClearCenter, bay.ClearSize, bay.Rotation, ignoreRoot)
                   && IsVolumeClear(bay.ExitCenter, bay.ExitSize, bay.Rotation, ignoreRoot);
        }

        private static bool IsVolumeClear(
            Vector3 center,
            Vector3 size,
            Quaternion rotation,
            Transform ignoreRoot)
        {
            Collider[] hits = Physics.OverlapBox(
                center,
                size * 0.5f,
                rotation,
                ~0,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hits.Length; i++)
            {
                Collider hit = hits[i];
                if (hit == null || hit.transform == null)
                {
                    continue;
                }

                if (hit.gameObject.name == "Ground")
                {
                    continue;
                }

                if (ignoreRoot != null
                    && (hit.transform == ignoreRoot || hit.transform.IsChildOf(ignoreRoot)))
                {
                    continue;
                }

                return false;
            }

            return true;
        }

        public static int CountClearBays()
        {
            int count = 0;
            for (int i = 0; i < Bays.Length; i++)
            {
                if (IsBayClear(Bays[i]))
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Checks that a spawned machine's full collider bounds fit inside the
        /// bay without touching the walls, back or roof.
        /// </summary>
        public static bool FitsInsideBay(HangarBay bay, Bounds bounds)
        {
            if (bay == null)
            {
                return false;
            }

            Quaternion inverse = Quaternion.Inverse(bay.Rotation);
            Vector3 half = bay.ClearSize * 0.5f;
            float maxY = float.MinValue;

            for (int x = 0; x < 2; x++)
            {
                for (int y = 0; y < 2; y++)
                {
                    for (int z = 0; z < 2; z++)
                    {
                        Vector3 corner = new Vector3(
                            x == 0 ? bounds.min.x : bounds.max.x,
                            y == 0 ? bounds.min.y : bounds.max.y,
                            z == 0 ? bounds.min.z : bounds.max.z);
                        Vector3 local = inverse * (corner - bay.ClearCenter);

                        if (Mathf.Abs(local.x) > half.x - 0.05f
                            || Mathf.Abs(local.z) > half.z - 0.05f)
                        {
                            return false;
                        }

                        maxY = Mathf.Max(maxY, local.y);
                    }
                }
            }

            return maxY <= half.y - 0.05f;
        }
    }
}
