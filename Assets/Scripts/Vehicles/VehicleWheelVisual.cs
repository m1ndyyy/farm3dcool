using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Vehicles
{
    /// <summary>
    /// Runtime wheel rig for the low-poly machinery. The tractor has separate
    /// tyre/hub meshes, so those are grouped under pivots. The combine and the
    /// trailer bake their wheels into one mesh, so the tire submesh is split
    /// into four wheel meshes and re-parented to pivots.
    /// </summary>
    public sealed class VehicleWheelVisual : MonoBehaviour
    {
        private sealed class Wheel
        {
            public Transform Pivot;
            public float Radius = 0.5f;
            public bool Steerable;
            public Vector3 SteerAxis = Vector3.up;
            public float SpinAngle;
        }

        private readonly List<Wheel> _wheels = new List<Wheel>(4);
        private VehicleController _vehicle;
        private TrailerController _trailer;

        private bool _vehicleTickSeen;
        private float _lastSteerAngle;

        public int WheelCount => _wheels.Count;
        public bool IsReady => _wheels.Count > 0;
        public float WheelSpinAngle => _wheels.Count > 0 ? _wheels[0].SpinAngle : 0f;
        public float SteerAngleDegrees => _lastSteerAngle;

        public static VehicleWheelVisual AttachToVehicle(
            VehicleController vehicle,
            GameObject visual,
            string modelId)
        {
            if (vehicle == null || visual == null)
            {
                return null;
            }

            var wheelVisual = vehicle.gameObject.AddComponent<VehicleWheelVisual>();
            wheelVisual._vehicle = vehicle;
            wheelVisual.Build(visual, modelId);
            return wheelVisual;
        }

        public static VehicleWheelVisual AttachToTrailer(
            TrailerController trailer,
            GameObject visual,
            string modelId)
        {
            if (trailer == null || visual == null)
            {
                return null;
            }

            var wheelVisual = trailer.gameObject.AddComponent<VehicleWheelVisual>();
            wheelVisual._trailer = trailer;
            wheelVisual.Build(visual, modelId);
            return wheelVisual;
        }

        private void Build(GameObject visual, string modelId)
        {
            string id = modelId ?? string.Empty;
            if (id.IndexOf("tractor", StringComparison.OrdinalIgnoreCase) >= 0
                || HasNamedTires(visual.transform))
            {
                BuildNamedTractorWheels(visual);
            }
            else if (id.IndexOf("combine", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                BuildExtractedWheels(visual, 0.8f, true);
            }
            else if (id.IndexOf("trailer", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                BuildExtractedWheels(visual, 3.0f, false);
            }
        }

        private static bool HasNamedTires(Transform visual)
        {
            foreach (Transform child in visual.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.IndexOf("Tractor tyre", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private void BuildNamedTractorWheels(GameObject visual)
        {
            var hubs = new List<Transform>();
            var hubCenters = new List<Vector3>();
            foreach (Transform child in visual.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.IndexOf("Tractor hub", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Renderer renderer = child.GetComponent<Renderer>();
                    if (renderer != null)
                    {
                        hubs.Add(child);
                        hubCenters.Add(renderer.bounds.center);
                    }
                }
            }

            var usedHubs = new HashSet<Transform>();
            foreach (Transform child in visual.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.IndexOf("Tractor tyre", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                Renderer tyreRenderer = child.GetComponent<Renderer>();
                if (tyreRenderer == null)
                {
                    continue;
                }

                Bounds bounds = tyreRenderer.bounds;
                Vector3 centerWorld = bounds.center;
                Vector3 pivotLocal = visual.transform.InverseTransformPoint(centerWorld);
                Transform pivot = CreatePivot(visual.transform, child.name + " Pivot", pivotLocal);
                child.SetParent(pivot, true);

                int bestHub = -1;
                float bestDistance = float.MaxValue;
                for (int i = 0; i < hubs.Count; i++)
                {
                    if (usedHubs.Contains(hubs[i]))
                    {
                        continue;
                    }

                    float distance = (hubCenters[i] - centerWorld).sqrMagnitude;
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        bestHub = i;
                    }
                }

                if (bestHub >= 0)
                {
                    usedHubs.Add(hubs[bestHub]);
                    hubs[bestHub].SetParent(pivot, true);
                }

                _wheels.Add(new Wheel
                {
                    Pivot = pivot,
                    Radius = Mathf.Max(0.1f, Mathf.Max(bounds.extents.y, bounds.extents.z)),
                    Steerable = pivotLocal.z > 0.3f,
                    SteerAxis = Vector3.up
                });
            }
        }

        private void BuildExtractedWheels(GameObject visual, float axleSplitY, bool steerFront)
        {
            MeshFilter filter = visual.GetComponentInChildren<MeshFilter>();
            MeshRenderer renderer = filter != null ? filter.GetComponent<MeshRenderer>() : null;
            if (filter == null || renderer == null || filter.sharedMesh == null)
            {
                return;
            }

            Mesh source = filter.sharedMesh;
            if (!source.isReadable)
            {
                Debug.LogWarning("Farm3D: " + source.name + " is not readable; wheel animation is disabled.");
                return;
            }

            Material[] materials = renderer.sharedMaterials;
            int tireSubmesh = -1;
            Material tireMaterial = null;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] != null
                    && materials[i].name.IndexOf("Tire", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    tireSubmesh = i;
                    tireMaterial = materials[i];
                    break;
                }
            }

            if (tireSubmesh < 0)
            {
                return;
            }

            int[] tireTriangles = source.GetTriangles(tireSubmesh);
            if (tireTriangles == null || tireTriangles.Length == 0)
            {
                return;
            }

            Mesh mesh = UnityEngine.Object.Instantiate(source);
            mesh.name = source.name + " (Wheels Split)";

            Vector3[] vertices = source.vertices;
            Vector3[] normals = source.normals;
            bool hasNormals = normals != null && normals.Length == vertices.Length;
            Matrix4x4 toRoot = visual.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;

            var wheelVertices = new List<Vector3>[4];
            var wheelNormals = new List<Vector3>[4];
            for (int i = 0; i < 4; i++)
            {
                wheelVertices[i] = new List<Vector3>(96);
                wheelNormals[i] = new List<Vector3>(96);
            }

            for (int t = 0; t < tireTriangles.Length; t += 3)
            {
                int i0 = tireTriangles[t];
                int i1 = tireTriangles[t + 1];
                int i2 = tireTriangles[t + 2];
                Vector3 a = toRoot.MultiplyPoint3x4(vertices[i0]);
                Vector3 b = toRoot.MultiplyPoint3x4(vertices[i1]);
                Vector3 c = toRoot.MultiplyPoint3x4(vertices[i2]);
                Vector3 center = (a + b + c) / 3f;

                int side = center.x < 0f ? 0 : 1;
                int axle = center.y < axleSplitY ? 0 : 1;
                int bucket = axle * 2 + side;

                wheelVertices[bucket].Add(a);
                wheelVertices[bucket].Add(b);
                wheelVertices[bucket].Add(c);

                if (hasNormals)
                {
                    Vector3 na = toRoot.MultiplyVector(normals[i0]).normalized;
                    Vector3 nb = toRoot.MultiplyVector(normals[i1]).normalized;
                    Vector3 nc = toRoot.MultiplyVector(normals[i2]).normalized;
                    wheelNormals[bucket].Add(na);
                    wheelNormals[bucket].Add(nb);
                    wheelNormals[bucket].Add(nc);
                }
            }

            // Remove the original tire geometry so the split wheels are the
            // only copies visible on the model.
            mesh.SetTriangles(new int[0], tireSubmesh);
            filter.sharedMesh = mesh;

            for (int bucket = 0; bucket < 4; bucket++)
            {
                if (wheelVertices[bucket].Count < 3)
                {
                    continue;
                }

                Vector3 min = wheelVertices[bucket][0];
                Vector3 max = wheelVertices[bucket][0];
                for (int i = 1; i < wheelVertices[bucket].Count; i++)
                {
                    min = Vector3.Min(min, wheelVertices[bucket][i]);
                    max = Vector3.Max(max, wheelVertices[bucket][i]);
                }

                Vector3 center = (min + max) * 0.5f;
                Vector3 size = max - min;
                int axle = bucket / 2;

                var wheelObject = new GameObject("Wheel " + bucket);
                wheelObject.transform.SetParent(visual.transform, false);
                wheelObject.transform.localPosition = center;
                wheelObject.transform.localRotation = Quaternion.identity;
                wheelObject.transform.localScale = Vector3.one;

                var wheelMesh = new Mesh
                {
                    name = mesh.name + " Wheel " + bucket
                };

                Vector3[] relative = new Vector3[wheelVertices[bucket].Count];
                for (int i = 0; i < relative.Length; i++)
                {
                    relative[i] = wheelVertices[bucket][i] - center;
                }

                wheelMesh.SetVertices(relative);
                if (hasNormals)
                {
                    wheelMesh.SetNormals(wheelNormals[bucket]);
                }

                var indices = new int[relative.Length];
                for (int i = 0; i < indices.Length; i++)
                {
                    indices[i] = i;
                }

                wheelMesh.SetTriangles(indices, 0);
                wheelMesh.RecalculateBounds();

                var wheelFilter = wheelObject.AddComponent<MeshFilter>();
                wheelFilter.sharedMesh = wheelMesh;
                var wheelRenderer = wheelObject.AddComponent<MeshRenderer>();
                wheelRenderer.sharedMaterial = tireMaterial;
                wheelRenderer.shadowCastingMode = renderer.shadowCastingMode;
                wheelRenderer.receiveShadows = renderer.receiveShadows;

                _wheels.Add(new Wheel
                {
                    Pivot = wheelObject.transform,
                    Radius = Mathf.Max(0.1f, Mathf.Max(size.y, size.z) * 0.5f),
                    Steerable = steerFront && axle == 0,
                    SteerAxis = Vector3.forward
                });
            }
        }

        private static Transform CreatePivot(Transform parent, string name, Vector3 localPosition)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = localPosition;
            pivot.localRotation = Quaternion.identity;
            pivot.localScale = Vector3.one;
            return pivot;
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>
        /// Advances spin and steering; public so batchmode smoke tests can
        /// exercise the rig without entering Play mode.
        /// </summary>
        public void Tick(float dt)
        {
            if (_wheels.Count == 0)
            {
                return;
            }

            float speed = 0f;
            float steer = 0f;
            if (_vehicle != null)
            {
                speed = _vehicle.SpeedMps;
                steer = _vehicle.SteerInput;
            }
            else if (_trailer != null && _trailer.IsAttached && _trailer.Tractor != null)
            {
                speed = _trailer.Tractor.SpeedMps;
                steer = _trailer.Tractor.SteerInput * 0.5f;
            }

            dt = Mathf.Max(0f, dt);
            for (int i = 0; i < _wheels.Count; i++)
            {
                Wheel wheel = _wheels[i];
                if (wheel.Pivot == null)
                {
                    continue;
                }

                if (Mathf.Abs(speed) > 0.01f && dt > 0f)
                {
                    wheel.SpinAngle = Mathf.Repeat(
                        wheel.SpinAngle + speed / wheel.Radius * Mathf.Rad2Deg * dt,
                        360f);
                }

                float steerAngle = wheel.Steerable ? steer * 26f : 0f;
                if (wheel.Steerable)
                {
                    _lastSteerAngle = steerAngle;
                }

                wheel.Pivot.localRotation = Quaternion.AngleAxis(steerAngle, wheel.SteerAxis)
                                            * Quaternion.AngleAxis(wheel.SpinAngle, Vector3.right);
            }
        }
    }
}
