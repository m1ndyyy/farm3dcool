using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Stage 3 farmstead: low-poly house, open barn, silo, fence, gate sign
    /// and a few hay bales. Buildings and the fence use static colliders;
    /// the fence, sign and bales are custom low-poly prop meshes.
    /// </summary>
    public static class FarmsteadBuilder
    {
        public static Transform Build(Transform world)
        {
            var root = new GameObject("Farmstead").transform;
            root.SetParent(world, false);

            BuildBuildings(root);
            BuildFence(root);
            BuildGateSign(root);
            BuildHay(root);

            return root;
        }

        private static void BuildBuildings(Transform root)
        {
            GameObject house = ModelLibrary.Spawn(
                "Models/House",
                root,
                new Vector3(-24f, 0f, -78f),
                90f,
                5.2f,
                true);
            if (house != null)
            {
                house.name = "Farm House";
                MassBody.Attach(house, 48000f, false, false);
                BuildingOcclusionFade.AttachTo(house);
            }

            GameObject barn = ModelLibrary.Spawn(
                "Models/OpenBarn",
                root,
                new Vector3(24f, 0f, -80f),
                -90f,
                0f,
                true);
            if (barn != null)
            {
                barn.name = "Open Barn";
                MassBody.Attach(barn, 26000f, false, false);
                BuildingOcclusionFade.AttachTo(barn);
            }

            GameObject silo = ModelLibrary.Spawn(
                "Models/Silo",
                root,
                new Vector3(18f, 0f, -90f),
                0f,
                0f,
                true);
            if (silo != null)
            {
                silo.name = "Farm Silo";
                MassBody.Attach(silo, 32000f, false, false);
                BuildingOcclusionFade.AttachTo(silo);
            }
        }

        private static void BuildFence(Transform root)
        {
            var fence = new GameObject("Fence").transform;
            fence.SetParent(root, false);

            const float left = -32f;
            const float right = 32f;
            const float south = -108f;
            const float north = -58f;
            // 12 m opening: the combine is 4.4 m wide and its header is
            // 6.16 m, so the old 9 m gate left almost no room to steer.
            const float gate = 6f;

            BuildFenceSegment(fence, new Vector3(left, 0f, north), new Vector3(-gate, 0f, north));
            BuildFenceSegment(fence, new Vector3(gate, 0f, north), new Vector3(right, 0f, north));
            BuildFenceSegment(fence, new Vector3(left, 0f, south), new Vector3(right, 0f, south));
            BuildFenceSegment(fence, new Vector3(left, 0f, south), new Vector3(left, 0f, north));

            // East gate to the separate machinery dealership. Position and
            // width come from ShopArea so the fence opening, road and gate
            // posts always stay aligned.
            float shopGateZ = ShopArea.GateCenter.z;
            float shopGateHalfWidth = ShopArea.GateHalfWidth;
            BuildFenceSegment(
                fence,
                new Vector3(right, 0f, south),
                new Vector3(right, 0f, shopGateZ - shopGateHalfWidth));
            BuildFenceSegment(
                fence,
                new Vector3(right, 0f, shopGateZ + shopGateHalfWidth),
                new Vector3(right, 0f, north));
        }

        private static void BuildFenceSegment(Transform parent, Vector3 start, Vector3 end)
        {
            Vector3 delta = end - start;
            float length = delta.magnitude;
            if (length < 0.1f)
            {
                return;
            }

            Vector3 direction = delta / length;
            Quaternion rotation = Quaternion.LookRotation(direction, Vector3.up);
            int posts = Mathf.Max(1, Mathf.RoundToInt(length / 4f));
            Vector3 center = (start + end) * 0.5f;

            // One merged low-poly mesh per run replaces every post and rail
            // cube; a single box collider matches the solid fence line.
            GameObject segment = LowPolyProps.SpawnVisual(
                parent,
                "Fence Segment",
                LowPolyProps.GetFenceSegment(length, posts),
                Palette.Wood);
            segment.transform.localPosition = center;
            segment.transform.localRotation = rotation;

            var collider = segment.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.65f, 0f);
            collider.size = new Vector3(0.22f, 1.3f, length);
        }

        private static void BuildGateSign(Transform root)
        {
            var sign = new GameObject("Farm Sign").transform;
            sign.SetParent(root, false);
            sign.position = new Vector3(-7.5f, 0f, -55f);

            LowPolyProps.SpawnVisual(
                sign,
                "Sign Model",
                LowPolyProps.GetFarmSign(),
                Palette.Wood,
                Palette.SellPad);
            AddBoxCollider(sign, new Vector3(-2.05f, 1.775f, -0.05f), new Vector3(0.2f, 3.55f, 0.2f));
            AddBoxCollider(sign, new Vector3(2.05f, 1.775f, -0.05f), new Vector3(0.2f, 3.55f, 0.2f));
            AddBoxCollider(sign, new Vector3(0f, 2.9f, 0f), new Vector3(4.8f, 1.3f, 0.24f));

            WorldLabel.Create(
                sign,
                "ФЕРМА",
                new Vector3(0f, 4.4f, 0f),
                new Color(0.95f, 0.78f, 0.24f),
                5f);
        }

        private static void BuildHay(Transform root)
        {
            var hay = new GameObject("Hay Bales").transform;
            hay.SetParent(root, false);

            // The bales sit left of the gate, clear of the service station
            // driveway: the house ends at x = -20 and the parked combine
            // occupies x = -10.6 .. -6.2, so this strip stays free for both.
            CreateBale(hay, new Vector3(-17f, 0f, -70f), 0f);
            CreateBale(hay, new Vector3(-15f, 0f, -70.6f), 35f);
            CreateBale(hay, new Vector3(-16f, 0f, -68.7f), -20f);
        }

        private static Mesh _baleHull;

        private static void CreateBale(Transform parent, Vector3 position, float yaw)
        {
            var bale = new GameObject("Hay Bale");
            bale.transform.SetParent(parent, false);
            bale.transform.position = position + Vector3.up * 0.6f;
            bale.transform.rotation = Quaternion.Euler(0f, yaw, 90f);

            // Keep the root at a uniform scale: a convex MeshCollider baked
            // from a non-uniformly scaled primitive is unreliable in Unity 6.
            // The visible low-poly bale is a unit-scale child, while the
            // collider mesh below is generated at the real 1.2 m diameter and
            // 1.2 m length.
            GameObject straw = LowPolyProps.SpawnVisual(
                bale.transform,
                "Straw",
                LowPolyProps.GetHayBale(),
                Palette.Straw,
                Palette.Wood);
            straw.transform.localPosition = Vector3.zero;
            straw.transform.localRotation = Quaternion.identity;

            // The bale is a barrel lying on its side, so it gets the barrel's
            // shape: a convex collider built from a low-poly cylinder. A box
            // collider left square corners that snagged on the tractor and made
            // the bale sit on them instead of rolling; a capsule cannot work
            // here because the barrel's length equals its diameter. The convex
            // hull follows the visual, so machines and the player shove it
            // aside instead of hitting a small wall.
            if (_baleHull == null)
            {
                _baleHull = LowPolyMesh.CreateCylinder(0.6f, 1.2f, 16);
                _baleHull.name = "Hay Bale Hull";
            }

            var hull = bale.AddComponent<MeshCollider>();
            hull.sharedMesh = _baleHull;
            hull.convex = true;
            hull.sharedMaterial = PhysicsMaterials.Prop;

            MassBody.Attach(bale, 28f, true, true);
        }

        private static void AddBoxCollider(Transform parent, Vector3 center, Vector3 size)
        {
            var collider = parent.gameObject.AddComponent<BoxCollider>();
            collider.center = center;
            collider.size = size;
        }
    }
}
