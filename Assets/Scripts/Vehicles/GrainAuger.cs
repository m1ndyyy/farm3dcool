using Farm3D.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Vehicles
{
    /// <summary>
    /// The unloading auger of the combine. It rests lengthwise along the left
    /// side of the machine while harvesting and swings out towards the trailer
    /// when the tank is emptied, with a visible stream of grain falling from
    /// the spout into the bed. The transfer itself stays instant (the player
    /// should not wait for liters), the animation only sells the action.
    /// </summary>
    public sealed class GrainAuger : MonoBehaviour
    {
        // The tube points to local -Z (towards the rear) when folded, which
        // keeps it parallel to the left flank instead of crossing the body.
        private const float FoldedYaw = 90f;
        private const float DeployDegreesPerSecond = 95f;
        private const float StreamSeconds = 1.5f;
        private const float StreamStartsAt = 0.7f;
        private const int StreamCubes = 16;
        private const float TubeRadius = 0.13f;

        private Transform _pivot;
        private Transform _spout;
        private Material _tubeMaterial;
        private Material _grainMaterial;
        private GameObject[] _cubes;
        private Mesh _cubeMesh;
        private float _tubeLength = 2.8f;

        private float _targetYaw = FoldedYaw;
        private float _currentYaw = FoldedYaw;
        private float _unloadYaw = FoldedYaw;
        private float _deploy01;
        private float _streamTime;
        private float _streamPhase;
        private Vector3 _streamTarget;

        /// <summary>True once the tube has fully swung out.</summary>
        public bool IsDeployed => _deploy01 > 0.97f;

        /// <summary>True while grain is visibly falling from the spout.</summary>
        public bool Streaming => _streamTime > 0f && _deploy01 >= StreamStartsAt;

        /// <summary>0 while stowed, 1 when the tube points at the trailer.</summary>
        public float DeployProgress => _deploy01;

        /// <summary>Local yaw of the tube, in degrees (0 is local +X).</summary>
        public float CurrentYaw => _currentYaw;

        /// <summary>The stowed yaw used as the reference position.</summary>
        public float StowedYaw => FoldedYaw;

        public int StreamParticleCount
        {
            get
            {
                if (!Streaming || _cubes == null)
                {
                    return 0;
                }

                return Mathf.Clamp(
                    Mathf.RoundToInt(_deploy01 * StreamCubes),
                    0,
                    StreamCubes);
            }
        }

        public static GrainAuger Attach(VehicleController vehicle, GameObject visual)
        {
            if (vehicle == null)
            {
                return null;
            }

            var auger = vehicle.gameObject.AddComponent<GrainAuger>();
            auger.Build(visual);
            return auger;
        }

        private void Build(GameObject visual)
        {
            // Renderer.bounds is a world-space AABB. The vehicle may already be
            // turned to its spawn yaw when the auger is built, so fold the
            // corners back into vehicle space first: otherwise a 90-degree bay
            // yaw would swap the width and length used for the hinge.
            Bounds bounds = MeasureLocalBounds(visual);
            Vector3 center = bounds.center;
            Vector3 size = bounds.size;

            // Hinge at the top of the left flank, slightly ahead of the rear
            // axle. Folded, the tube runs backwards along the side; deployed,
            // it only has to rotate outwards over the trailer parked 4 m away.
            _tubeLength = Mathf.Clamp(size.x * 0.62f, 2.4f, 3.4f);
            _pivot = new GameObject("Auger Pivot").transform;
            _pivot.SetParent(transform, false);
            _pivot.localPosition = new Vector3(
                center.x - size.x * 0.5f + TubeRadius * 2.6f,
                center.y + size.y * 0.28f,
                center.z + size.z * 0.10f);

            _tubeMaterial = CreateMaterial("Auger Tube", new Color(0.82f, 0.68f, 0.28f));
            _grainMaterial = CreateMaterial("Auger Grain", new Color(0.92f, 0.80f, 0.36f));

            // A short vertical neck connects the tube to the grain tank.
            GameObject neck = CreateCylinder("Auger Hinge", TubeRadius * 1.15f, 0.5f);
            neck.transform.SetParent(_pivot, false);
            neck.transform.localPosition = new Vector3(0f, -0.2f, 0f);
            SetMaterial(neck, _tubeMaterial);

            // Tube: a long thin cylinder lying along +X of the pivot.
            GameObject tube = CreateCylinder("Auger Tube", TubeRadius, _tubeLength);
            tube.transform.SetParent(_pivot, false);
            tube.transform.localPosition = new Vector3(_tubeLength * 0.5f, 0f, 0f);
            tube.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            SetMaterial(tube, _tubeMaterial);

            // A short elbow at the far end pointing down: the spout.
            GameObject elbow = CreateCylinder("Auger Spout", TubeRadius * 0.85f, 0.42f);
            elbow.transform.SetParent(_pivot, false);
            elbow.transform.localPosition = new Vector3(_tubeLength, -0.16f, 0f);
            SetMaterial(elbow, _tubeMaterial);

            _spout = new GameObject("Auger Spout Point").transform;
            _spout.SetParent(_pivot, false);
            _spout.localPosition = new Vector3(_tubeLength, -0.36f, 0f);

            BuildStream();
            ApplyYaw(_currentYaw);
        }

        private Bounds MeasureLocalBounds(GameObject visual)
        {
            Bounds world = visual != null
                ? ModelLibrary.CalculateBounds(visual)
                : new Bounds(transform.position + Vector3.up * 1.2f, new Vector3(2.4f, 2.4f, 5f));
            Vector3 min = world.min;
            Vector3 max = world.max;
            var local = new Bounds(transform.InverseTransformPoint(world.center), Vector3.zero);

            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = new Vector3(
                    (i & 1) == 0 ? min.x : max.x,
                    (i & 2) == 0 ? min.y : max.y,
                    (i & 4) == 0 ? min.z : max.z);
                local.Encapsulate(transform.InverseTransformPoint(corner));
            }

            return local;
        }

        private void BuildStream()
        {
            _cubeMesh = LowPolyMesh.CreateCylinder(0.055f, 0.11f, 4);
            _cubes = new GameObject[StreamCubes];

            for (int i = 0; i < _cubes.Length; i++)
            {
                var cube = new GameObject("Grain Drop " + i);
                cube.transform.SetParent(transform, false);
                var filter = cube.AddComponent<MeshFilter>();
                filter.sharedMesh = _cubeMesh;
                var renderer = cube.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = _grainMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                cube.SetActive(false);
                _cubes[i] = cube;
            }
        }

        private static Material CreateMaterial(string name, Color color)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            var material = new Material(shader)
            {
                name = name,
                color = color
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

        private static GameObject CreateCylinder(string name, float radius, float height)
        {
            var go = new GameObject(name);
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = LowPolyMesh.CreateCylinder(radius, height, 8);
            go.AddComponent<MeshRenderer>();
            return go;
        }

        private static void SetMaterial(GameObject go, Material material)
        {
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        /// <summary>
        /// Swings the auger out towards a world position and starts the grain
        /// stream. Called by CombineHarvester when the tank is emptied.
        /// </summary>
        public void BeginUnload(Vector3 worldTarget, float liters)
        {
            if (liters <= 0.01f)
            {
                return;
            }

            _streamTarget = worldTarget;

            // The tube points along +X of the pivot, so the yaw is the angle
            // between the machine's right axis and the target, with Unity's
            // clockwise-positive rotation around Y. DeltaAngle folds the
            // result into the shortest way around the flank.
            Vector3 local = transform.InverseTransformPoint(worldTarget) - _pivot.localPosition;
            float yaw = Mathf.Atan2(-local.z, local.x) * Mathf.Rad2Deg;
            yaw = _currentYaw + Mathf.DeltaAngle(_currentYaw, yaw);

            _targetYaw = yaw;
            _unloadYaw = yaw;
            _streamTime = StreamSeconds;
            _streamPhase = 0f;
        }

        /// <summary>Folds the auger back to the transport position.</summary>
        public void Fold()
        {
            _targetYaw = FoldedYaw;
            _streamTime = 0f;
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>
        /// Split out of Update so batchmode snapshots and the smoke test can
        /// advance the animation without frames.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (_pivot == null)
            {
                return;
            }

            float step = deltaTime > 0f ? deltaTime : 0.016f;

            _currentYaw = Mathf.MoveTowardsAngle(
                _currentYaw,
                _targetYaw,
                DeployDegreesPerSecond * step);
            ApplyYaw(_currentYaw);

            // Deployment reads from the physical angle: a fold lowers the
            // progress immediately, and the grain stream only starts once the
            // tube is mostly over the trailer.
            float span = Mathf.Abs(Mathf.DeltaAngle(FoldedYaw, _unloadYaw));
            _deploy01 = span > 1f
                ? Mathf.Clamp01(
                    Mathf.Abs(Mathf.DeltaAngle(FoldedYaw, _currentYaw)) / span)
                : 0f;

            _streamPhase += step * 1.7f;
            UpdateStream(step);
        }

        private void ApplyYaw(float yaw)
        {
            if (_pivot != null)
            {
                _pivot.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }

        private void UpdateStream(float deltaTime)
        {
            if (_cubes == null)
            {
                return;
            }

            if (_streamTime > 0f && _deploy01 >= StreamStartsAt)
            {
                _streamTime -= deltaTime;
            }

            if (_streamTime <= 0f)
            {
                _streamTime = 0f;
                HideDrops();
                if (Mathf.Abs(Mathf.DeltaAngle(_targetYaw, FoldedYaw)) > 0.5f)
                {
                    Fold();
                }

                return;
            }

            if (_deploy01 < StreamStartsAt)
            {
                HideDrops();
                return;
            }

            Vector3 start = _spout != null ? _spout.position : transform.position;
            Vector3 end = new Vector3(_streamTarget.x, 0.6f, _streamTarget.z);
            int visible = Mathf.Clamp(
                Mathf.RoundToInt(_deploy01 * StreamCubes),
                0,
                _cubes.Length);

            for (int i = 0; i < _cubes.Length; i++)
            {
                GameObject cube = _cubes[i];
                if (i >= visible)
                {
                    if (cube.activeSelf)
                    {
                        cube.SetActive(false);
                    }

                    continue;
                }

                if (!cube.activeSelf)
                {
                    cube.SetActive(true);
                }

                // Each drop runs the same fall with its own phase offset, so
                // the stream reads as a continuous pour instead of one blob.
                float phase = Mathf.Repeat(
                    _streamPhase + i / (float)_cubes.Length,
                    1f);
                Vector3 position = Vector3.Lerp(start, end, phase);
                position.y -= Mathf.Sin(phase * Mathf.PI) * 0.25f;
                cube.transform.position = position;
                cube.transform.localScale = Vector3.one * (0.7f + phase * 0.5f);
            }
        }

        private void HideDrops()
        {
            for (int i = 0; i < _cubes.Length; i++)
            {
                if (_cubes[i].activeSelf)
                {
                    _cubes[i].SetActive(false);
                }
            }
        }

        /// <summary>Spout position, used by the smoke test and snapshots.</summary>
        public bool TryGetSpout(out Vector3 worldPosition)
        {
            worldPosition = Vector3.zero;
            if (_spout == null)
            {
                return false;
            }

            worldPosition = _spout.position;
            return true;
        }

        private void OnDestroy()
        {
            RuntimeUtility.Destroy(_tubeMaterial);
            RuntimeUtility.Destroy(_grainMaterial);
            RuntimeUtility.Destroy(_cubeMesh);
        }
    }
}
