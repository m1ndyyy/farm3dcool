using System;
using System.Collections.Generic;
using Farm3D.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Fields
{
    /// <summary>
    /// Draws the plants growing over sown field cells with GPU instancing.
    /// Every cell holds two or three dense clusters of plants with varied
    /// height, width, lean and two colour tones, so a sown field reads as a
    /// thick patchy crop instead of a few isolated hairs. Cluster centres are
    /// scattered inside the cell with deterministic spacing instead of sitting
    /// on a regular grid. Instances are grouped by crop, shape/stage/colour
    /// variant and 16x16-cell chunks. Each chunk caches its matrices and
    /// bounds, so drawing allocates nothing per frame, skips chunks outside
    /// the camera frustum, and drops to one enlarged clump per cluster when
    /// the camera is zoomed far out.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class CropVisualizer : MonoBehaviour
    {
        private const int MaxBatch = 1023;

        // Growth scale per stage. Stage 0 is a freshly sown sprout, stage 4 is
        // the full height of the plant and matches FieldGrid.GrowthStages.
        private static readonly float[] StageScale = { 0.10f, 0.30f, 0.55f, 0.78f, 1f };

        // Two colour tones per crop and stage: base and a lightly sun-bleached
        // variant. Cells choose a tone in soft patches instead of pure noise,
        // which gives the field a natural uneven look.
        public const int ColorVariants = 2;

        // Each cell holds 2-3 clusters of 3-4 clumps: 6..12 clumps per cell.
        public const int MinClustersPerCell = 2;
        public const int MaxClustersPerCell = 3;
        private const int MinPlantsPerCluster = 3;
        private const int MaxPlantsPerCluster = 4;
        public const int MinClumpsPerCell = MinClustersPerCell * MinPlantsPerCluster;
        public const int MaxClumpsPerCell = MaxClustersPerCell * MaxPlantsPerCluster;

        // Cluster centres scatter inside this central fraction of the cell and
        // keep at least this fraction of a cell apart, so tufts form organic
        // clumps that can still meet across the cell border.
        private const float ClusterSpread = 0.68f;
        private const float ClusterSpacing = 0.30f;

        // Chunks are measured in cells so one chunk stays a compact spatial
        // block; a dense chunk may still exceed MaxBatch and is split into
        // several draw entries with the same bounds.
        private const int ChunkCells = 16;

        // At or beyond this orthographic size (zoomed far out) a chunk switches
        // to one slightly enlarged clump per cluster. The field is small on
        // screen there, so the lighter layout keeps the silhouette and patch
        // rhythm of the dense crop while vertex work drops by roughly 3x.
        private const float FarLodZoom = 19f;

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
            public readonly List<Matrix4x4> Near = new List<Matrix4x4>(128);
            public readonly List<Matrix4x4> Far = new List<Matrix4x4>(32);
            public Bounds Bounds;
            public bool HasBounds;
        }

        private readonly struct MaterialKey : IEquatable<MaterialKey>
        {
            private readonly string _cropId;
            private readonly int _stage;
            private readonly int _variant;

            public MaterialKey(string cropId, int stage, int variant)
            {
                _cropId = cropId;
                _stage = stage;
                _variant = variant;
            }

            public bool Equals(MaterialKey other)
            {
                return _stage == other._stage
                       && _variant == other._variant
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
                    int hash = (_cropId != null ? _cropId.GetHashCode() : 0) * 397;
                    hash ^= _stage;
                    hash = hash * 397 ^ _variant;
                    return hash;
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
        private readonly Vector2[] _clusterOffsets = new Vector2[MaxClustersPerCell];

        /// <summary>Number of plants in the last rebuild; used by the smoke test.</summary>
        public int InstanceCount { get; private set; }

        /// <summary>Number of plants drawn by the far-LOD layout.</summary>
        public int FarInstanceCount { get; private set; }

        /// <summary>Number of sown cells that have something above ground.</summary>
        public int VisibleCells { get; private set; }

        /// <summary>Distinct colour tones present in the last rebuild.</summary>
        public int ColorVariantCount { get; private set; }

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
        /// Material for one crop at one stage and colour tone. The colour
        /// comes from the crop definition, so a young wheat field is green and
        /// a ripe one is gold; the second tone is a warmer, lighter sibling
        /// and the instancing flag is set once.
        /// </summary>
        private Material GetMaterial(CropDefinition crop, int stage, int variant)
        {
            var key = new MaterialKey(crop.Id, stage, variant);
            if (_materials.TryGetValue(key, out Material cached))
            {
                return cached;
            }

            Shader shader = Shader.Find("Standard");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            Color color = crop.GetStageColor(stage);
            if (variant > 0)
            {
                color = VaryColor(color, variant);
            }

            var material = new Material(shader)
            {
                name = "Crop " + crop.Id + "|" + stage + "|" + variant,
                color = color,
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

        private static Color VaryColor(Color baseColor, int variant)
        {
            float shift = variant == 1 ? 0.65f : 0.45f;
            Color warm = new Color(
                Mathf.Min(1f, baseColor.r * 1.16f + 0.03f),
                Mathf.Min(1f, baseColor.g * 1.10f + 0.02f),
                Mathf.Min(1f, baseColor.b * 0.84f),
                baseColor.a);
            return Color.Lerp(baseColor, warm, shift);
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
            ColorVariantCount = 0;

            if (_grid == null || _crops == null)
            {
                return;
            }

            bool hasVariant0 = false;
            bool hasVariant1 = false;
            float cellSize = _grid.CellSize;
            float halfCell = cellSize * 0.5f;
            float clusterLimit = halfCell * ClusterSpread;
            float maxPlantOffset = Mathf.Max(0f, halfCell - 0.08f);
            float clusterSpacing = cellSize * ClusterSpacing;
            float minClusterDistanceSq = clusterSpacing * clusterSpacing;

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

                    // Soft patches of two tones: coarse blocks decide most of
                    // the tone, a small per-cell term breaks up the pattern.
                    float toneNoise = Hash(x / 2, z / 2, 43) * 0.65f + Hash(x, z, 41) * 0.35f;
                    int variant = ColorVariants > 1 && toneNoise > 0.5f ? 1 : 0;
                    if (variant == 1)
                    {
                        hasVariant1 = true;
                    }
                    else
                    {
                        hasVariant0 = true;
                    }

                    Material material = GetMaterial(crop, stage, variant);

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

                    // Soft density patches: neighbouring cells tend to be
                    // together lush or a little thinner, with per-cell noise
                    // so the pattern never reads as a grid.
                    float densityPatch = Hash(x / 2, z / 2, 37) * 0.55f
                                         + Hash(x, z, 31) * 0.45f;
                    int clusterCount = densityPatch > 0.46f
                        ? MaxClustersPerCell
                        : MinClustersPerCell;
                    float plantPatch = Hash(x / 2, z / 2, 39) * 0.35f;

                    for (int cluster = 0; cluster < clusterCount; cluster++)
                    {
                        // Scatter each cluster centre inside the cell. Later
                        // clusters try four candidates and keep the
                        // best-spaced one (the first that clears the spacing
                        // threshold), so nothing forms a regular diagonal.
                        Vector2 chosen = Vector2.zero;
                        float bestSeparation = -1f;
                        int attempts = cluster == 0 ? 1 : 4;
                        int baseSalt = 100 + cluster * 29;
                        for (int attempt = 0; attempt < attempts; attempt++)
                        {
                            int salt = baseSalt + attempt * 5;
                            float candidateX = (Hash(x, z, salt) * 2f - 1f) * clusterLimit;
                            float candidateZ = (Hash(x, z, salt + 1) * 2f - 1f) * clusterLimit;
                            float nearestSq = float.MaxValue;
                            for (int other = 0; other < cluster; other++)
                            {
                                float dx = candidateX - _clusterOffsets[other].x;
                                float dz = candidateZ - _clusterOffsets[other].y;
                                float distSq = dx * dx + dz * dz;
                                if (distSq < nearestSq)
                                {
                                    nearestSq = distSq;
                                }
                            }

                            if (nearestSq > bestSeparation)
                            {
                                bestSeparation = nearestSq;
                                chosen = new Vector2(candidateX, candidateZ);
                            }

                            if (nearestSq >= minClusterDistanceSq)
                            {
                                break;
                            }
                        }

                        _clusterOffsets[cluster] = chosen;
                        float clusterX = chosen.x;
                        float clusterZ = chosen.y;
                        float clusterBoost = 0.92f
                                             + Hash(x, z, cluster * 19 + 11) * 0.16f;

                        float clusterPlantNoise = Hash(x, z, cluster * 11 + 5);
                        float plantMix = plantPatch + clusterPlantNoise * 0.65f;
                        int plantsPerCluster = MinPlantsPerCluster
                                               + (plantMix > 0.56f ? 1 : 0);
                        if (plantsPerCluster > MaxPlantsPerCluster)
                        {
                            plantsPerCluster = MaxPlantsPerCluster;
                        }

                        for (int plant = 0; plant < plantsPerCluster; plant++)
                        {
                            int salt = (cluster * 17 + plant) * 13;
                            // Golden-angle step spreads the plants of a
                            // cluster evenly around its centre while random
                            // radii, yaw and scale keep every tuft unique.
                            float angle = plant * 2.399963f
                                          + Hash(x, z, salt + 1) * Mathf.PI * 2f;
                            float radius = cellSize * (0.045f
                                + Hash(x, z, salt + 2) * 0.065f);
                            float offsetX = Mathf.Clamp(
                                clusterX + Mathf.Cos(angle) * radius,
                                -maxPlantOffset,
                                maxPlantOffset);
                            float offsetZ = Mathf.Clamp(
                                clusterZ + Mathf.Sin(angle) * radius,
                                -maxPlantOffset,
                                maxPlantOffset);

                            float yaw = Hash(x, z, salt + 3) * 360f;
                            float tiltX = (Hash(x, z, salt + 4) - 0.5f) * 14f;
                            float tiltZ = (Hash(x, z, salt + 5) - 0.5f) * 14f;
                            float variation = (0.76f + Hash(x, z, salt + 6) * 0.48f)
                                              * clusterBoost;
                            float growth = StageScale[stage] * variation;
                            float widthScale = Mathf.Lerp(0.55f, 1.12f, growth)
                                               * (0.86f + Hash(x, z, salt + 7) * 0.30f);

                            var position = new Vector3(
                                center.x + offsetX,
                                0.02f,
                                center.z + offsetZ);

                            // The mesh is already authored at the full height
                            // in meters, so the stage only scales it: a sprout
                            // is a thin, short copy of the ripe plant.
                            Quaternion rotation = Quaternion.Euler(tiltX, yaw, tiltZ);
                            Vector3 scale = new Vector3(widthScale, growth, widthScale);
                            Matrix4x4 matrix = Matrix4x4.TRS(position, rotation, scale);

                            builder.Near.Add(matrix);
                            Encapsulate(
                                ref builder.Bounds,
                                ref builder.HasBounds,
                                localBounds,
                                matrix);

                            if (plant == 0)
                            {
                                // Far LOD: one larger plant per cluster
                                // keeps its position, colour and patch
                                // rhythm while cutting instances ~3x. The
                                // extra width fills the cluster footprint, so
                                // zooming out thins the field gently instead
                                // of making it look bald.
                                Matrix4x4 farMatrix = Matrix4x4.TRS(
                                    position,
                                    rotation,
                                    new Vector3(
                                        widthScale * 1.30f,
                                        growth * 1.12f,
                                        widthScale * 1.30f));
                                builder.Far.Add(farMatrix);
                                Encapsulate(
                                    ref builder.Bounds,
                                    ref builder.HasBounds,
                                    localBounds,
                                    farMatrix);
                            }
                        }
                    }

                    VisibleCells++;
                }
            }

            ColorVariantCount = (hasVariant0 ? 1 : 0) + (hasVariant1 ? 1 : 0);
            for (int i = 0; i < _builderList.Count; i++)
            {
                ChunkBuilder builder = _builderList[i];
                if (builder.Near.Count == 0)
                {
                    continue;
                }

                AddChunkBatches(builder);
            }

            _chunkBuilders.Clear();
            _builderList.Clear();
        }

        private void AddChunkBatches(ChunkBuilder builder)
        {
            int nearCount = builder.Near.Count;
            int batchCount = (nearCount + MaxBatch - 1) / MaxBatch;
            Matrix4x4[] farMatrices = builder.Far.Count > 0
                ? builder.Far.ToArray()
                : Array.Empty<Matrix4x4>();

            for (int batch = 0; batch < batchCount; batch++)
            {
                int start = batch * MaxBatch;
                int count = Mathf.Min(MaxBatch, nearCount - start);
                var nearMatrices = new Matrix4x4[count];
                builder.Near.CopyTo(start, nearMatrices, 0, count);

                int farCount = batch == 0 ? farMatrices.Length : 0;
                _chunks.Add(new Chunk
                {
                    MeshAsset = builder.MeshAsset,
                    Material = builder.Material,
                    Bounds = builder.Bounds,
                    NearMatrices = nearMatrices,
                    FarMatrices = farCount > 0 ? farMatrices : Array.Empty<Matrix4x4>(),
                    NearCount = count,
                    FarCount = farCount
                });

                InstanceCount += count;
                FarInstanceCount += farCount;
            }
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
                    // Every entry is capped at MaxBatch, so one call per
                    // visible entry is always enough. Cached arrays mean zero
                    // managed allocations in the per-frame path.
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
