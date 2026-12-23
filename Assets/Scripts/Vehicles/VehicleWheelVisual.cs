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
            public bool Spins = true;
            public bool Front;
            public Vector3 SteerAxis = Vector3.up;
            public Vector3 SpinAxis = Vector3.right;
            public float SteerSign = 1f;
            public float SteerAngle;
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
        public int FrontWheelCount => CountWheels(true);
        public int RearWheelCount => CountWheels(false);
        public int SpinningWheelCount => CountSpinningWheels();

        public float FrontWheelSpinAngle => AverageSpin(true);
        public float RearWheelSpinAngle => AverageSpin(false);
        public float FrontSteerAngleDegrees => AverageSteer(true);
        public float RearSteerAngleDegrees => AverageSteer(false);

        public Transform GetWheelPivot(int index)
        {
            return index >= 0 && index < _wheels.Count ? _wheels[index].Pivot : null;
        }

        public bool IsFrontWheel(int index)
        {
            return index >= 0 && index < _wheels.Count && _wheels[index].Front;
        }

        public bool IsSteerableWheel(int index)
        {
            return index >= 0 && index < _wheels.Count && _wheels[index].Steerable;
        }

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
            if (id == Farm3D.Core.MachineCatalog.Lamba)
            {
                foreach (Transform pivot in visual.transform)
                {
                    if (pivot.name != "Car wheel") continue;
                    bool front = pivot.localPosition.z > 0;
                    _wheels.Add(new Wheel
                    {
                        Pivot = pivot, Front = front, Steerable = front,
                        Radius = Farm3D.Core.ProceduralModels.CarWheelRadius
                    });
                }
            }
            else if (id.IndexOf("tractor", StringComparison.OrdinalIgnoreCase) >= 0
                || HasNamedTires(visual.transform))
            {
                BuildNamedTractorWheels(visual);
            }
            else if (id.IndexOf("combine", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                // Real combine layout: all four wheels roll, the small rear
                // pair also steers. The old setup left the rear wheels frozen
                // while steering, which looked broken on a moving combine.
                BuildExtractedWheels(visual, 0.8f, false, true, true, true);
            }
            else if (id.IndexOf("trailer", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                BuildExtractedWheels(visual, 3.0f, false, false, true, true);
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
            Transform vehicleRoot = visual.transform.parent != null
                ? visual.transform.parent
                : visual.transform;
            Vector3 visualUp = visual.transform.InverseTransformDirection(vehicleRoot.up).normalized;
            Vector3 visualRight = visual.transform.InverseTransformDirection(vehicleRoot.right).normalized;
            if (visualUp.sqrMagnitude < 0.001f)
            {
                visualUp = Vector3.up;
            }

            if (visualRight.sqrMagnitude < 0.001f)
            {
                visualRight = Vector3.right;
            }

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
                Vector3 vehicleLocal = vehicleRoot.InverseTransformPoint(centerWorld);
                Transform pivot = CreatePivot(visual.transform, child.name + " Pivot", pivotLocal);
                child.SetParent(pivot, true);
                bool front = vehicleLocal.z > 0.3f;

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
                    Steerable = front,
                    Spins = true,
                    Front = front,
                    SteerAxis = visualUp,
                    SpinAxis = visualRight
                });
            }
        }

        private void BuildExtractedWheels(
            GameObject visual,
            float fallbackAxleSplitY,
            bool steerFront,
            bool steerRear,
            bool spinFront,
            bool spinRear)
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

            Material spokeMaterial = FindMaterial(materials, "Paint Yellow")
                                     ?? FindMaterial(materials, "Metal")
                                     ?? tireMaterial;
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

            // FBX meshes are often authored Z-up. Classify wheels in the
            // vehicle root's local space (where +Z is always the front), but
            // build the wheel pivots/meshes in the visual's local space.
            Transform vehicleRoot = visual.transform.parent != null
                ? visual.transform.parent
                : visual.transform;
            Matrix4x4 toVehicle = vehicleRoot.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            Matrix4x4 toVisual = visual.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;

            Vector3[] centers = new Vector3[tireTriangles.Length / 3];
            float minZ = float.MaxValue;
            float maxZ = float.MinValue;
            for (int t = 0, c = 0; t < tireTriangles.Length; t += 3, c++)
            {
                Vector3 a = toVehicle.MultiplyPoint3x4(vertices[tireTriangles[t]]);
                Vector3 b = toVehicle.MultiplyPoint3x4(vertices[tireTriangles[t + 1]]);
                Vector3 d = toVehicle.MultiplyPoint3x4(vertices[tireTriangles[t + 2]]);
                Vector3 center = (a + b + d) / 3f;
                centers[c] = center;
                minZ = Mathf.Min(minZ, center.z);
                maxZ = Mathf.Max(maxZ, center.z);
            }

            float midZ = (minZ + maxZ) * 0.5f;
            Vector3 visualUp = visual.transform.InverseTransformDirection(vehicleRoot.up);
            Vector3 visualRight = visual.transform.InverseTransformDirection(vehicleRoot.right);
            if (visualUp.sqrMagnitude < 0.001f)
            {
                visualUp = Vector3.up;
            }

            if (visualRight.sqrMagnitude < 0.001f)
            {
                visualRight = Vector3.right;
            }

            visualUp.Normalize();
            visualRight.Normalize();
            var wheelVertices = new List<Vector3>[4];
            var wheelNormals = new List<Vector3>[4];
            var triangleCounts = new int[4];
            var centerSums = new Vector3[4];
            var centerCounts = new int[4];
            for (int i = 0; i < 4; i++)
            {
                wheelVertices[i] = new List<Vector3>(96);
                wheelNormals[i] = new List<Vector3>(96);
            }

            for (int t = 0, c = 0; t < tireTriangles.Length; t += 3, c++)
            {
                Vector3 center = centers[c];
                int side = center.x < 0f ? 0 : 1;
                int axle = center.z >= midZ ? 0 : 1;
                int bucket = axle * 2 + side;
                triangleCounts[bucket]++;
                centerSums[bucket] += center;
                centerCounts[bucket]++;

                int i0 = tireTriangles[t];
                int i1 = tireTriangles[t + 1];
                int i2 = tireTriangles[t + 2];
                Vector3 a = toVisual.MultiplyPoint3x4(vertices[i0]);
                Vector3 b = toVisual.MultiplyPoint3x4(vertices[i1]);
                Vector3 d = toVisual.MultiplyPoint3x4(vertices[i2]);

                wheelVertices[bucket].Add(a);
                wheelVertices[bucket].Add(b);
                wheelVertices[bucket].Add(d);

                if (hasNormals)
                {
                    Vector3 na = toVisual.MultiplyVector(normals[i0]).normalized;
                    Vector3 nb = toVisual.MultiplyVector(normals[i1]).normalized;
                    Vector3 nc = toVisual.MultiplyVector(normals[i2]).normalized;
                    wheelNormals[bucket].Add(na);
                    wheelNormals[bucket].Add(nb);
                    wheelNormals[bucket].Add(nc);
                }
            }

            // Some baked models place the two axles at different heights. If
            // the Z split produced an empty bucket, fall back to the vehicle-
            // local Y split; front/rear labels still use local Z.
            if (triangleCounts[0] == 0 || triangleCounts[1] == 0
                || triangleCounts[2] == 0 || triangleCounts[3] == 0)
            {
                for (int i = 0; i < 4; i++)
                {
                    wheelVertices[i].Clear();
                    wheelNormals[i].Clear();
                    triangleCounts[i] = 0;
                    centerSums[i] = Vector3.zero;
                    centerCounts[i] = 0;
                }

                for (int t = 0, c = 0; t < tireTriangles.Length; t += 3, c++)
                {
                    Vector3 center = centers[c];
                    int side = center.x < 0f ? 0 : 1;
                    int axle = center.y < fallbackAxleSplitY ? 0 : 1;
                    int bucket = axle * 2 + side;
                    triangleCounts[bucket]++;
                    centerSums[bucket] += center;
                    centerCounts[bucket]++;

                    int i0 = tireTriangles[t];
                    int i1 = tireTriangles[t + 1];
                    int i2 = tireTriangles[t + 2];
                    Vector3 a = toVisual.MultiplyPoint3x4(vertices[i0]);
                    Vector3 b = toVisual.MultiplyPoint3x4(vertices[i1]);
                    Vector3 d = toVisual.MultiplyPoint3x4(vertices[i2]);

                    wheelVertices[bucket].Add(a);
                    wheelVertices[bucket].Add(b);
                    wheelVertices[bucket].Add(d);

                    if (hasNormals)
                    {
                        Vector3 na = toVisual.MultiplyVector(normals[i0]).normalized;
                        Vector3 nb = toVisual.MultiplyVector(normals[i1]).normalized;
                        Vector3 nc = toVisual.MultiplyVector(normals[i2]).normalized;
                        wheelNormals[bucket].Add(na);
                        wheelNormals[bucket].Add(nb);
                        wheelNormals[bucket].Add(nc);
                    }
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
                Vector3 vehicleCenter = centerCounts[bucket] > 0
                    ? centerSums[bucket] / centerCounts[bucket]
                    : Vector3.zero;
                bool front = vehicleCenter.z >= midZ;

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

                // The imported tyre submesh is rotationally symmetric, so a
                // spinning tyre is invisible. Two contrasting spokes make the
                // roll direction readable, especially on the trailer.
                AddSpinSpokes(
                    wheelObject.transform,
                    spokeMaterial,
                    Mathf.Max(0.05f, size.x * 0.5f),
                    Mathf.Max(0.1f, Mathf.Max(size.y, size.z) * 0.5f));

                _wheels.Add(new Wheel
                {
                    Pivot = wheelObject.transform,
                    Radius = Mathf.Max(0.1f, Mathf.Max(size.y, size.z) * 0.5f),
                    Steerable = front ? steerFront : steerRear,
                    Spins = front ? spinFront : spinRear,
                    Front = front,
                    SteerAxis = visualUp,
                    SpinAxis = visualRight,
                    // A rear-steered combine turns the opposite way at the
                    // rear axle. Without this sign the body visibly turns away
                    // from the wheels.
                    SteerSign = front ? 1f : -1f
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

        private static Material FindMaterial(Material[] materials, string namePart)
        {
            if (materials == null)
            {
                return null;
            }

            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] != null
                    && materials[i].name.IndexOf(namePart, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return materials[i];
                }
            }

            return null;
        }

        private static void AddSpinSpokes(
            Transform pivot,
            Material material,
            float halfWidth,
            float radius)
        {
            if (pivot == null || material == null)
            {
                return;
            }

            float thickness = Mathf.Max(0.025f, radius * 0.055f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int bar = 0; bar < 2; bar++)
                {
                    GameObject spoke = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    spoke.name = "Wheel Spoke";
                    spoke.transform.SetParent(pivot, false);
                    spoke.transform.localPosition = new Vector3(
                        side * (halfWidth + thickness * 0.7f),
                        0f,
                        0f);
                    spoke.transform.localRotation = Quaternion.Euler(bar * 90f, 0f, 0f);
                    spoke.transform.localScale = new Vector3(
                        thickness,
                        thickness * 1.35f,
                        radius * 1.5f);

                    Collider collider = spoke.GetComponent<Collider>();
                    if (collider != null)
                    {
                        if (Application.isPlaying)
                        {
                            UnityEngine.Object.Destroy(collider);
                        }
                        else
                        {
                            UnityEngine.Object.DestroyImmediate(collider);
                        }
                    }

                    Renderer spokeRenderer = spoke.GetComponent<Renderer>();
                    if (spokeRenderer != null)
                    {
                        spokeRenderer.sharedMaterial = material;
                        spokeRenderer.shadowCastingMode = ShadowCastingMode.Off;
                        spokeRenderer.receiveShadows = false;
                    }
                }
            }
        }

        private int CountWheels(bool front)
        {
            int count = 0;
            for (int i = 0; i < _wheels.Count; i++)
            {
                if (_wheels[i].Front == front)
                {
                    count++;
                }
            }

            return count;
        }

        private int CountSpinningWheels()
        {
            int count = 0;
            for (int i = 0; i < _wheels.Count; i++)
            {
                if (_wheels[i].Spins)
                {
                    count++;
                }
            }

            return count;
        }

        private float AverageSpin(bool front)
        {
            float sum = 0f;
            int count = 0;
            for (int i = 0; i < _wheels.Count; i++)
            {
                Wheel wheel = _wheels[i];
                if (wheel.Front == front)
                {
                    sum += wheel.SpinAngle;
                    count++;
                }
            }

            return count > 0 ? sum / count : 0f;
        }

        private float AverageSteer(bool front)
        {
            float sum = 0f;
            int count = 0;
            for (int i = 0; i < _wheels.Count; i++)
            {
                Wheel wheel = _wheels[i];
                if (wheel.Front == front)
                {
                    sum += wheel.SteerAngle;
                    count++;
                }
            }

            return count > 0 ? sum / count : 0f;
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
            else if (_trailer != null)
            {
                // Measured trailer motion stays valid while hitched, when the
                // player shoves it, and after a save/load.
                speed = _trailer.MeasuredSpeedMps;
                steer = _trailer.IsAttached && _trailer.Tractor != null
                    ? _trailer.Tractor.SteerInput * 0.5f
                    : 0f;
            }

            dt = Mathf.Max(0f, dt);
            for (int i = 0; i < _wheels.Count; i++)
            {
                Wheel wheel = _wheels[i];
                if (wheel.Pivot == null)
                {
                    continue;
                }

                if (wheel.Spins && Mathf.Abs(speed) > 0.01f && dt > 0f)
                {
                    wheel.SpinAngle = Mathf.Repeat(
                        wheel.SpinAngle + speed / wheel.Radius * Mathf.Rad2Deg * dt,
                        360f);
                }

                float steerAngle = wheel.Steerable
                    ? steer * 26f * wheel.SteerSign
                    : 0f;
                wheel.SteerAngle = steerAngle;
                if (wheel.Steerable)
                {
                    _lastSteerAngle = steerAngle;
                }

                wheel.Pivot.localRotation = Quaternion.AngleAxis(steerAngle, wheel.SteerAxis)
                                            * Quaternion.AngleAxis(wheel.SpinAngle, wheel.SpinAxis);
            }
        }
    }
}
