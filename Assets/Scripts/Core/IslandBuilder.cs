using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Core
{
    /// <summary>
    /// Builds the island the farm stands on: a low-poly land mesh with a wavy
    /// coastline and a cliff skirt down into the water, the water plane around
    /// it and an invisible wall that follows the coast. Replaces the old square
    /// ground plane with four straight boundary walls.
    /// </summary>
    public static class IslandBuilder
    {
        /// <summary>Height of the land surface.</summary>
        public const float GroundY = 0f;

        /// <summary>How far the cliff drops below the surface.</summary>
        public const float SkirtDepth = 5f;

        /// <summary>Height of the invisible coast wall.</summary>
        public const float WallHeight = 8f;

        /// <summary>Thickness of the invisible coast wall.</summary>
        public const float WallThickness = 2f;

        /// <summary>Water level relative to the ground surface.</summary>
        public const float WaterY = -0.9f;

        /// <summary>Size of the water plane, well past the farthest headland.</summary>
        public const float WaterSize = 900f;

        // Same checker parameters as the old square ground, so the seasonal
        // repaint in EnvironmentSystem and the texture scale stay identical.
        private const int GroundTextureSize = 64;
        private const int GroundTextureCell = 8;
        private const float OldPlaneSize = 300f;
        private const float OldTextureTiling = 38f;

        public static void Build(Transform world)
        {
            BuildGround(world);
            BuildWater(world);
            BuildCoastWalls(world);
        }

        /// <summary>
        /// Land mesh: a fan from the center to the coastline. The cliff skirt
        /// is a separate object with the shared dirt palette, so the checker
        /// texture only ever shows on the top surface.
        /// </summary>
        private static void BuildGround(Transform world)
        {
            int segments = IslandShape.Segments;

            var vertices = new List<Vector3>(segments + 1);
            var uvs = new List<Vector2>(segments + 1);
            var triangles = new List<int>(segments * 3);

            // 0: center.
            vertices.Add(new Vector3(0f, GroundY, 0f));
            uvs.Add(GroundUv(0f, 0f));

            // 1..segments: coast points on the surface.
            var coast = new Vector3[segments];
            for (int i = 0; i < segments; i++)
            {
                float angle = (Mathf.PI * 2f * i) / segments;
                coast[i] = IslandShape.CoastPoint(angle);
                vertices.Add(new Vector3(coast[i].x, GroundY, coast[i].z));
                uvs.Add(GroundUv(coast[i].x, coast[i].z));
            }

            // Top fan. Order (center, next, current) keeps the normal up.
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                triangles.Add(0);
                triangles.Add(1 + next);
                triangles.Add(1 + i);
            }

            var mesh = new Mesh
            {
                name = "Island"
            };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var ground = new GameObject("Ground");
            ground.transform.SetParent(world, false);
            ground.transform.localPosition = Vector3.zero;

            var filter = ground.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            var renderer = ground.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CreateGroundMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            var collider = ground.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            collider.sharedMaterial = PhysicsMaterials.Ground;

            // The skirt is a separate object so it can use the shared dirt
            // palette (which follows the seasons) instead of the checker
            // texture the top uses.
            BuildSkirtVisual(world, coast);
        }

        /// <summary>
        /// The cliff face uses the shared dirt material so it picks up the
        /// winter snow cap and the autumn tint from EnvironmentSystem.
        /// </summary>
        private static void BuildSkirtVisual(
            Transform world,
            Vector3[] coast)
        {
            int segments = coast.Length;
            var vertices = new List<Vector3>(segments * 2);
            var triangles = new List<int>(segments * 6);

            for (int i = 0; i < segments; i++)
            {
                vertices.Add(new Vector3(coast[i].x, GroundY, coast[i].z));
                vertices.Add(new Vector3(coast[i].x, GroundY - SkirtDepth, coast[i].z));
            }

            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                int top = i * 2;
                int bottom = i * 2 + 1;
                int topNext = next * 2;
                int bottomNext = next * 2 + 1;

                triangles.Add(top);
                triangles.Add(topNext);
                triangles.Add(bottom);

                triangles.Add(topNext);
                triangles.Add(bottomNext);
                triangles.Add(bottom);
            }

            var mesh = new Mesh
            {
                name = "Island Cliff"
            };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var cliff = new GameObject("Island Cliff");
            cliff.transform.SetParent(world, false);
            var filter = cliff.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = cliff.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Palette.Dirt;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static Vector2 GroundUv(float x, float z)
        {
            // Matches the old 300 m plane with tiling 38: one checker tile
            // stays about 7.9 m, so the fields keep their familiar scale.
            return new Vector2(
                (x + OldPlaneSize * 0.5f) / OldPlaneSize * OldTextureTiling,
                (z + OldPlaneSize * 0.5f) / OldPlaneSize * OldTextureTiling);
        }

        private static void BuildWater(Transform world)
        {
            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "Water";
            water.transform.SetParent(world, false);
            water.transform.localPosition = new Vector3(0f, WaterY, 0f);
            water.transform.localScale = new Vector3(WaterSize / 10f, 1f, WaterSize / 10f);

            RuntimeUtility.Destroy(water.GetComponent<Collider>());

            var renderer = water.GetComponent<Renderer>();
            renderer.sharedMaterial = CreateWaterMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            water.AddComponent<WaterSurface>();
        }

        private static void BuildCoastWalls(Transform world)
        {
            var root = new GameObject("Boundary Walls").transform;
            root.SetParent(world, false);

            int segments = IslandShape.Segments;
            var coast = new Vector3[segments];
            for (int i = 0; i < segments; i++)
            {
                float angle = (Mathf.PI * 2f * i) / segments;
                coast[i] = IslandShape.CoastPoint(angle, 0.6f);
            }

            for (int i = 0; i < segments; i++)
            {
                Vector3 a = coast[i];
                Vector3 b = coast[(i + 1) % segments];
                Vector3 delta = b - a;
                float length = delta.magnitude;
                if (length < 0.05f)
                {
                    continue;
                }

                Vector3 direction = delta / length;
                Vector3 midpoint = (a + b) * 0.5f;

                var wall = new GameObject("Island Wall " + i);
                wall.transform.SetParent(root, false);
                wall.transform.localPosition = midpoint + Vector3.up * (WallHeight * 0.5f);
                wall.transform.localRotation = Quaternion.LookRotation(direction, Vector3.up);

                var box = wall.AddComponent<BoxCollider>();
                // A small overlap hides the gap at the joints between segments.
                box.size = new Vector3(WallThickness, WallHeight, length + 1.2f);
                box.sharedMaterial = PhysicsMaterials.Ground;
            }
        }

        private static Material CreateGroundMaterial()
        {
            var texture = new Texture2D(
                GroundTextureSize,
                GroundTextureSize,
                TextureFormat.RGBA32,
                false)
            {
                name = "GroundChecker",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };

            Color32 light = new Color32(96, 148, 72, 255);
            Color32 dark = new Color32(84, 132, 64, 255);
            var pixels = new Color32[GroundTextureSize * GroundTextureSize];

            for (int y = 0; y < GroundTextureSize; y++)
            {
                for (int x = 0; x < GroundTextureSize; x++)
                {
                    bool even = ((x / GroundTextureCell) + (y / GroundTextureCell)) % 2 == 0;
                    pixels[y * GroundTextureSize + x] = even ? light : dark;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            var material = new Material(Shader.Find("Standard"))
            {
                name = "Ground Checker",
                mainTexture = texture
            };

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

        private static Material CreateWaterMaterial()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Water Ripples",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Repeat
            };

            // Soft two-tone ripples: dark teal base with lighter bands. Cheap
            // to generate and it tiles cleanly, so the huge plane has no seams.
            Color deep = new Color(0.13f, 0.32f, 0.45f);
            Color shallow = new Color(0.20f, 0.44f, 0.56f);
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size * Mathf.PI * 2f;
                    float v = (float)y / size * Mathf.PI * 2f;
                    float wave =
                        Mathf.Sin(u * 2f + v) * 0.5f
                        + Mathf.Sin(v * 3f - u * 2f) * 0.3f
                        + Mathf.Sin((u + v) * 5f) * 0.2f;
                    float t = Mathf.InverseLerp(-1f, 1f, wave);
                    pixels[y * size + x] = Color.Lerp(deep, shallow, t * 0.75f);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            var material = new Material(Shader.Find("Standard"))
            {
                name = "Water",
                mainTexture = texture
            };
            material.mainTextureScale = new Vector2(WaterSize / 24f, WaterSize / 24f);

            if (material.HasProperty("_Glossiness"))
            {
                material.SetFloat("_Glossiness", 0.55f);
            }

            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", 0.1f);
            }

            return material;
        }
    }
}
