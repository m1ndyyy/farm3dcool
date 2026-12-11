using System;
using System.Collections.Generic;
using Farm3D.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Vehicles
{
    /// <summary>
    /// The unloading pipe of the combine. The yellow pipe is part of the FBX
    /// body, so it is cut out of the shared mesh at startup and animated on its
    /// own: it hides inside the grain tank while harvesting, slides out of the
    /// left flank when the tank is emptied, pours a visible stream of grain and
    /// then slides back into the hull. The transfer itself stays instant (the
    /// player should not wait for liters), the animation only sells the action.
    /// </summary>
    public sealed class GrainAuger : MonoBehaviour
    {
        private const float SlideSeconds = 0.5f;
        private const float StreamSeconds = 1.2f;
        private const int StreamCubes = 16;
        private const float RestInset = 0.45f;
        private const float MaxExtension = 2.35f;
        private const float PipeRadius = 0.14f;

        private enum Phase
        {
            Stowed,
            Extending,
            Pouring,
            Retracting
        }

        private Transform _pivot;
        private Transform _spout;
        private GameObject _pipeVisual;
        private Material _tubeMaterial;
        private Material _grainMaterial;
        private GameObject[] _cubes;
        private Mesh _cubeMesh;
        private Mesh _bodyMesh;
        private Mesh _pipeMesh;

        private Vector3 _pipeCenter;
        private float _pipeHalfLength = 1.1f;
        private float _outwardSign = -1f;
        private float _restOffset;
        private float _extensionTarget = 2f;

        private Phase _phase = Phase.Stowed;
        private float _extend01;
        private float _pourTime;
        private float _streamPhase;
        private Vector3 _streamTarget;

        /// <summary>True once the pipe is fully out of the hull.</summary>
        public bool IsDeployed => _phase == Phase.Pouring;

        /// <summary>True while grain is visibly falling from the spout.</summary>
        public bool Streaming => _phase == Phase.Pouring && _pourTime > 0f;

        /// <summary>True when the pipe is fully retracted into the hull.</summary>
        public bool IsHidden => _phase == Phase.Stowed && _extend01 <= 0.001f;

        /// <summary>0 while hidden, 1 when the pipe is fully extended.</summary>
        public float SlideProgress => _extend01;

        /// <summary>0 while hidden, 1 when the pipe is fully extended.</summary>
        public float DeployProgress => _extend01;

        public int StreamParticleCount
        {
            get
            {
                if (!Streaming || _cubes == null)
                {
                    return 0;
                }

                return Mathf.Clamp(
                    Mathf.RoundToInt(_extend01 * StreamCubes),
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
            _grainMaterial = CreateMaterial("Auger Grain", new Color(0.92f, 0.80f, 0.36f));

            if (!TryExtractPipe(visual))
            {
                BuildFallbackPipe(visual);
            }

            BuildStream();
            ApplyPose();
            if (_pipeVisual != null)
            {
                _pipeVisual.SetActive(false);
            }
        }

        /// <summary>
        /// Cuts the long yellow pipe out of the combine body mesh. The body is
        /// one FBX mesh with several material slots, so the pipe is found as a
        /// long, thin connected group inside the yellow submesh. Its triangles
        /// move to a separate object and are removed from the body, otherwise a
        /// static copy would stay visible next to the animated one.
        /// </summary>
        private bool TryExtractPipe(GameObject visual)
        {
            if (visual == null)
            {
                return false;
            }

            MeshFilter filter = visual.GetComponentInChildren<MeshFilter>();
            MeshRenderer renderer = filter != null ? filter.GetComponent<MeshRenderer>() : null;
            Mesh source = filter != null ? filter.sharedMesh : null;
            if (source == null || renderer == null || !source.isReadable)
            {
                Debug.LogWarning("Farm3D: combine mesh is not readable; unloading pipe falls back to a cylinder.");
                return false;
            }

            Material[] materials = renderer.sharedMaterials;
            int yellow = -1;
            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null)
                {
                    continue;
                }

                if (material.name.IndexOf("Yellow", StringComparison.OrdinalIgnoreCase) >= 0
                    || IsYellow(material))
                {
                    yellow = i;
                    break;
                }
            }

            if (yellow < 0)
            {
                return false;
            }

            Bounds bodyBounds = MeasureLocalBounds(visual);
            Vector3[] meshVertices = source.vertices;
            var vertices = new Vector3[meshVertices.Length];
            Matrix4x4 toVehicle = transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = toVehicle.MultiplyPoint3x4(meshVertices[i]);
            }

            int[] triangles = source.GetTriangles(yellow);
            if (triangles.Length < 36)
            {
                return false;
            }

            // FBX splits vertices along hard edges, so connectivity has to be
            // built by shared position instead of by vertex index.
            var parent = new int[vertices.Length];
            for (int i = 0; i < parent.Length; i++)
            {
                parent[i] = i;
            }

            var map = new Dictionary<long, int>();
            var representative = new int[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                long key = PositionKey(vertices[i]);
                if (!map.TryGetValue(key, out int rep))
                {
                    rep = i;
                    map[key] = i;
                }

                representative[i] = rep;
            }

            for (int t = 0; t < triangles.Length; t += 3)
            {
                Union(parent, representative[triangles[t]], representative[triangles[t + 1]]);
                Union(parent, representative[triangles[t]], representative[triangles[t + 2]]);
            }

            var groups = new Dictionary<int, List<int>>();
            for (int t = 0; t < triangles.Length; t += 3)
            {
                int root = Find(parent, representative[triangles[t]]);
                if (!groups.TryGetValue(root, out List<int> group))
                {
                    group = new List<int>();
                    groups[root] = group;
                }

                group.Add(triangles[t]);
                group.Add(triangles[t + 1]);
                group.Add(triangles[t + 2]);
            }

            List<int> pipeTriangles = null;
            Bounds pipeBounds = default;
            float bestScore = 0f;
            foreach (KeyValuePair<int, List<int>> pair in groups)
            {
                var bounds = new Bounds(vertices[pair.Value[0]], Vector3.zero);
                for (int i = 0; i < pair.Value.Count; i++)
                {
                    bounds.Encapsulate(vertices[pair.Value[i]]);
                }

                // The unloading pipe is the only yellow part that is long and
                // thin along X and sits high on the machine.
                float score = bounds.size.x
                              / Mathf.Max(0.01f, Mathf.Max(bounds.size.y, bounds.size.z));
                bool candidate = bounds.size.x > 1.6f
                                 && bounds.size.y < 0.6f
                                 && bounds.size.z < 0.6f
                                 && bounds.center.y > 1.2f;
                if (candidate && score > bestScore)
                {
                    bestScore = score;
                    pipeTriangles = pair.Value;
                    pipeBounds = bounds;
                }
            }

            if (pipeTriangles == null)
            {
                Debug.LogWarning("Farm3D: yellow unloading pipe not found in the combine mesh.");
                return false;
            }

            _pipeCenter = pipeBounds.center;
            _pipeHalfLength = pipeBounds.size.x * 0.5f;
            _outwardSign = _pipeCenter.x < bodyBounds.center.x ? -1f : 1f;
            _restOffset = -_outwardSign * RestInset;

            // The dark end cap belongs to another material slot. Take every
            // triangle around the outer tip as well, otherwise the cap stays
            // glued to the hull while the yellow pipe slides away.
            Vector3 outerEnd = _pipeCenter
                               + Vector3.right * (_outwardSign * _pipeHalfLength);
            int capSubmesh = -1;
            var capTriangles = new List<int>();
            for (int sub = 0; sub < source.subMeshCount && capSubmesh < 0; sub++)
            {
                if (sub == yellow)
                {
                    continue;
                }

                int[] subTriangles = source.GetTriangles(sub);
                var found = new List<int>();
                for (int t = 0; t < subTriangles.Length; t += 3)
                {
                    Vector3 centroid = (vertices[subTriangles[t]]
                                        + vertices[subTriangles[t + 1]]
                                        + vertices[subTriangles[t + 2]]) / 3f;
                    if (Vector3.Distance(centroid, outerEnd) < 0.42f)
                    {
                        found.Add(subTriangles[t]);
                        found.Add(subTriangles[t + 1]);
                        found.Add(subTriangles[t + 2]);
                    }
                }

                if (found.Count >= 3)
                {
                    capSubmesh = sub;
                    capTriangles = found;
                }
            }

            var pipeVertexIndices = new HashSet<int>(pipeTriangles);
            var pipeVertices = new List<Vector3>();
            var remap = new Dictionary<int, int>();
            var pipeIndices = new int[pipeTriangles.Count];
            for (int i = 0; i < pipeTriangles.Count; i++)
            {
                int index = pipeTriangles[i];
                if (!remap.TryGetValue(index, out int local))
                {
                    local = pipeVertices.Count;
                    remap[index] = local;
                    pipeVertices.Add(vertices[index] - _pipeCenter);
                }

                pipeIndices[i] = local;
            }

            var capIndices = new List<int>(capTriangles.Count);
            for (int i = 0; i < capTriangles.Count; i++)
            {
                int index = capTriangles[i];
                if (!remap.TryGetValue(index, out int local))
                {
                    local = pipeVertices.Count;
                    remap[index] = local;
                    pipeVertices.Add(vertices[index] - _pipeCenter);
                }

                capIndices.Add(local);
            }

            _pipeMesh = new Mesh { name = "Unloading Pipe" };
            _pipeMesh.SetVertices(pipeVertices);
            _pipeMesh.subMeshCount = capSubmesh >= 0 ? 2 : 1;
            _pipeMesh.SetTriangles(pipeIndices, 0);
            if (capSubmesh >= 0)
            {
                _pipeMesh.SetTriangles(capIndices, 1);
            }

            _pipeMesh.RecalculateNormals();
            _pipeMesh.RecalculateBounds();

            // Remove the pipe triangles from the yellow slot of the body copy.
            Mesh body = UnityEngine.Object.Instantiate(source);
            body.name = source.name + " Without Auger";
            var kept = new List<int>(triangles.Length);
            for (int t = 0; t < triangles.Length; t += 3)
            {
                if (!pipeVertexIndices.Contains(triangles[t])
                    && !pipeVertexIndices.Contains(triangles[t + 1])
                    && !pipeVertexIndices.Contains(triangles[t + 2]))
                {
                    kept.Add(triangles[t]);
                    kept.Add(triangles[t + 1]);
                    kept.Add(triangles[t + 2]);
                }
            }

            body.SetTriangles(kept, yellow);

            if (capSubmesh >= 0)
            {
                var capVertexIndices = new HashSet<int>(capTriangles);
                int[] capSourceTriangles = source.GetTriangles(capSubmesh);
                var keptCap = new List<int>(capSourceTriangles.Length);
                for (int t = 0; t < capSourceTriangles.Length; t += 3)
                {
                    if (!capVertexIndices.Contains(capSourceTriangles[t])
                        && !capVertexIndices.Contains(capSourceTriangles[t + 1])
                        && !capVertexIndices.Contains(capSourceTriangles[t + 2]))
                    {
                        keptCap.Add(capSourceTriangles[t]);
                        keptCap.Add(capSourceTriangles[t + 1]);
                        keptCap.Add(capSourceTriangles[t + 2]);
                    }
                }

                body.SetTriangles(keptCap, capSubmesh);
            }

            body.RecalculateBounds();
            filter.sharedMesh = body;
            _bodyMesh = body;

            var pivotGo = new GameObject("Unloading Pipe Pivot");
            _pivot = pivotGo.transform;
            _pivot.SetParent(transform, false);

            var pipeGo = new GameObject("Unloading Pipe");
            _pipeVisual = pipeGo;
            pipeGo.transform.SetParent(_pivot, false);
            var pipeFilter = pipeGo.AddComponent<MeshFilter>();
            pipeFilter.sharedMesh = _pipeMesh;
            var pipeRenderer = pipeGo.AddComponent<MeshRenderer>();
            pipeRenderer.sharedMaterials = capSubmesh >= 0
                ? new[] { materials[yellow], materials[capSubmesh] }
                : new[] { materials[yellow] };
            pipeRenderer.shadowCastingMode = ShadowCastingMode.Off;
            pipeRenderer.receiveShadows = false;

            _spout = new GameObject("Unloading Pipe Spout").transform;
            _spout.SetParent(_pivot, false);
            _spout.localPosition = new Vector3(
                _outwardSign * _pipeHalfLength,
                -0.18f,
                0f);

            return true;
        }

        /// <summary>Fallback for a model without a separate yellow pipe.</summary>
        private void BuildFallbackPipe(GameObject visual)
        {
            Bounds bounds = MeasureLocalBounds(visual);
            _pipeCenter = new Vector3(
                bounds.center.x - bounds.size.x * 0.20f,
                bounds.center.y + bounds.size.y * 0.27f,
                bounds.center.z - bounds.size.z * 0.10f);
            _pipeHalfLength = 1.1f;
            _outwardSign = -1f;
            _restOffset = RestInset;

            _tubeMaterial = CreateMaterial("Auger Tube", new Color(0.82f, 0.68f, 0.28f));
            _pipeMesh = LowPolyMesh.CreateCylinder(PipeRadius, _pipeHalfLength * 2f, 8);

            var pivotGo = new GameObject("Unloading Pipe Pivot");
            _pivot = pivotGo.transform;
            _pivot.SetParent(transform, false);

            var pipeGo = new GameObject("Unloading Pipe");
            _pipeVisual = pipeGo;
            pipeGo.transform.SetParent(_pivot, false);
            pipeGo.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            var pipeFilter = pipeGo.AddComponent<MeshFilter>();
            pipeFilter.sharedMesh = _pipeMesh;
            var pipeRenderer = pipeGo.AddComponent<MeshRenderer>();
            pipeRenderer.sharedMaterial = _tubeMaterial;
            pipeRenderer.shadowCastingMode = ShadowCastingMode.Off;
            pipeRenderer.receiveShadows = false;

            _spout = new GameObject("Unloading Pipe Spout").transform;
            _spout.SetParent(_pivot, false);
            _spout.localPosition = new Vector3(_outwardSign * _pipeHalfLength, -0.18f, 0f);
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

        /// <summary>
        /// Slides the pipe out towards a world position and starts the grain
        /// stream. Called by CombineHarvester when the tank is emptied.
        /// </summary>
        public void BeginUnload(Vector3 worldTarget, float liters)
        {
            if (liters <= 0.01f)
            {
                return;
            }

            _streamTarget = worldTarget;

            // Extend only as far as the trailer: the pipe's outer tip should
            // stop above the bed instead of shooting past it.
            Vector3 localTarget = transform.InverseTransformPoint(worldTarget);
            float restOuterX = _pipeCenter.x + _restOffset + _outwardSign * _pipeHalfLength;
            float wanted = (localTarget.x - restOuterX) / _outwardSign;
            _extensionTarget = Mathf.Clamp(wanted, 0.5f, MaxExtension);

            if (_phase == Phase.Pouring)
            {
                _pourTime = StreamSeconds;
                _streamPhase = 0f;
                return;
            }

            if (_phase == Phase.Extending)
            {
                return;
            }

            _phase = Phase.Extending;
            _pourTime = 0f;
            _streamPhase = 0f;
            if (_pipeVisual != null)
            {
                _pipeVisual.SetActive(true);
            }
        }

        /// <summary>Retracts the pipe back into the hull.</summary>
        public void Fold()
        {
            _pourTime = 0f;
            if (_phase != Phase.Stowed)
            {
                _phase = Phase.Retracting;
            }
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

            switch (_phase)
            {
                case Phase.Stowed:
                    _extend01 = 0f;
                    _pourTime = 0f;
                    break;

                case Phase.Extending:
                    _extend01 = Mathf.MoveTowards(_extend01, 1f, step / SlideSeconds);
                    if (_extend01 >= 1f)
                    {
                        _extend01 = 1f;
                        _phase = Phase.Pouring;
                        _pourTime = StreamSeconds;
                        _streamPhase = 0f;
                    }

                    break;

                case Phase.Pouring:
                    _extend01 = 1f;
                    _pourTime -= step;
                    if (_pourTime <= 0f)
                    {
                        _pourTime = 0f;
                        HideDrops();
                        _phase = Phase.Retracting;
                    }

                    break;

                case Phase.Retracting:
                    _extend01 = Mathf.MoveTowards(_extend01, 0f, step / SlideSeconds);
                    if (_extend01 <= 0f)
                    {
                        _extend01 = 0f;
                        _phase = Phase.Stowed;
                    }

                    break;
            }

            ApplyPose();
            if (_pipeVisual != null)
            {
                bool visible = _phase != Phase.Stowed;
                if (_pipeVisual.activeSelf != visible)
                {
                    _pipeVisual.SetActive(visible);
                }
            }

            _streamPhase += step * 1.7f;
            UpdateStream();
        }

        private void ApplyPose()
        {
            if (_pivot == null)
            {
                return;
            }

            float distance = _extensionTarget * _extend01;
            _pivot.localPosition = _pipeCenter
                                   + Vector3.right * (_restOffset + _outwardSign * distance);
            _pivot.localRotation = Quaternion.identity;
        }

        private void UpdateStream()
        {
            if (_cubes == null)
            {
                return;
            }

            if (!Streaming)
            {
                HideDrops();
                return;
            }

            Vector3 start = _spout != null ? _spout.position : transform.position;
            Vector3 end = new Vector3(_streamTarget.x, 0.6f, start.z);
            int visible = Mathf.Clamp(
                Mathf.RoundToInt(_extend01 * StreamCubes),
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

        private static bool IsYellow(Material material)
        {
            if (!material.HasProperty("_Color"))
            {
                return false;
            }

            Color color = material.color;
            return color.r > 0.55f
                   && color.g > 0.45f
                   && color.b < 0.50f
                   && color.r + color.g > 1.20f;
        }

        private static long PositionKey(Vector3 position)
        {
            return ((long)Mathf.RoundToInt(position.x * 1000f) & 0x1FFFFF) << 42
                   | ((long)Mathf.RoundToInt(position.y * 1000f) & 0x1FFFFF) << 21
                   | ((long)Mathf.RoundToInt(position.z * 1000f) & 0x1FFFFF);
        }

        private static int Find(int[] parent, int index)
        {
            while (parent[index] != index)
            {
                parent[index] = parent[parent[index]];
                index = parent[index];
            }

            return index;
        }

        private static void Union(int[] parent, int a, int b)
        {
            int rootA = Find(parent, a);
            int rootB = Find(parent, b);
            if (rootA != rootB)
            {
                parent[rootB] = rootA;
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

        private void OnDestroy()
        {
            RuntimeUtility.Destroy(_tubeMaterial);
            RuntimeUtility.Destroy(_grainMaterial);
            RuntimeUtility.Destroy(_cubeMesh);
            RuntimeUtility.Destroy(_pipeMesh);
            RuntimeUtility.Destroy(_bodyMesh);
        }
    }
}
