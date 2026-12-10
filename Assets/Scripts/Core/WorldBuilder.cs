using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Core
{
    /// <summary>
    /// Builds the Stage 2 world: a large stylized ground plane, a road,
    /// a farmyard and a directional sun. Field meshes are created by FieldManager.
    /// </summary>
    public static class WorldBuilder
    {
        public static Transform Build(Transform parent)
        {
            var world = new GameObject("World").transform;
            world.SetParent(parent, false);

            BuildGround(world);
            BuildRoads(world);
            BuildYard(world);
            BuildBoundary(world);
            FarmsteadBuilder.Build(world);
            ShopArea.Build(world);
            NatureBuilder.Build(world);
            BuildSun(world);
            ConfigureEnvironment();

            return world;
        }

        private static void BuildGround(Transform world)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(world, false);
            ground.transform.localPosition = Vector3.zero;
            ground.transform.localScale = new Vector3(30f, 1f, 30f);

            var renderer = ground.GetComponent<Renderer>();
            renderer.sharedMaterial = CreateGroundMaterial();
            // A flat ground never needs to cast shadows onto itself, and the
            // huge plane would otherwise stripe under the headlight shadow map.
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            var collider = ground.GetComponent<Collider>();
            if (collider != null)
            {
                collider.sharedMaterial = PhysicsMaterials.Ground;
            }
        }

        private static void BuildBoundary(Transform world)
        {
            var root = new GameObject("Boundary Walls").transform;
            root.SetParent(world, false);

            const float height = 10f;
            const float thickness = 2f;
            float half = WorldBounds.WallHalfExtent;
            float span = half * 2f + thickness;

            CreateWall(root, "North Wall", new Vector3(0f, height * 0.5f, half), new Vector3(span, height, thickness));
            CreateWall(root, "South Wall", new Vector3(0f, height * 0.5f, -half), new Vector3(span, height, thickness));
            CreateWall(root, "East Wall", new Vector3(half, height * 0.5f, 0f), new Vector3(thickness, height, span));
            CreateWall(root, "West Wall", new Vector3(-half, height * 0.5f, 0f), new Vector3(thickness, height, span));
        }

        private static void CreateWall(Transform parent, string name, Vector3 position, Vector3 size)
        {
            var wall = new GameObject(name);
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = position;

            var box = wall.AddComponent<BoxCollider>();
            box.size = size;
            box.sharedMaterial = PhysicsMaterials.Ground;
        }

        private static void BuildRoads(Transform world)
        {
            var road = GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.name = "Road";
            road.transform.SetParent(world, false);
            road.transform.localPosition = new Vector3(0f, 0.01f, 25f);
            road.transform.localScale = new Vector3(300f, 0.02f, 6f);
            Renderer roadRenderer = road.GetComponent<Renderer>();
            roadRenderer.sharedMaterial = Palette.Dirt;
            // The road is one huge flat cube; letting it cast shadows creates
            // long acne stripes in the spot-light shadow map at night.
            roadRenderer.shadowCastingMode = ShadowCastingMode.Off;
            RuntimeUtility.Destroy(road.GetComponent<Collider>());

            var driveway = GameObject.CreatePrimitive(PrimitiveType.Cube);
            driveway.name = "Driveway";
            driveway.transform.SetParent(world, false);
            driveway.transform.localPosition = new Vector3(0f, 0.01f, -30f);
            driveway.transform.localScale = new Vector3(6f, 0.02f, 110f);
            Renderer drivewayRenderer = driveway.GetComponent<Renderer>();
            drivewayRenderer.sharedMaterial = Palette.Dirt;
            drivewayRenderer.shadowCastingMode = ShadowCastingMode.Off;
            RuntimeUtility.Destroy(driveway.GetComponent<Collider>());
        }

        private static void BuildYard(Transform world)
        {
            var yard = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            yard.name = "Yard";
            yard.transform.SetParent(world, false);
            yard.transform.localPosition = new Vector3(0f, 0.02f, -85f);
            yard.transform.localScale = new Vector3(16f, 0.01f, 16f);
            Renderer yardRenderer = yard.GetComponent<Renderer>();
            yardRenderer.sharedMaterial = Palette.Dirt;
            yardRenderer.shadowCastingMode = ShadowCastingMode.Off;
            RuntimeUtility.Destroy(yard.GetComponent<Collider>());
        }

        private static void BuildSun(Transform world)
        {
            var sun = new GameObject("Sun");
            sun.transform.SetParent(world, false);
            sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.95f, 0.84f);
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.72f;

            RenderSettings.sun = light;
        }

        private static void ConfigureEnvironment()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.68f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.48f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.20f, 0.22f, 0.18f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.62f, 0.76f, 0.88f);
            RenderSettings.fogStartDistance = 120f;
            RenderSettings.fogEndDistance = 320f;
        }

        private static Material CreateGroundMaterial()
        {
            const int size = 64;
            const int cell = 8;

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "GroundChecker",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };

            Color32 light = new Color32(96, 148, 72, 255);
            Color32 dark = new Color32(84, 132, 64, 255);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool even = ((x / cell) + (y / cell)) % 2 == 0;
                    pixels[y * size + x] = even ? light : dark;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            var material = new Material(Shader.Find("Standard"))
            {
                name = "Ground Checker",
                mainTexture = texture
            };
            material.mainTextureScale = new Vector2(38f, 38f);

            if (material.HasProperty("_Glossiness"))
            {
                material.SetFloat("_Glossiness", 0f);
            }

            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", 0f);
            }

            return material;
        }
    }
}
