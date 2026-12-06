using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Stage 3 farmstead: low-poly house, open barn, silo, fence, gate sign
    /// and a few hay bales. Buildings use static mesh colliders.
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
            BuildLooseProps(root);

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
            const float gate = 4.5f;

            BuildFenceSegment(fence, new Vector3(left, 0f, north), new Vector3(-gate, 0f, north));
            BuildFenceSegment(fence, new Vector3(gate, 0f, north), new Vector3(right, 0f, north));
            BuildFenceSegment(fence, new Vector3(left, 0f, south), new Vector3(right, 0f, south));
            BuildFenceSegment(fence, new Vector3(left, 0f, south), new Vector3(left, 0f, north));
            BuildFenceSegment(fence, new Vector3(right, 0f, south), new Vector3(right, 0f, north));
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

            for (int i = 0; i <= posts; i++)
            {
                float t = i / (float)posts;
                Vector3 position = Vector3.Lerp(start, end, t);
                CreateCube(
                    parent,
                    "Fence Post",
                    position + Vector3.up * 0.65f,
                    new Vector3(0.18f, 1.3f, 0.18f),
                    Quaternion.identity,
                    Palette.Wood,
                    true);
            }

            Vector3 center = (start + end) * 0.5f;
            CreateCube(
                parent,
                "Fence Rail Low",
                center + Vector3.up * 0.45f,
                new Vector3(0.12f, 0.12f, length),
                rotation,
                Palette.Wood,
                true);

            CreateCube(
                parent,
                "Fence Rail High",
                center + Vector3.up * 0.95f,
                new Vector3(0.12f, 0.12f, length),
                rotation,
                Palette.Wood,
                true);
        }

        private static void BuildGateSign(Transform root)
        {
            var sign = new GameObject("Farm Sign").transform;
            sign.SetParent(root, false);
            sign.position = new Vector3(-7.5f, 0f, -55f);

            CreateCube(
                sign,
                "Sign Post L",
                new Vector3(-2.1f, 1.3f, 0f),
                new Vector3(0.2f, 2.6f, 0.2f),
                Quaternion.identity,
                Palette.Wood,
                true);

            CreateCube(
                sign,
                "Sign Post R",
                new Vector3(2.1f, 1.3f, 0f),
                new Vector3(0.2f, 2.6f, 0.2f),
                Quaternion.identity,
                Palette.Wood,
                true);

            CreateCube(
                sign,
                "Sign Board",
                new Vector3(0f, 2.9f, 0f),
                new Vector3(4.8f, 1.3f, 0.2f),
                Quaternion.identity,
                Palette.SellPad,
                true);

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

            CreateBale(hay, new Vector3(15f, 0f, -71f), 0f);
            CreateBale(hay, new Vector3(17.2f, 0f, -71.6f), 35f);
            CreateBale(hay, new Vector3(16.1f, 0f, -69.7f), -20f);
        }

        private static void CreateBale(Transform parent, Vector3 position, float yaw)
        {
            var bale = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bale.name = "Hay Bale";
            bale.transform.SetParent(parent, false);
            bale.transform.position = position + Vector3.up * 0.6f;
            bale.transform.rotation = Quaternion.Euler(0f, yaw, 90f);
            bale.transform.localScale = new Vector3(1.2f, 0.6f, 1.2f);
            bale.GetComponent<Renderer>().sharedMaterial = Palette.Straw;
            RuntimeUtility.Destroy(bale.GetComponent<Collider>());

            var box = bale.AddComponent<BoxCollider>();
            box.size = new Vector3(1f, 1f, 1f);
            box.sharedMaterial = PhysicsMaterials.Prop;

            MassBody.Attach(bale, 28f, true, true);
        }

        private static void BuildLooseProps(Transform root)
        {
            var props = new GameObject("Loose Props").transform;
            props.SetParent(root, false);

            CreateCrate(props, new Vector3(12.4f, 0.45f, -73.6f), 18f);
            CreateCrate(props, new Vector3(13.6f, 0.45f, -74.2f), -24f);
            CreateCrate(props, new Vector3(12.9f, 0.45f, -75.1f), 8f);
            CreateBarrel(props, new Vector3(10.4f, 0.55f, -75.4f));
            CreateBarrel(props, new Vector3(9.5f, 0.55f, -74.5f));
        }

        private static void CreateCrate(Transform parent, Vector3 position, float yaw)
        {
            var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = "Crate";
            crate.transform.SetParent(parent, false);
            crate.transform.position = position;
            crate.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            crate.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);
            crate.GetComponent<Renderer>().sharedMaterial = Palette.Wood;

            BoxCollider box = crate.GetComponent<BoxCollider>();
            box.sharedMaterial = PhysicsMaterials.Prop;
            MassBody.Attach(crate, 38f, true, true);
        }

        private static void CreateBarrel(Transform parent, Vector3 position)
        {
            var barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            barrel.name = "Barrel";
            barrel.transform.SetParent(parent, false);
            barrel.transform.position = position;
            barrel.transform.localScale = new Vector3(0.72f, 0.55f, 0.72f);
            barrel.GetComponent<Renderer>().sharedMaterial = Palette.SiloRoof;
            RuntimeUtility.Destroy(barrel.GetComponent<Collider>());

            CapsuleCollider capsule = barrel.AddComponent<CapsuleCollider>();
            capsule.radius = 0.36f;
            capsule.height = 1.1f;
            capsule.center = Vector3.zero;
            capsule.sharedMaterial = PhysicsMaterials.Prop;

            MassBody.Attach(barrel, 24f, true, true);
        }

        private static void CreateCube(
            Transform parent,
            string name,
            Vector3 position,
            Vector3 scale,
            Quaternion rotation,
            Material material,
            bool collider)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = position;
            cube.transform.localRotation = rotation;
            cube.transform.localScale = scale;
            cube.GetComponent<Renderer>().sharedMaterial = material;

            if (!collider)
            {
                RuntimeUtility.Destroy(cube.GetComponent<Collider>());
            }
        }
    }
}
