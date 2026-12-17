using System;
using System.Collections.Generic;
using Farm3D.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Fields
{
    /// <summary>
    /// Draws the plants growing over sown field cells with GPU instancing.
    /// Instances are grouped by crop, shape/stage and 16x16-cell chunks.
    /// Each chunk caches its matrices and bounds, so drawing allocates nothing
    /// per frame, skips chunks outside the camera frustum, and drops to one
    /// clump per cell when the camera is zoomed far out.
    /// </summary>
    public sealed class CropVisualizer : MonoBehaviour
    {
        private const int MaxBatch = 1023;

        // Growth scale per stage. Stage 0 is a freshly sown sprout, stage 4 is
        // the full height of the plant and matches FieldGrid.GrowthStages.
        private static readonly float[] StageScale = { 0.10f, 0.30f, 0.55f, 0.78f, 1f };

        // Clumps per 2 m cell. A single clump left visible gaps between plants,
        // which is what made the field look empty.
        private const int ClumpsPerCell = 3;

        // Chunks are measured in cells so one chunk never exceeds MaxBatch
        // instances even if the cell size is changed in the config.
        private const int ChunkCells = 16;

        // At or beyond this orthographic size (zoomed out) a chunk switches
        // from three clumps per cell to one. The field is tiny on screen there,
        // so the reduced density is not noticeable but vertex work drops 3x.
        private const float FarLodZoom = 17f;

        private sealed class Chunk
        {
            public Mesh MeshAsset;
            public Material Material;
            public Bounds Bounds;
            public Matrix4x4[] NearMatrices;
            public Matrix4x4[] FarMatrices;
            public int NearCount;
            public int FarCount;
        }

        private sealed class ChunkBuilder
        {
            public Mesh MeshAsset;
            public Material Material;
            public readonly List<Matrix4x4> Near = new List<Matrix4x4>(64);
            public readonly List<Matrix4x4> Far = new List<Matrix4x4>(32);
            public Bounds Bounds;
            public bool HasBounds;
        }

        private readonly struct MaterialKey : IEquatable<MaterialKey>
        {
            private readonly string _cropId;
            private readonly int _stage;

            public MaterialKey(string cropId, int stage)
            {
                _cropId = cropId;
                _stage = stage;
            }

            public bool Equals(MaterialKey other)
            {
                return _stage == other._stage
                       && string.Equals(_cropId, other._cropId, StringComparison.Ordinal);
            }

            public override bool Equals(object obj)
            {
                return obj is MaterialKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    return ((_cropId != null ? _cropId.GetHashCode() : 0) * 397) ^ _stage;
                }
            }
        }

        private readonly struct ChunkKey : IEquatable<ChunkKey>
        {
            private readonly Material _material;
            private readonly Mesh _mesh;
            private readonly int _x;
            private readonly int _z;

            public ChunkKey(Material material, Mesh mesh, int x, int z)
            {
                _material = material;
                _mesh = mesh;
                _x = x;
                _z = z;
            }

            public bool Equals(ChunkKey other)
            {
                return ReferenceEquals(_material, other._material)
                       && ReferenceEquals(_mesh, other._mesh)
                       && _x == other._x
                       && _z == other._z;
            }

            public override bool Equals(object obj)
            {
                return obj is ChunkKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = _material != null ? _material.GetHashCode() : 0;
                    hash = (hash * 397) ^ (_mesh != null ? _mesh.GetHashCode() : 0);
                    hash = (hash * 397) ^ _x;
                    hash = (hash * 397) ^ _z;
                    return hash;
                }
            }
        }

        /// <summary>
        /// Result of evaluating chunks against a camera without submitting any
        /// draw calls. Used by smoke tests and profiling.
        /// </summary>
        public struct VisibilityStats
        {
            public int Chunks;
            public int VisibleChunks;
            public int CulledChunks;
            public int NearChunks;
            public int FarChunks;
            public int DrawCalls;
            public int Instances;
            public bool FarLod;
        }

        private FieldGrid _grid;
        private CropDatabase _crops;
        private bool _dirty;

        private readonly Dictionary<CropShape, Mesh> _meshes = new Dictionary<CropShape, Mesh>();
        private readonly Dictionary<MaterialKey, Material> _materials = new Dictionary<MaterialKey, Material>();
        private readonly Dictionary<ChunkKey, ChunkBuilder> _chunkBuilders = new Dictionary<ChunkKey, ChunkBuilder>();
        private readonly List<ChunkBuilder> _builderList = new List<ChunkBuilder>();
        private readonly List<Chunk> _chunks = new List<Chunk>();
        private readonly Plane[] _planes = new Plane[6];

        /// <summary>Number of plants in the last rebuild; used by the smoke test.</summary>
        public int InstanceCount { get; private set; }

        /// <summary>Number of plants drawn by the far-LOD layout.</summary>
        public int FarInstanceCount { get; private set; }

        /// <summary>Number of sown cells that have something above ground.</summary>
        public int VisibleCells { get; private set; }

        /// <summary>Number of spatial draw chunks built for the current field.</summary>
        public int ChunkCount => _chunks.Count;

        /// <summary>Last draw evaluation; used by smoke tests and profiling.</summary>
        public VisibilityStats LastDraw { get; private set; }

        public static CropVisualizer Create(Transform parent, FieldGrid grid, CropDatabase crops)
        {
            var go = new GameObject("Crop Visuals " + grid.Id);
            go.transform.SetParent(parent, false);

            var visualizer = go.AddComponent<CropVisualizer>();
            visualizer.Initialize(grid, crops);
            return visualizer;
        }

        private void Initialize(FieldGrid grid, CropDatabase crops)
        {
            _grid = grid;
            _crops = crops;

            _grid.Changed += MarkDirty;
            MarkDirty();
        }

        private Mesh GetMesh(CropShape shape)
        {
            if (_meshes.TryGetValue(shape, out Mesh cached))
            {
                return cached;
            }

            Mesh mesh = CropMeshFactory.Build(shape);
            _meshes[shape] = mesh;
            return mesh;
        }

        /// <summary>
        /// Material for one crop at one stage. The color comes from the crop
        /// definition, so a young wheat field is green and a ripe one is gold,
        /// and the instancing flag is set once.
        /// </summary>
        private Material GetMaterial(CropDefinition crop, int stage)
        {
            var key = new MaterialKey(crop.Id, stage);
            if (_materials.TryGetValue(key, out Material cached))
            {
                return cached;
            }

            Shader shader = Shader.Find("Standard");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            var material = new Material(shader)
            {
                name = "Crop " + crop.Id + "|" + stage,
                color = crop.GetStageColor(stage),
                enableInstancing = true
            };

            if (material.HasProperty("_Glossiness"))
            {
                material.SetFloat("_Glossiness", 0f);
            }

            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", 0f);
            }

            _materials[key] = material;
            return material;
        }

        private void MarkDirty()
        {
            _dirty = true;
        }

        private void LateUpdate()
        {
            if (_dirty)
            {
                _dirty = false;
                Rebuild();
            }

            Camera view = Camera.main;
            LastDraw = Submit(view, true);
        }

        public void RefreshNow()
        {
            _dirty = false;
            Rebuild();

            // Editor snapshots render with temporary cameras that are not
            // tagged MainCamera, so submit every chunk at full near detail.
            // In normal play the next LateUpdate culls/LODs against the camera.
            Camera view = Application.isPlaying ? Camera.main : null;
            LastDraw = Submit(view, true);
        }

        /// <summary>
        /// Rebuilds and submits only what the given camera sees, using the
        /// same culling/LOD rules as normal play. Used by the editor
        /// optimization probe to measure realistic draw counts.
        /// </summary>
        public void RefreshForView(Camera view)
        {
            _dirty = false;
            Rebuild();
            LastDraw = Submit(view, true);
        }

        private void Rebuild()
        {
            _chunks.Clear();
            _chunkBuilders.Clear();
            _builderList.Clear();
            InstanceCount = 0;
            FarInstanceCount = 0;
            VisibleCells = 0;

            if (_grid == null || _crops == null)
            {
                return;
            }

            float cellSize = _grid.CellSize;
            float spread = cellSize * 0.32f;

            for (int z = 0; z < _grid.CellsZ; z++)
            {
                for (int x = 0; x < _grid.CellsX; x++)
                {
                    FieldCell cell = _grid.GetCell(x, z);
                    if (cell.Soil != SoilState.Sown)
                    {
                        continue;
                    }

                    CropDefinition crop = _crops.Get(cell.CropId);
                    if (crop == null)
                    {
                        continue;
                    }

                    CropShape shape = CropMeshFactory.ShapeFor(crop.Id);
                    Mesh mesh = GetMesh(shape);
                    if (mesh == null)
                    {
                        continue;
                    }

                    int stage = Mathf.Clamp(cell.GrowthStage, 0, StageScale.Length - 1);
                    Material material = GetMaterial(crop, stage);
                    int chunkX = x / ChunkCells;
                    int chunkZ = z / ChunkCells;
                    var key = new ChunkKey(material, mesh, chunkX, chunkZ);

                    if (!_chunkBuilders.TryGetValue(key, out ChunkBuilder builder))
                    {
                        builder = new ChunkBuilder
                        {
                            MeshAsset = mesh,
                            Material = material
                        };
                        _chunkBuilders.Add(key, builder);
                        _builderList.Add(builder);
                    }

                    Bounds localBounds = mesh.bounds;
                    Vector3 center = _grid.CellCenter(x, z);

                    // One clump per cell would leave gaps on a 2 m grid, and one
                    // oversized clump would look like a bush. Three small ones
                    // read as a field of plants.
                    for (int i = 0; i < ClumpsPerCell; i++)
                    {
                        float jitterX = (Hash(x, z, i * 3 + 1) - 0.5f) * spread;
                        float jitterZ = (Hash(x, z, i * 3 + 2) - 0.5f) * spread;
                        float yaw = Hash(x, z, i * 3 + 3) * 360f;
                        float variation = 0.82f + Hash(x, z, i * 5 + 7) * 0.34f;

                        float growth = StageScale[stage] * variation;
                        float widthScale = Mathf.Lerp(0.4f, 1f, growth);

                        var position = new Vector3(
                            center.x + jitterX,
                            0.02f,
                            center.z + jitterZ);

                        // The mesh is already authored at the full height in
                        // meters, so the stage only scales it: a sprout is a
                        // thin, short copy of the ripe plant.
                        var matrix = Matrix4x4.TRS(
                            position,
                            Quaternion.Euler(0f, yaw, 0f),
                            new Vector3(widthScale, growth, widthScale));

                        builder.Near.Add(matrix);
                        if (i == 0)
                        {
                            builder.Far.Add(matrix);
                        }

                        Encapsulate(
                            ref builder.Bounds,
                            ref builder.HasBounds,
                            localBounds,
                            matrix);
                    }

                    VisibleCells++;
                }
            }

            for (int i = 0; i < _builderList.Count; i++)
            {
                ChunkBuilder builder = _builderList[i];
                if (builder.Near.Count == 0)
                {
                    continue;
                }

                if (builder.Near.Count > MaxBatch)
                {
                    Debug.LogError("CropVisualizer: chunk exceeds MaxBatch on field " + _grid.Id);
                }

                _chunks.Add(new Chunk
                {
                    MeshAsset = builder.MeshAsset,
                    Material = builder.Material,
                    Bounds = builder.Bounds,
                    NearMatrices = builder.Near.ToArray(),
                    FarMatrices = builder.Far.ToArray(),
                    NearCount = builder.Near.Count,
                    FarCount = builder.Far.Count
                });

                InstanceCount += builder.Near.Count;
                FarInstanceCount += builder.Far.Count;
            }

            _chunkBuilders.Clear();
            _builderList.Clear();
        }

        private VisibilityStats Submit(Camera view, bool draw)
        {
            var stats = new VisibilityStats
            {
                Chunks = _chunks.Count
            };

            bool useCulling = view != null;
            bool farLod = useCulling && view.orthographic && view.orthographicSize >= FarLodZoom;
            stats.FarLod = farLod;

            if (useCulling)
            {
                GeometryUtility.CalculateFrustumPlanes(view, _planes);
            }

            for (int i = 0; i < _chunks.Count; i++)
            {
                Chunk chunk = _chunks[i];
                if (useCulling && !GeometryUtility.TestPlanesAABB(_planes, chunk.Bounds))
                {
                    stats.CulledChunks++;
                    continue;
                }

                stats.VisibleChunks++;
                Matrix4x4[] matrices;
                int count;

                if (farLod)
                {
                    matrices = chunk.FarMatrices;
                    count = chunk.FarCount;
                    stats.FarChunks++;
                }
                else
                {
                    matrices = chunk.NearMatrices;
                    count = chunk.NearCount;
                    stats.NearChunks++;
                }

                if (count <= 0)
                {
                    continue;
                }

                if (draw)
                {
                    // ChunkCells caps each chunk below MaxBatch, so one call
                    // per visible chunk is always enough. Cached arrays mean
                    // zero managed allocations in the per-frame path.
                    Graphics.DrawMeshInstanced(
                        chunk.MeshAsset,
                        0,
                        chunk.Material,
                        matrices,
                        count,
                        null,
                        ShadowCastingMode.Off,
                        false,
                        gameObject.layer);
                }

                stats.DrawCalls++;
                stats.Instances += count;
            }

            return stats;
        }

        /// <summary>
        /// Evaluates culling and LOD against a camera without drawing. The
        /// smoke test uses this with temporary near/far cameras.
        /// </summary>
        public VisibilityStats MeasureForCamera(Camera view)
        {
            return Submit(view, false);
        }

        private static void Encapsulate(
            ref Bounds bounds,
            ref bool hasBounds,
            Bounds localBounds,
            Matrix4x4 matrix)
        {
            Vector3 min = localBounds.min;
            Vector3 max = localBounds.max;

            for (int corner = 0; corner < 8; corner++)
            {
                var point = new Vector3(
                    (corner & 1) == 0 ? min.x : max.x,
                    (corner & 2) == 0 ? min.y : max.y,
                    (corner & 4) == 0 ? min.z : max.z);
                Vector3 world = matrix.MultiplyPoint3x4(point);

                if (!hasBounds)
                {
                    bounds = new Bounds(world, Vector3.zero);
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(world);
                }
            }
        }

        private static float Hash(int x, int z, int salt)
        {
            unchecked
            {
                uint value = (uint)(x * 73856093) ^ (uint)(z * 19349663) ^ (uint)(salt * 83492791);
                value ^= value >> 13;
                value *= 1274126177u;
                value ^= value >> 16;
                return (value & 0xFFFFFFu) / 16777215f;
            }
        }

        private void OnDestroy()
        {
            if (_grid != null)
            {
                _grid.Changed -= MarkDirty;
            }

            foreach (KeyValuePair<CropShape, Mesh> pair in _meshes)
            {
                RuntimeUtility.Destroy(pair.Value);
            }

            foreach (KeyValuePair<MaterialKey, Material> pair in _materials)
            {
                RuntimeUtility.Destroy(pair.Value);
            }

            _meshes.Clear();
            _materials.Clear();
            _chunkBuilders.Clear();
            _builderList.Clear();
            _chunks.Clear();
        }
    }
}
