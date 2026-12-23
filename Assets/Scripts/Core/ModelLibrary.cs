using System.Collections.Generic;
using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Loads the Stage 3 FBX models from Resources, normalizes their pivot
    /// (bottom-center) and optionally adds static mesh collision.
    /// </summary>
    public static class ModelLibrary
    {
        private static readonly Dictionary<string, GameObject> Cache = new Dictionary<string, GameObject>();

        public static GameObject Load(string resourcePath)
        {
            if (Cache.TryGetValue(resourcePath, out GameObject cached) && cached != null)
            {
                return cached;
            }

            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null)
            {
                // Models without an FBX asset are built from code instead.
                prefab = ProceduralModels.TryCreate(resourcePath);
                // Unlike imported prefabs, generated templates are scene objects.
                // Keep the source out of the world, including the origin of the map.
                if (prefab != null)
                {
                    prefab.SetActive(false);
                    prefab.hideFlags = HideFlags.HideAndDontSave;
                }
            }

            if (prefab == null)
            {
                Debug.LogWarning("Farm3D: model not found at Resources/" + resourcePath);
            }

            Cache[resourcePath] = prefab;
            return prefab;
        }

        /// <summary>
        /// Spawns a model in world space, scales it to targetHeight (0 = native),
        /// then moves it so its bottom-center sits exactly on position.
        /// </summary>
        public static GameObject Spawn(
            string resourcePath,
            Transform parent,
            Vector3 position,
            float yaw,
            float targetHeight,
            bool meshCollider)
        {
            GameObject prefab = Load(resourcePath);
            if (prefab == null)
            {
                return null;
            }

            GameObject instance = CreateInstance(prefab, parent);
            instance.transform.position = position;

            // The FBX importer stores an axis-correction rotation on the prefab
            // root. Preserve it and apply the requested yaw around world Y.
            Quaternion baseRotation = instance.transform.rotation;
            instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * baseRotation;

            Bounds bounds = CalculateBounds(instance);
            if (targetHeight > 0.01f && bounds.size.y > 0.001f)
            {
                float scale = targetHeight / bounds.size.y;
                instance.transform.localScale *= scale;
                bounds = CalculateBounds(instance);
            }

            Vector3 shift = new Vector3(
                bounds.center.x - position.x,
                bounds.min.y - position.y,
                bounds.center.z - position.z);
            instance.transform.position -= shift;

            if (meshCollider)
            {
                AddMeshCollider(instance);
            }

            return instance;
        }

        /// <summary>
        /// Spawns a model as a child at local zero without changing its pivot.
        /// Used for the animated farmer under the CharacterController.
        /// </summary>
        public static GameObject Attach(string resourcePath, Transform parent)
        {
            GameObject prefab = Load(resourcePath);
            if (prefab == null)
            {
                return null;
            }

            GameObject instance = CreateInstance(prefab, parent);
            instance.transform.localPosition = Vector3.zero;
            return instance;
        }

        private static GameObject CreateInstance(GameObject prefab, Transform parent)
        {
            GameObject instance = Object.Instantiate(prefab, parent, false);
            instance.name = prefab.name;
            instance.hideFlags = HideFlags.None;
            instance.SetActive(true);
            return instance;
        }

        public static Bounds CalculateBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
            bool hasBounds = false;
            Bounds bounds = new Bounds(root.transform.position, Vector3.zero);

            foreach (Renderer renderer in renderers)
            {
                if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return bounds;
        }

        public static void AddMeshCollider(GameObject root)
        {
            MeshFilter filter = root.GetComponentInChildren<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
            {
                return;
            }

            var collider = filter.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = filter.sharedMesh;
            collider.convex = false;
        }

        public static bool TryGetRenderable(
            string resourcePath,
            out Mesh mesh,
            out Material[] materials)
        {
            mesh = null;
            materials = null;

            GameObject prefab = Load(resourcePath);
            if (prefab == null)
            {
                return false;
            }

            MeshFilter filter = prefab.GetComponentInChildren<MeshFilter>();
            MeshRenderer renderer = prefab.GetComponentInChildren<MeshRenderer>();
            if (filter == null || renderer == null || filter.sharedMesh == null)
            {
                return false;
            }

            Mesh source = filter.sharedMesh;
            if (!source.isReadable)
            {
                Debug.LogWarning("Farm3D: mesh " + source.name + " is not readable; crop clumps disabled.");
                return false;
            }

            Matrix4x4 relative = prefab.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            mesh = BakeMesh(source, relative, source.name + " Baked");
            materials = renderer.sharedMaterials;
            return true;
        }

        /// <summary>
        /// Bakes the prefab root transform (FBX axis correction and scale) into
        /// a mesh copy so it can be drawn with world-space instance matrices.
        /// </summary>
        private static Mesh BakeMesh(Mesh source, Matrix4x4 matrix, string name)
        {
            Mesh copy = Object.Instantiate(source);
            copy.name = name;

            Vector3[] vertices = source.vertices;
            Vector3[] normals = source.normals;
            bool hasNormals = normals != null && normals.Length == vertices.Length;

            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = matrix.MultiplyPoint3x4(vertices[i]);
                if (hasNormals)
                {
                    normals[i] = matrix.MultiplyVector(normals[i]).normalized;
                }
            }

            copy.vertices = vertices;
            if (hasNormals)
            {
                copy.normals = normals;
            }

            copy.RecalculateBounds();
            return copy;
        }
    }
}
