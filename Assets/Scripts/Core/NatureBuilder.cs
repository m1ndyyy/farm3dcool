using System.Collections.Generic;
using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Procedural low-poly nature: pines, leafy trees, bushes, rocks and grass.
    /// Positions are deterministic and avoid fields, roads, the driveway and yard.
    /// Trunks and rocks get colliders so the player cannot walk through them.
    /// </summary>
    public static class NatureBuilder
    {
        private static Mesh _cone;
        private static Mesh _leaf;
        private static Mesh _rock;

        private static readonly List<Vector3> Occupied = new List<Vector3>();

        public static Transform Build(Transform world)
        {
            var root = new GameObject("Nature").transform;
            root.SetParent(world, false);

            _cone = LowPolyMesh.CreateCone(1f, 1f, 8);
            _leaf = LowPolyMesh.CreateIcosahedron(1f);
            _rock = LowPolyMesh.CreateIcosahedron(1f);

            Occupied.Clear();

            var random = new System.Random(20261128);
            SpawnTrees(root, random, 70);
            SpawnRocks(root, random, 34);
            SpawnBushes(root, random, 50);
            SpawnGrass(root, random, 90);

            return root;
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

                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.name = "Trunk";
                trunk.transform.SetParent(tree.transform, false);
                trunk.transform.localPosition = new Vector3(0f, 1.1f * scale, 0f);
                trunk.transform.localScale = new Vector3(0.5f * scale, 1.1f * scale, 0.5f * scale);
                trunk.GetComponent<Renderer>().sharedMaterial = Palette.Wood;
                RuntimeUtility.Destroy(trunk.GetComponent<Collider>());

                if (pine)
                {
                    CreateCone(tree.transform, "Pine Low", new Vector3(0f, 1.6f * scale, 0f),
                        new Vector3(2.4f, 2.4f, 2.4f) * scale, Palette.LeafA, 15f);
                    CreateCone(tree.transform, "Pine Mid", new Vector3(0f, 3.0f * scale, 0f),
                        new Vector3(1.9f, 2.1f, 1.9f) * scale, Palette.LeafB, -10f);
                    CreateCone(tree.transform, "Pine Top", new Vector3(0f, 4.2f * scale, 0f),
                        new Vector3(1.35f, 1.9f, 1.35f) * scale, Palette.LeafA, 25f);
                }
                else
                {
                    CreateLeaf(tree.transform, "Crown Low", new Vector3(-0.5f, 3.0f, 0.2f) * scale,
                        new Vector3(1.9f, 1.6f, 1.9f) * scale, Palette.LeafA);
                    CreateLeaf(tree.transform, "Crown High", new Vector3(0.4f, 3.9f, -0.2f) * scale,
                        new Vector3(1.6f, 1.4f, 1.6f) * scale, Palette.LeafB);
                    CreateLeaf(tree.transform, "Crown Side", new Vector3(0.1f, 3.4f, 1.0f) * scale,
                        new Vector3(1.2f, 1.1f, 1.2f) * scale, Palette.LeafA);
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
                var mesh = CreateMeshObject(
                    rock.transform,
                    "Rock Mesh",
                    _rock,
                    Palette.Rock,
                    new Vector3(0f, 0.45f * scale, 0f),
                    new Vector3(1.5f, 0.9f, 1.2f) * scale,
                    Quaternion.identity);

                mesh.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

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
                CreateLeaf(bush.transform, "Bush Low", new Vector3(-0.4f, 0.55f, 0f) * scale,
                    new Vector3(1.1f, 0.9f, 1.1f) * scale, Palette.LeafA);
                CreateLeaf(bush.transform, "Bush High", new Vector3(0.35f, 0.85f, 0.2f) * scale,
                    new Vector3(0.9f, 0.8f, 0.9f) * scale, Palette.LeafB);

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
                CreateCone(tuft.transform, "Blade A", new Vector3(-0.18f, 0f, 0f) * scale,
                    new Vector3(0.18f, 0.7f, 0.18f) * scale, Palette.LeafB, -8f);
                CreateCone(tuft.transform, "Blade B", new Vector3(0.16f, 0f, 0.08f) * scale,
                    new Vector3(0.15f, 0.9f, 0.15f) * scale, Palette.LeafA, 14f);
                CreateCone(tuft.transform, "Blade C", new Vector3(0f, 0f, -0.2f) * scale,
                    new Vector3(0.13f, 0.6f, 0.13f) * scale, Palette.LeafB, 32f);
            }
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

        private static void CreateCone(
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 scale,
            Material material,
            float yaw)
        {
            CreateMeshObject(
                parent,
                name,
                _cone,
                material,
                localPosition,
                scale,
                Quaternion.Euler(0f, yaw, 0f));
        }

        private static void CreateLeaf(
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 scale,
            Material material)
        {
            CreateMeshObject(
                parent,
                name,
                _leaf,
                material,
                localPosition,
                scale,
                Quaternion.identity);
        }

        private static GameObject CreateMeshObject(
            Transform parent,
            string name,
            Mesh mesh,
            Material material,
            Vector3 localPosition,
            Vector3 scale,
            Quaternion rotation)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = rotation;
            go.transform.localScale = scale;

            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return go;
        }
    }
}
