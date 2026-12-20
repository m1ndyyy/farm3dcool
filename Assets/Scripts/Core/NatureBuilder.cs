using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Core
{
    /// <summary>
    /// Procedural low-poly nature: pines, leafy trees, bushes, rocks and grass.
    /// Positions are deterministic and avoid fields, roads, the driveway and yard.
    /// Trunks and rocks get colliders so the player cannot walk through them.
    /// Visual parts are folded into cached meshes per material and 48 m chunk,
    /// turning hundreds of tiny renderers into a few cullable batches.
    /// </summary>
    public static class NatureBuilder
    {
        private const float ChunkSize = 48f;

        private static Mesh _cone;
        private static Mesh _leaf;
        private static Mesh _rock;
        private static Mesh _trunk;
        private static MeshBatchSource _coneSource;
        private static MeshBatchSource _leafSource;
        private static MeshBatchSource _rockSource;
        private static MeshBatchSource _trunkSource;

        private static readonly List<Vector3> Occupied = new List<Vector3>();
        private static readonly Dictionary<string, Batch> Batches = new Dictionary<string, Batch>();
        private static readonly Dictionary<string, Mesh> BatchCache = new Dictionary<string, Mesh>();

        private sealed class Batch
        {
            public Material Material;
            public string Category;
            public bool CastShadows;
            public int ChunkX;
            public int ChunkZ;
            public readonly MeshBatchBuilder Builder = new MeshBatchBuilder();
        }

        public static Transform Build(Transform world)
        {
            var root = new GameObject("Nature").transform;
            root.SetParent(world, false);

            EnsureSources();
            Occupied.Clear();
            Batches.Clear();

            var random = new System.Random(20261128);
            SpawnTrees(root, random, 70);
            SpawnRocks(root, random, 34);
            SpawnBushes(root, random, 50);
            SpawnGrass(root, random, 90);

            CommitBatches(root);
            root.gameObject.AddComponent<NatureRenderCuller>();
            return root;
        }

        private static void EnsureSources()
        {
            if (_cone == null)
            {
                _cone = LowPolyMesh.CreateCone(1f, 1f, 8);
                _coneSource = new MeshBatchSource(_cone);
            }

            if (_leaf == null)
            {
                _leaf = LowPolyMesh.CreateIcosahedron(1f);
                _leafSource = new MeshBatchSource(_leaf);
            }

            if (_rock == null)
            {
                _rock = LowPolyMesh.CreateIcosahedron(1f);
                _rockSource = new MeshBatchSource(_rock);
            }

            if (_trunk == null)
            {
                // Unit-height cylinder spanning -1..1 like the built-in
                // primitive, but eight-sided and flat-shaded.
                _trunk = LowPolyMesh.CreateCylinder(0.5f, 2f, 8);
                _trunkSource = new MeshBatchSource(_trunk);
            }
        }

        private static void SpawnTrees(Transform root, System.Random random, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (!TryFindPoint(random, 6f, out Vector3 position))
                {
                    continue;
                }

                bool pine = random.NextDouble() < 0.55;
                float scale = 0.8f + (float)random.NextDouble() * 0.5f;
                var tree = new GameObject(pine ? "Pine" : "Tree");
                tree.transform.SetParent(root, false);
                tree.transform.position = position;
                tree.transform.rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);

                AddPart(
                    tree.transform,
                    _trunkSource,
                    Palette.Wood,
                    "Trunk",
                    new Vector3(0f, 1.1f * scale, 0f),
                    Quaternion.identity,
                    new Vector3(0.5f * scale, 1.1f * scale, 0.5f * scale),
                    true);

                if (pine)
                {
                    AddPart(tree.transform, _coneSource, Palette.LeafA, "Foliage",
                        new Vector3(0f, 1.6f * scale, 0f), Quaternion.Euler(0f, 15f, 0f),
                        new Vector3(2.4f, 2.4f, 2.4f) * scale, true);
                    AddPart(tree.transform, _coneSource, Palette.LeafB, "Foliage",
                        new Vector3(0f, 3.0f * scale, 0f), Quaternion.Euler(0f, -10f, 0f),
                        new Vector3(1.9f, 2.1f, 1.9f) * scale, true);
                    AddPart(tree.transform, _coneSource, Palette.LeafA, "Foliage",
                        new Vector3(0f, 4.2f * scale, 0f), Quaternion.Euler(0f, 25f, 0f),
                        new Vector3(1.35f, 1.9f, 1.35f) * scale, true);
                }
                else
                {
                    AddPart(tree.transform, _leafSource, Palette.LeafA, "Foliage",
                        new Vector3(-0.5f, 3.0f, 0.2f) * scale, Quaternion.identity,
                        new Vector3(1.9f, 1.6f, 1.9f) * scale, true);
                    AddPart(tree.transform, _leafSource, Palette.LeafB, "Foliage",
                        new Vector3(0.4f, 3.9f, -0.2f) * scale, Quaternion.identity,
                        new Vector3(1.6f, 1.4f, 1.6f) * scale, true);
                    AddPart(tree.transform, _leafSource, Palette.LeafA, "Foliage",
                        new Vector3(0.1f, 3.4f, 1.0f) * scale, Quaternion.identity,
                        new Vector3(1.2f, 1.1f, 1.2f) * scale, true);
                }

                var collider = tree.AddComponent<CapsuleCollider>();
                collider.radius = 0.38f * scale;
                collider.height = 2.4f * scale;
                collider.center = new Vector3(0f, 1.2f * scale, 0f);
                MassBody.Attach(tree, 900f * scale, false, false);

                Occupied.Add(position);
            }
        }

        private static void SpawnRocks(Transform root, System.Random random, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (!TryFindPoint(random, 3f, out Vector3 position))
                {
                    continue;
                }

                var rock = new GameObject("Rock");
                rock.transform.SetParent(root, false);
                rock.transform.position = position;
                rock.transform.rotation = Quaternion.Euler(
                    (float)random.NextDouble() * 20f,
                    (float)random.NextDouble() * 360f,
                    (float)random.NextDouble() * 20f);

                float scale = 0.8f + (float)random.NextDouble() * 1.1f;
                AddPart(
                    rock.transform,
                    _rockSource,
                    Palette.Rock,
                    "Rock",
                    new Vector3(0f, 0.45f * scale, 0f),
                    Quaternion.identity,
                    new Vector3(1.5f, 0.9f, 1.2f) * scale,
                    true);

                var collider = rock.AddComponent<BoxCollider>();
                collider.size = new Vector3(2.6f, 1.0f, 2.1f) * scale;
                collider.center = new Vector3(0f, 0.5f * scale, 0f);
                MassBody.Attach(rock, 520f * scale, false, false);

                Occupied.Add(position);
            }
        }

        private static void SpawnBushes(Transform root, System.Random random, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (!TryFindPoint(random, 2.5f, out Vector3 position))
                {
                    continue;
                }

                var bush = new GameObject("Bush");
                bush.transform.SetParent(root, false);
                bush.transform.position = position;
                bush.transform.rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);

                float scale = 0.6f + (float)random.NextDouble() * 0.6f;
                AddPart(bush.transform, _leafSource, Palette.LeafA, "Foliage",
                    new Vector3(-0.4f, 0.55f, 0f) * scale, Quaternion.identity,
                    new Vector3(1.1f, 0.9f, 1.1f) * scale, true);
                AddPart(bush.transform, _leafSource, Palette.LeafB, "Foliage",
                    new Vector3(0.35f, 0.85f, 0.2f) * scale, Quaternion.identity,
                    new Vector3(0.9f, 0.8f, 0.9f) * scale, true);

                Occupied.Add(position);
            }
        }

        private static void SpawnGrass(Transform root, System.Random random, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (!TryFindPoint(random, 1.2f, out Vector3 position))
                {
                    continue;
                }

                var tuft = new GameObject("Grass Tuft");
                tuft.transform.SetParent(root, false);
                tuft.transform.position = position;
                tuft.transform.rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);

                float scale = 0.5f + (float)random.NextDouble() * 0.5f;
                // Grass casts shadows like every other nature part: the
                // Stage 9 batch rewrite had turned them off, which read as
                // missing ground shadows around the tufts.
                AddPart(tuft.transform, _coneSource, Palette.LeafB, "Grass",
                    new Vector3(-0.18f, 0f, 0f) * scale, Quaternion.Euler(0f, -8f, 0f),
                    new Vector3(0.18f, 0.7f, 0.18f) * scale, true);
                AddPart(tuft.transform, _coneSource, Palette.LeafA, "Grass",
                    new Vector3(0.16f, 0f, 0.08f) * scale, Quaternion.Euler(0f, 14f, 0f),
                    new Vector3(0.15f, 0.9f, 0.15f) * scale, true);
                AddPart(tuft.transform, _coneSource, Palette.LeafB, "Grass",
                    new Vector3(0f, 0f, -0.2f) * scale, Quaternion.Euler(0f, 32f, 0f),
                    new Vector3(0.13f, 0.6f, 0.13f) * scale, true);
            }
        }

        private static void AddPart(
            Transform parent,
            MeshBatchSource source,
            Material material,
            string category,
            Vector3 localPosition,
            Quaternion localRotation,
            Vector3 localScale,
            bool castShadows)
        {
            if (parent == null || source == null || !source.IsValid || material == null)
            {
                return;
            }

            Matrix4x4 matrix = parent.localToWorldMatrix
                               * Matrix4x4.TRS(localPosition, localRotation, localScale);
            Vector3 worldPosition = new Vector3(matrix.m03, matrix.m13, matrix.m23);
            int chunkX = Mathf.FloorToInt(worldPosition.x / ChunkSize);
            int chunkZ = Mathf.FloorToInt(worldPosition.z / ChunkSize);
            string key = material.name + "|" + category + "|" + (castShadows ? "1" : "0")
                         + "|" + chunkX + "|" + chunkZ;

            if (!Batches.TryGetValue(key, out Batch batch))
            {
                batch = new Batch
                {
                    Material = material,
                    Category = category,
                    CastShadows = castShadows,
                    ChunkX = chunkX,
                    ChunkZ = chunkZ
                };
                Batches.Add(key, batch);
            }

            batch.Builder.Add(source, matrix);
        }

        private static void CommitBatches(Transform root)
        {
            if (Batches.Count == 0)
            {
                return;
            }

            var batchRoot = new GameObject("Batches").transform;
            batchRoot.SetParent(root, false);

            var keys = new List<string>(Batches.Keys);
            keys.Sort(StringComparer.Ordinal);
            for (int i = 0; i < keys.Count; i++)
            {
                Batch batch = Batches[keys[i]];
                if (batch.Builder.VertexCount == 0)
                {
                    continue;
                }

                string batchedKey = batch.Material.name + "|" + batch.Category + "|"
                                    + (batch.CastShadows ? "1" : "0") + "|"
                                    + batch.ChunkX + "|" + batch.ChunkZ;
                string meshName = "Nature " + batch.Category + " " + batch.Material.name
                                  + " " + batch.ChunkX + "_" + batch.ChunkZ;
                if (!BatchCache.TryGetValue(batchedKey, out Mesh mesh) || mesh == null)
                {
                    mesh = batch.Builder.Build(meshName);
                    BatchCache[batchedKey] = mesh;
                }

                var go = new GameObject(meshName);
                go.transform.SetParent(batchRoot, false);

                var filter = go.AddComponent<MeshFilter>();
                filter.sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = batch.Material;
                renderer.shadowCastingMode = batch.CastShadows
                    ? ShadowCastingMode.On
                    : ShadowCastingMode.Off;
                renderer.receiveShadows = true;
            }

            Batches.Clear();
        }

        private static bool TryFindPoint(System.Random random, float spacing, out Vector3 position)
        {
            for (int attempt = 0; attempt < 60; attempt++)
            {
                float x = -145f + (float)random.NextDouble() * 290f;
                float z = -145f + (float)random.NextDouble() * 290f;
                var candidate = new Vector3(x, 0f, z);

                if (!IsFree(candidate))
                {
                    continue;
                }

                bool tooClose = false;
                for (int i = 0; i < Occupied.Count; i++)
                {
                    if ((Occupied[i] - candidate).sqrMagnitude < spacing * spacing)
                    {
                        tooClose = true;
                        break;
                    }
                }

                if (tooClose)
                {
                    continue;
                }

                position = candidate;
                return true;
            }

            position = Vector3.zero;
            return false;
        }

        private static bool IsFree(Vector3 point)
        {
            if (Mathf.Abs(point.x) > 146f || Mathf.Abs(point.z) > 146f)
            {
                return false;
            }

            // Fields plus a safety margin.
            if (Inside(point, -129f, -1f, 36f, 124f)
                || Inside(point, 1f, 109f, 45f, 125f)
                || Inside(point, -114f, -26f, -54f, 14f)
                || Inside(point, 6f, 74f, -44f, 4f))
            {
                return false;
            }

            // Road and driveway.
            if (Inside(point, -150f, 150f, 21f, 29f)
                || Inside(point, -5f, 5f, -92f, 30f))
            {
                return false;
            }

            // Farmyard and buildings.
            if (Inside(point, -36f, 36f, -112f, -54f))
            {
                return false;
            }

            // Separate machinery dealership east of the farm: apron, office,
            // hangars and the access road through the east gate.
            if (Inside(point, 26f, 110f, -130f, -56f))
            {
                return false;
            }

            return true;
        }

        private static bool Inside(Vector3 point, float minX, float maxX, float minZ, float maxZ)
        {
            return point.x >= minX && point.x <= maxX && point.z >= minZ && point.z <= maxZ;
        }
    }
}
