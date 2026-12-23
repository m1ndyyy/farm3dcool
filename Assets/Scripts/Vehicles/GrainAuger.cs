using System;
using System.Collections.Generic;
using Farm3D.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Vehicles
{
    /// <summary>
    /// The unloading pipe of the combine. The FBX has only a thin yellow rail
    /// where the auger belongs, so that placeholder is cut out of the body
    /// mesh at startup and replaced with one visible low-poly tube mounted on
    /// the front-left lip of the grain tank behind the cab. At rest it lies
    /// back along the left edge of the tank; unloading swings it 90 degrees
    /// sideways to the left, pours a visible stream and folds it again. The
    /// transfer itself stays instant (the player should not wait for liters),
    /// the animation only sells it.
    /// </summary>
    public sealed class GrainAuger : MonoBehaviour
    {
        private const float SwingSeconds = 0.65f;
        private const float StreamSeconds = 1.2f;
        private const int StreamCubes = 16;
        private const float SwingDegrees = 90f;
        private const float PipeRadius = 0.16f;
        private const float PipeLength = 2.25f;
        private const int PipeSegments = 10;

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
        private Material _capMaterial;
        private Material _grainMaterial;
        private GameObject[] _cubes;
        private Mesh _cubeMesh;
        private Mesh _pipeMesh;
        private Mesh _capMesh;
        private Mesh _hingeMesh;
        private Mesh _bodyMesh;

        private Vector3 _pivotRestPosition;
        private float _outwardSign = -1f;

        private Phase _phase = Phase.Stowed;
        private float _swing01;
        private float _swingAngle;
        private float _foldedYaw;
        private float _swingTargetAngle;
        private float _pourTime;
        private float _streamPhase;
        private Vector3 _streamTarget;

        /// <summary>True once the pipe is fully out of the hull.</summary>
        public bool IsDeployed => _phase == Phase.Pouring;

        /// <summary>True while grain is visibly falling from the spout.</summary>
        public bool Streaming => _phase == Phase.Pouring && _pourTime > 0f;

        /// <summary>True when the pipe is folded back onto the hull.</summary>
        public bool IsHidden => _phase == Phase.Stowed && _swing01 <= 0.001f;

        /// <summary>0 while folded, 1 when the pipe has swung out.</summary>
        public float SlideProgress => _swing01;

        /// <summary>0 while folded, 1 when the pipe has swung out.</summary>
        public float DeployProgress => _swing01;

        /// <summary>Current yaw of the pipe around its root, in degrees.</summary>
        public float SwingAngle => _swingAngle;

        /// <summary>True while the pipe model is visible on the combine.</summary>
        public bool PipeVisible =>
            _pipeVisual != null && _pipeVisual.activeInHierarchy;

        public int StreamParticleCount
        {
            get
            {
                if (!Streaming || _cubes == null)
                {
                    return 0;
                }

                return Mathf.Clamp(
                    Mathf.RoundToInt(_swing01 * StreamCubes),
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
            _tubeMaterial = CreateMaterial("Auger Tube", new Color(0.82f, 0.84f, 0.86f));
            _capMaterial = CreateMaterial("Auger Cap", new Color(0.24f, 0.25f, 0.26f));
            _grainMaterial = CreateMaterial("Auger Grain", new Color(0.92f, 0.80f, 0.36f));

            _outwardSign = -1f;

            // The FBX carries a static yellow rail across the grain tank. It
            // reads as a second, crooked auger next to the animated tube, so
            // remove its triangles from the body copy before mounting ours.
            RemoveModelAugerRail(visual);

            // The grain tank lip is at local (-1.15, 2.46) behind the cab. The
            // tube rests on it with just over half of its width overhanging the
            // left edge, like the folded auger in the reference photo.
            _pivotRestPosition = new Vector3(-1.15f, 2.615f, -0.55f);
            _foldedYaw = SwingDegrees * _outwardSign;
            _swingTargetAngle = _foldedYaw;

            BuildPipe();
            BuildStream();
            DarkenHeaderReel();
            ApplyPose();
        }

        /// <summary>
        /// Cuts the FBX placeholder tube out of the combine body mesh. The body
        /// is one mesh with several material slots: the yellow rail is found as
        /// the long, thin connected group along X high above the tank, and its
        /// dark end cap is removed by proximity to the outer tip. Only a copy
        /// of the mesh is edited, so the imported asset stays untouched.
        /// </summary>
        private void RemoveModelAugerRail(GameObject visual)
        {
            if (visual == null)
            {
                return;
            }

            MeshFilter filter = visual.GetComponentInChildren<MeshFilter>();
            MeshRenderer renderer = filter != null ? filter.GetComponent<MeshRenderer>() : null;
            Mesh source = filter != null ? filter.sharedMesh : null;
            if (source == null || renderer == null || !source.isReadable)
            {
                return;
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

                // The FBX slot retains its original name after tinting. Both
                // Paint Green and Paint Yellow can have the same display colour.
                if (material.name.StartsWith("Paint Yellow", StringComparison.OrdinalIgnoreCase))
                {
                    yellow = i;
                    break;
                }
            }

            if (yellow < 0)
            {
                return;
            }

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
                return;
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

            List<int> railTriangles = null;
            Bounds railBounds = default;
            float bestScore = 0f;
            foreach (KeyValuePair<int, List<int>> pair in groups)
            {
                var bounds = new Bounds(vertices[pair.Value[0]], Vector3.zero);
                for (int i = 0; i < pair.Value.Count; i++)
                {
                    bounds.Encapsulate(vertices[pair.Value[i]]);
                }

                float score = bounds.size.x
                              / Mathf.Max(0.01f, Mathf.Max(bounds.size.y, bounds.size.z));
                bool candidate = bounds.size.x > 1.6f
                                 && bounds.size.y < 0.6f
                                 && bounds.size.z < 0.6f
                                 && bounds.center.y > 1.2f;
                if (candidate && score > bestScore)
                {
                    bestScore = score;
                    railTriangles = pair.Value;
                    railBounds = bounds;
                }
            }

            if (railTriangles == null)
            {
                return;
            }

            Mesh body = UnityEngine.Object.Instantiate(source);
            body.name = source.name + " Without Auger";
            var railVertexIndices = new HashSet<int>(railTriangles);
            var kept = new List<int>(triangles.Length);
            for (int t = 0; t < triangles.Length; t += 3)
            {
                if (!railVertexIndices.Contains(triangles[t])
                    && !railVertexIndices.Contains(triangles[t + 1])
                    && !railVertexIndices.Contains(triangles[t + 2]))
                {
                    kept.Add(triangles[t]);
                    kept.Add(triangles[t + 1]);
                    kept.Add(triangles[t + 2]);
                }
            }

            body.SetTriangles(kept, yellow);

            // The dark end cap sits in another material slot; drop every
            // triangle around the outer tip of the rail as well.
            Vector3 outerEnd = railBounds.center + Vector3.right * (railBounds.extents.x * _outwardSign);
            const float capRadius = 0.42f;
            for (int sub = 0; sub < body.subMeshCount; sub++)
            {
                if (sub == yellow)
                {
                    continue;
                }

                int[] subTriangles = source.GetTriangles(sub);
                var keptSub = new List<int>(subTriangles.Length);
                bool changed = false;
                for (int t = 0; t < subTriangles.Length; t += 3)
                {
                    Vector3 centroid = (vertices[subTriangles[t]]
                                        + vertices[subTriangles[t + 1]]
                                        + vertices[subTriangles[t + 2]]) / 3f;
                    if (Vector3.Distance(centroid, outerEnd) < capRadius)
                    {
                        changed = true;
                        continue;
                    }

                    keptSub.Add(subTriangles[t]);
                    keptSub.Add(subTriangles[t + 1]);
                    keptSub.Add(subTriangles[t + 2]);
                }

                if (changed)
                {
                    body.SetTriangles(keptSub, sub);
                }
            }

            body.RecalculateBounds();
            filter.sharedMesh = body;
            _bodyMesh = body;
            Debug.Log("Farm3D: removed combine model auger rail"
                      + " center=" + railBounds.center.ToString("0.00")
                      + " size=" + railBounds.size.ToString("0.00")
                      + " kept=" + kept.Count + "/" + triangles.Length);
        }

        /// <summary>
        /// Builds the visible unloading tube: a light grey cylinder with a dark
        /// nozzle cap and a hinge sleeve at the tank lip. The mesh is modelled
        /// along local X with its inner end at the pivot so a yaw of -90 degrees
        /// lays it back along the tank.
        /// </summary>
        private void BuildPipe()
        {
            _pipeMesh = LowPolyMesh.CreateCylinder(PipeRadius, PipeLength, PipeSegments);
            _capMesh = LowPolyMesh.CreateCylinder(PipeRadius * 1.04f, 0.12f, PipeSegments);
            _hingeMesh = LowPolyMesh.CreateCylinder(PipeRadius * 1.3f, 0.26f, PipeSegments);

            // The swivel needs a fixed support even when the pipe swings out.
            var mount = new GameObject("Auger Mount");
            mount.transform.SetParent(transform, false);
            mount.transform.localPosition = _pivotRestPosition - Vector3.up * .39f;
            mount.transform.localScale = new Vector3(.86f, 3f, .86f);
            mount.AddComponent<MeshFilter>().sharedMesh = _hingeMesh;
            mount.AddComponent<MeshRenderer>().sharedMaterial = _capMaterial;

            var pivotGo = new GameObject("Unloading Pipe Pivot");
            _pivot = pivotGo.transform;
            _pivot.SetParent(transform, false);
            _pivot.localPosition = _pivotRestPosition;

            var pipeGo = new GameObject("Unloading Pipe");
            _pipeVisual = pipeGo;
            pipeGo.transform.SetParent(_pivot, false);
            pipeGo.transform.localPosition = new Vector3(
                _outwardSign * PipeLength * 0.5f,
                0f,
                0f);
            pipeGo.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            var pipeFilter = pipeGo.AddComponent<MeshFilter>();
            pipeFilter.sharedMesh = _pipeMesh;
            var pipeRenderer = pipeGo.AddComponent<MeshRenderer>();
            pipeRenderer.sharedMaterial = _tubeMaterial;
            pipeRenderer.shadowCastingMode = ShadowCastingMode.On;
            pipeRenderer.receiveShadows = true;

            var capGo = new GameObject("Unloading Pipe Cap");
            capGo.transform.SetParent(_pivot, false);
            capGo.transform.localPosition = new Vector3(
                _outwardSign * (PipeLength - 0.02f),
                0f,
                0f);
            capGo.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            var capFilter = capGo.AddComponent<MeshFilter>();
            capFilter.sharedMesh = _capMesh;
            var capRenderer = capGo.AddComponent<MeshRenderer>();
            capRenderer.sharedMaterial = _capMaterial;
            capRenderer.shadowCastingMode = ShadowCastingMode.On;
            capRenderer.receiveShadows = true;

            var hingeGo = new GameObject("Unloading Pipe Hinge");
            hingeGo.transform.SetParent(_pivot, false);
            hingeGo.transform.localPosition = new Vector3(-_outwardSign * 0.04f, 0f, 0f);
            hingeGo.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            var hingeFilter = hingeGo.AddComponent<MeshFilter>();
            hingeFilter.sharedMesh = _hingeMesh;
            var hingeRenderer = hingeGo.AddComponent<MeshRenderer>();
            hingeRenderer.sharedMaterial = _capMaterial;
            hingeRenderer.shadowCastingMode = ShadowCastingMode.On;
            hingeRenderer.receiveShadows = true;

            _spout = new GameObject("Unloading Pipe Spout").transform;
            _spout.SetParent(_pivot, false);
            _spout.localPosition = new Vector3(
                _outwardSign * PipeLength,
                -0.18f,
                0f);
        }

        /// <summary>
        /// The header reel shares the light metal material with the auger and
        /// reads as a second floating tube at the front of the machine. Darken
        /// it so the white unloading pipe on the tank is the only tube that
        /// looks like an auger.
        /// </summary>
        private void DarkenHeaderReel()
        {
            Transform header = transform.Find("Combine Header");
            if (header == null)
            {
                return;
            }

            Renderer[] renderers = header.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] materials = renderers[i].materials;
                for (int m = 0; m < materials.Length; m++)
                {
                    if (materials[m] != null
                        && materials[m].name.IndexOf("Metal", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        materials[m].color = new Color(0.30f, 0.31f, 0.32f);
                    }
                }

                renderers[i].materials = materials;
            }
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
        /// Swings the pipe out towards the trailer side and starts the grain
        /// stream. Called by CombineHarvester when the tank is emptied.
        /// </summary>
        public void BeginUnload(Vector3 worldTarget, float liters)
        {
            if (liters <= 0.01f)
            {
                return;
            }

            _streamTarget = worldTarget;

            // The pipe rests back from the hinge along the left edge of the
            // grain tank. Unloading always swings it 90 degrees out to a flank:
            // pick the side the trailer is on, defaulting to the pipe's own
            // side when it sits straight fore or aft so the arm still visibly
            // unfolds.
            Vector3 localTarget = transform.InverseTransformPoint(worldTarget)
                                  - _pivotRestPosition;
            float side = Mathf.Abs(localTarget.x) > 0.2f
                ? Mathf.Sign(localTarget.x)
                : _outwardSign;
            bool sameSide = side == _outwardSign;
            _swingTargetAngle = sameSide ? 0f : 180f;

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
        }

        /// <summary>Folds the pipe back along the hull.</summary>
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
                    _swing01 = 0f;
                    _pourTime = 0f;
                    break;

                case Phase.Extending:
                    _swing01 = Mathf.MoveTowards(_swing01, 1f, step / SwingSeconds);
                    if (_swing01 >= 1f)
                    {
                        _swing01 = 1f;
                        _phase = Phase.Pouring;
                        _pourTime = StreamSeconds;
                        _streamPhase = 0f;
                    }

                    break;

                case Phase.Pouring:
                    _swing01 = 1f;
                    _pourTime -= step;
                    if (_pourTime <= 0f)
                    {
                        _pourTime = 0f;
                        HideDrops();
                        _phase = Phase.Retracting;
                    }

                    break;

                case Phase.Retracting:
                    _swing01 = Mathf.MoveTowards(_swing01, 0f, step / SwingSeconds);
                    if (_swing01 <= 0f)
                    {
                        _swing01 = 0f;
                        _phase = Phase.Stowed;
                    }

                    break;
            }

            ApplyPose();
            _streamPhase += step * 1.7f;
            UpdateStream();
        }

        private void ApplyPose()
        {
            if (_pivot == null)
            {
                return;
            }

            float eased = Mathf.SmoothStep(0f, 1f, _swing01);
            _swingAngle = Mathf.LerpAngle(_foldedYaw, _swingTargetAngle, eased);
            _pivot.localPosition = _pivotRestPosition;
            _pivot.localRotation = Quaternion.Euler(0f, _swingAngle, 0f);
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
            Vector3 end = new Vector3(_streamTarget.x, 0.6f, _streamTarget.z);
            int visible = Mathf.Clamp(
                Mathf.RoundToInt(_swing01 * StreamCubes),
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
            RuntimeUtility.Destroy(_capMaterial);
            RuntimeUtility.Destroy(_grainMaterial);
            RuntimeUtility.Destroy(_cubeMesh);
            RuntimeUtility.Destroy(_pipeMesh);
            RuntimeUtility.Destroy(_capMesh);
            RuntimeUtility.Destroy(_hingeMesh);
            RuntimeUtility.Destroy(_bodyMesh);
        }
    }
}
