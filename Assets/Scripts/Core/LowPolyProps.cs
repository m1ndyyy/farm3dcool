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
    }
}
