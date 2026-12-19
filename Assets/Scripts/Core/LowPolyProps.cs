using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Core
{
    /// <summary>
    /// Procedural low-poly prop models that replace stacks of Unity
    /// primitives. Each model is one flat-shaded mesh (optionally with a few
    /// submeshes) so a sign or a fence run costs one renderer instead of
    /// dozens of cubes; meshes are cached between scene rebuilds.
    /// </summary>
    public static class LowPolyProps
    {
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        public static Mesh GetFenceSegment(float length, int intervals)
        {
            int lengthKey = Mathf.RoundToInt(length * 100f);
            string key = "fence_" + lengthKey + "_" + intervals;
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            var builder = new LowPolyMeshBuilder(1);
            float half = length * 0.5f;
            for (int i = 0; i <= intervals; i++)
            {
                float z = Mathf.Lerp(-half, half, i / (float)intervals);
                builder.AddTaperedBlock(
                    0,
                    new Vector3(0f, 0f, z),
                    1.12f,
                    new Vector2(0.18f, 0.18f),
                    new Vector2(0.145f, 0.145f),
                    Quaternion.identity);
                builder.AddTaperedBlock(
                    0,
                    new Vector3(0f, 1.12f, z),
                    0.18f,
                    new Vector2(0.145f, 0.145f),
                    new Vector2(0.025f, 0.025f),
                    Quaternion.identity);
            }

            builder.AddChamferedBox(
                0,
                new Vector3(0f, 0.45f, 0f),
                new Vector3(0.11f, 0.12f, length - 0.02f),
                Quaternion.identity,
                0.025f);
            builder.AddChamferedBox(
                0,
                new Vector3(0f, 0.95f, 0f),
                new Vector3(0.11f, 0.12f, length - 0.02f),
                Quaternion.identity,
                0.025f);

            Mesh mesh = builder.Build("Fence Segment");
            Cache[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// Cached box mesh built at the requested size. Flat pads use a plain
        /// box; props pass a small bevel so their edges catch the light.
        /// </summary>
        public static Mesh GetBox(string name, Vector3 size, float bevel = 0f)
        {
            string key = "box|" + name + "|" + Key(size) + "|" + Key(bevel);
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            var builder = new LowPolyMeshBuilder(1);
            if (bevel > 0f)
            {
                builder.AddChamferedBox(0, Vector3.zero, size, Quaternion.identity, bevel);
            }
            else
            {
                builder.AddBox(0, Vector3.zero, size, Quaternion.identity);
            }

            Mesh mesh = builder.Build(name);
            Cache[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// Cached faceted cylinder centered on the origin, measured in meters.
        /// </summary>
        public static Mesh GetCylinder(string name, float diameter, float height, int segments = 12)
        {
            string key = "cylinder|" + name + "|" + Key(diameter) + "|" + Key(height) + "|" + segments;
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            float radius = diameter * 0.5f;
            float half = height * 0.5f;
            var builder = new LowPolyMeshBuilder(1);
            builder.AddLathe(
                0,
                Vector3.zero,
                Quaternion.identity,
                new[] { -half, half },
                new[] { radius, radius },
                segments,
                true);

            Mesh mesh = builder.Build(name);
            Cache[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// Barrel with a slight belly, still exactly the requested diameter and
        /// height. Used for the oil drums at the service station.
        /// </summary>
        public static Mesh GetBarrel(string name, float diameter, float height, int segments = 12)
        {
            string key = "barrel|" + name + "|" + Key(diameter) + "|" + Key(height) + "|" + segments;
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            float radius = diameter * 0.5f;
            float half = height * 0.5f;
            var builder = new LowPolyMeshBuilder(1);
            builder.AddLathe(
                0,
                Vector3.zero,
                Quaternion.identity,
                new[] { -half, -half * 0.72f, 0f, half * 0.72f, half },
                new[] { radius * 0.88f, radius, radius, radius, radius * 0.88f },
                segments,
                true);

            Mesh mesh = builder.Build(name);
            Cache[key] = mesh;
            return mesh;
        }

        public static Mesh GetSphere(string name, float diameter)
        {
            string key = "sphere|" + name + "|" + Key(diameter);
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            Mesh mesh = LowPolyMesh.CreateIcosahedron(diameter * 0.5f);
            mesh.name = name;
            Cache[key] = mesh;
            return mesh;
        }

        public static Mesh GetFarmSign()
        {
            const string key = "farm_sign";
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            // Submesh 0 is the wooden posts/frame, submesh 1 the green board.
            var builder = new LowPolyMeshBuilder(2);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 2.05f;
                builder.AddTaperedBlock(
                    0,
                    new Vector3(x, 0f, -0.08f),
                    3.48f,
                    new Vector2(0.20f, 0.20f),
                    new Vector2(0.165f, 0.165f),
                    Quaternion.identity);
                builder.AddTaperedBlock(
                    0,
                    new Vector3(x, 3.48f, -0.08f),
                    0.22f,
                    new Vector2(0.165f, 0.165f),
                    new Vector2(0.025f, 0.025f),
                    Quaternion.identity);
            }

            builder.AddChamferedBox(
                1,
                new Vector3(0f, 2.9f, -0.03f),
                new Vector3(4.56f, 1.06f, 0.10f),
                Quaternion.identity,
                0.05f);
            builder.AddChamferedBox(0, new Vector3(0f, 3.49f, 0f), new Vector3(4.8f, 0.12f, 0.22f), Quaternion.identity, 0.025f);
            builder.AddChamferedBox(0, new Vector3(0f, 2.31f, 0f), new Vector3(4.8f, 0.12f, 0.22f), Quaternion.identity, 0.025f);
            builder.AddChamferedBox(0, new Vector3(-2.34f, 2.9f, 0f), new Vector3(0.12f, 1.06f, 0.22f), Quaternion.identity, 0.025f);
            builder.AddChamferedBox(0, new Vector3(2.34f, 2.9f, 0f), new Vector3(0.12f, 1.06f, 0.22f), Quaternion.identity, 0.025f);

            Mesh mesh = builder.Build("Farm Sign");
            Cache[key] = mesh;
            return mesh;
        }

        public static Mesh GetHayBale()
        {
            const string key = "hay_bale";
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            // Submesh 0 is straw, submesh 1 the two darker twine bands.
            var builder = new LowPolyMeshBuilder(2);
            float[] heights = { -0.60f, -0.48f, -0.25f, -0.08f, 0.08f, 0.25f, 0.48f, 0.60f };
            float[] radii = { 0.48f, 0.57f, 0.59f, 0.58f, 0.58f, 0.59f, 0.57f, 0.48f };
            builder.AddLathe(0, Vector3.zero, Quaternion.identity, heights, radii, 12, true);
            builder.AddLathe(
                1,
                Vector3.zero,
                Quaternion.identity,
                new[] { -0.30f, -0.20f },
                new[] { 0.60f, 0.60f },
                12,
                false);
            builder.AddLathe(
                1,
                Vector3.zero,
                Quaternion.identity,
                new[] { 0.20f, 0.30f },
                new[] { 0.60f, 0.60f },
                12,
                false);

            Mesh mesh = builder.Build("Hay Bale");
            Cache[key] = mesh;
            return mesh;
        }

        public static GameObject SpawnVisual(
            Transform parent,
            string name,
            Mesh mesh,
            params Material[] materials)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return go;
        }

        /// <summary>
        /// Spawns one mesh renderer and, when requested, a collider matching
        /// the mesh bounds. Box props keep a BoxCollider; rounded props that
        /// replaced primitive cylinders ask for a CapsuleCollider so their
        /// shape matches the old primitive. The collider keeps the caller's
        /// physics material.
        /// </summary>
        public static GameObject SpawnModel(
            Transform parent,
            string name,
            Mesh mesh,
            Material material,
            bool collider,
            bool castShadows = true,
            PhysicsMaterial colliderMaterial = null,
            bool capsuleCollider = false)
        {
            GameObject go = SpawnVisual(parent, name, mesh, material);
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.shadowCastingMode = castShadows
                    ? ShadowCastingMode.On
                    : ShadowCastingMode.Off;
                renderer.receiveShadows = true;
            }

            if (collider)
            {
                Vector3 center = mesh != null ? mesh.bounds.center : Vector3.zero;
                Vector3 size = mesh != null ? mesh.bounds.size : Vector3.one;
                if (capsuleCollider)
                {
                    Vector3 extents = size * 0.5f;
                    float radius = Mathf.Max(extents.x, extents.z);
                    var capsule = go.AddComponent<CapsuleCollider>();
                    capsule.direction = 1;
                    capsule.center = center;
                    capsule.radius = radius;
                    capsule.height = Mathf.Max(size.y, radius * 2f);
                    if (colliderMaterial != null)
                    {
                        capsule.sharedMaterial = colliderMaterial;
                    }
                }
                else
                {
                    var box = go.AddComponent<BoxCollider>();
                    box.center = center;
                    box.size = size;
                    if (colliderMaterial != null)
                    {
                        box.sharedMaterial = colliderMaterial;
                    }
                }
            }

            return go;
        }

        private static string Key(Vector3 value)
        {
            return Mathf.RoundToInt(value.x * 1000f)
                   + "x" + Mathf.RoundToInt(value.y * 1000f)
                   + "x" + Mathf.RoundToInt(value.z * 1000f);
        }

        private static string Key(float value)
        {
            return Mathf.RoundToInt(value * 1000f).ToString();
        }
    }
}
