using System;
using System.Collections.Generic;
using Farm3D.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Fields
{
    /// <summary>
    /// Draws the plants growing over sown field cells with GPU instancing.
    /// Each 2x2 m cell holds 3x3 broad plants, 4x4 bushy clumps or up to
    /// 6x6 cereal clumps. Plants vary in height, width, lean and yaw and use two
    /// colour tones spread in soft patches. Instances are grouped by crop,
    /// stage/colour variant and 16x16-cell chunks. Each chunk caches its
    /// matrices and bounds, so drawing allocates nothing per frame and skips
    /// chunks outside the camera frustum. When zoomed far out a cereal field
    /// switches to a 4x4 stand of slightly enlarged clumps per cell, keeping
    /// full coverage while cutting vertex work roughly in half.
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

        // Feature colours blended with the crop's stage colour into each
        // material's 4x1 palette texture: golden corn ears/tassel, dark
        // sunflower centres, crimson beet shoulders, yellow canola etc.
        private static readonly Color WheatAccent = new Color(.99f, .69f, .23f);
        private static readonly Color BarleyAccent = new Color(.87f, .81f, .39f);
        private static readonly Color OatsAccent = new Color(.99f, .92f, .77f);
        private static readonly Color CornAccent = new Color(1f, .76f, .04f);
        private static readonly Color SorghumAccent = new Color(.54f, .17f, .095f);
        private static readonly Color CanolaAccent = new Color(0.98f, 0.86f, 0.22f);
        private static readonly Color SoyAccent = new Color(0.82f, 0.76f, 0.36f);
        private static readonly Color BeetAccent = new Color(0.66f, 0.11f, 0.25f);
        private static readonly Color SunflowerAccent = new Color(0.98f, 0.78f, 0.14f);
        private static readonly Color SunflowerCenter = new Color(0.28f, 0.15f, 0.07f);

        // Dense stand per 2x2 m cell: 6x6 stations in drill rows, with one
        // fewer columns on thinner cells, so every cell draws 30-36 clumps.
        public const int GridColumns = 6;
        public const int GridRows = 6;
        private const int ThinColumns = GridColumns - 1;
        public const int MinClumpsPerCell = ThinColumns * GridRows;
        public const int MaxClumpsPerCell = GridColumns * GridRows;

        // Far LOD (zoomed out): 4x4 slightly enlarged clumps per cell keep the
        // whole field covered while halving the instance and vertex load.
        public const int FarColumns = 4;
        public const int FarRows = 4;
        public const int FarClumpsPerCell = FarColumns * FarRows;
        private const float FarWidthScale = 1.35f;
        private const float FarHeightScale = 1.12f;

        // Cell-to-cell density patches: thinner cells omit one plant column
        // and lush cells boost their scale slightly, with per-cell noise so
        // the pattern never reads as a grid.
        private const float ThinPatchThreshold = 0.44f;

        // Chunks are measured in cells so one chunk stays a compact spatial
        // block; a dense chunk may still exceed MaxBatch and is split into
        // several draw entries with the same bounds.
        private const int ChunkCells = 16;

        // At or beyond this orthographic size (zoomed far out) the field draws
        // the enlarged 4x4 far stand instead of the dense 6x6 near layout.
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
            public readonly List<Matrix4x4> Near = new List<Matrix4x4>(256);
            public readonly List<Matrix4x4> Far = new List<Matrix4x4>(128);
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
        private readonly List<Texture2D> _paletteTextures = new List<Texture2D>();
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

        private Mesh _stubble;
        private Material _straw;
        public int StubbleCells { get; private set; }
        private Mesh _cornShoots;
        private Mesh _cerealShoots;

        private Mesh GetMesh(CropShape shape, int stage)
        {
            if (stage < 3 && (shape == CropShape.Wheat || shape == CropShape.Barley || shape == CropShape.Oats))
                return _cerealShoots ??= CropMeshFactory.BuildCereal(CropShape.Wheat, true);

            if (shape == CropShape.Corn && stage < 3)
                return _cornShoots ??= CropMeshFactory.BuildCorn(true);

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
        /// and the instancing flag is set once. A tiny 4x1 palette texture
        /// holds foliage, feature accent, dark centre and stem shades, which
        /// the mesh selects through UVs without splitting into submeshes, so
        /// heads, petals, cobs and roots keep their own colours in one batch.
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

            Color baseTone = ApplyTone(crop.GetStageColor(stage), variant);
            var material = new Material(shader)
            {
                name = "Crop " + crop.Id + "|" + stage + "|" + variant,
                enableInstancing = true
            };

            if (material.HasProperty("_MainTex"))
            {
                Texture2D palette = CreatePaletteTexture(crop, stage, variant);
                _paletteTextures.Add(palette);
                material.color = Color.white;
                material.mainTexture = palette;
            }
            else
            {
                material.color = baseTone;
            }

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

        private static Texture2D CreatePaletteTexture(
            CropDefinition crop,
            int stage,
            int variant)
        {
            Color baseColor = crop.GetStageColor(stage);
            float stageT = Mathf.Clamp01(stage / (float)(FieldGrid.GrowthStages - 1));
            Color foliage = ApplyTone(baseColor, variant);
            Color stem = ApplyTone(
                new Color(
                    baseColor.r * 0.78f,
                    baseColor.g * 0.80f,
                    baseColor.b * 0.72f,
                    baseColor.a),
                variant);
            Color accent = foliage;
            Color dark = stem;

            switch (CropMeshFactory.ShapeFor(crop.Id))
            {
                case CropShape.Potato:
                    accent = ApplyTone(Color.Lerp(baseColor, new Color(.90f,.77f,1f),
                        Mathf.Clamp01((stageT - .42f) * 4f)), variant);
                    dark = ApplyTone(new Color(.83f,.55f,.23f), variant);
                    break;

                case CropShape.Corn:
                    foliage = ApplyTone(Color.Lerp(new Color(.16f,.45f,.13f), new Color(.33f,.54f,.10f), stageT), variant);
                    stem = ApplyTone(new Color(.65f,.72f,.24f), variant);
                    dark = foliage * .69f;
                    accent = ApplyTone(Color.Lerp(new Color(.61f,.72f,.22f), CornAccent,
                        Mathf.SmoothStep(0f,1f, stageT)), variant);
                    break;

                case CropShape.Sunflower:
                    accent = ApplyTone(
                        Color.Lerp(baseColor, SunflowerAccent, Mathf.Lerp(0.32f, 0.96f, stageT)),
                        variant);
                    dark = ApplyTone(
                        Color.Lerp(baseColor, SunflowerCenter, Mathf.Lerp(0.38f, 0.95f, stageT)),
                        variant);
                    break;

                case CropShape.Beet:
                    accent = ApplyTone(
                        Color.Lerp(baseColor, BeetAccent, Mathf.Lerp(0.68f, 0.94f, stageT)),
                        variant);
                    dark = ApplyTone(Color.Lerp(baseColor, BeetAccent, 0.45f), variant);
                    break;

                case CropShape.Canola:
                    accent = ApplyTone(
                        Color.Lerp(baseColor, CanolaAccent, Mathf.Lerp(0.35f, 0.96f, stageT)),
                        variant);
                    break;

                case CropShape.Sorghum:
                    accent = ApplyTone(
                        Color.Lerp(baseColor, SorghumAccent, Mathf.Lerp(0.28f, 0.92f, stageT)),
                        variant);
                    break;

                case CropShape.Barley:
                    accent = ApplyTone(
                        Color.Lerp(baseColor, BarleyAccent, Mathf.Lerp(0.25f, 0.92f, stageT)),
                        variant);
                    break;

                case CropShape.Oats:
                    accent = ApplyTone(
                        Color.Lerp(baseColor, OatsAccent, Mathf.Lerp(0.25f, 0.90f, stageT)),
                        variant);
                    break;

                case CropShape.Soy:
                    accent = ApplyTone(
                        Color.Lerp(baseColor, SoyAccent, Mathf.Lerp(0.30f, 0.88f, stageT)),
                        variant);
                    break;

                case CropShape.Wheat:
                    accent = ApplyTone(
                        Color.Lerp(baseColor, WheatAccent, Mathf.Lerp(0.25f, 0.92f, stageT)),
                        variant);
                    break;
            }

            // Keep leaves green as the heads ripen. Gold belongs to petals and grain.
            switch (CropMeshFactory.ShapeFor(crop.Id))
            {
                case CropShape.Sunflower:
                case CropShape.Canola:
                case CropShape.Soy:
                case CropShape.Sorghum:
                    foliage = ApplyTone(Color.Lerp(new Color(.13f,.39f,.17f),
                        new Color(.36f,.51f,.12f), stageT), variant);
                    stem = foliage * .76f;
                    break;
                case CropShape.Wheat:
                case CropShape.Barley:
                case CropShape.Oats:
                    Color straw = crop.Id == "wheat" ? new Color(.67f,.42f,.12f)
                        : crop.Id == "barley" ? new Color(.54f,.53f,.16f) : new Color(.54f,.60f,.33f);
                    stem = ApplyTone(Color.Lerp(baseColor * .78f, straw, stageT), variant);
                    foliage = Color.Lerp(stem, accent, .24f);
                    dark = Color.Lerp(stem, accent, .65f);
                    break;
            }

            var palette = new Color[CropMeshFactory.PaletteSlots];
            palette[CropMeshFactory.SlotFoliage] = foliage;
            palette[CropMeshFactory.SlotAccent] = accent;
            palette[CropMeshFactory.SlotDark] = dark;
            palette[CropMeshFactory.SlotStem] = stem;

            var texture = new Texture2D(
                CropMeshFactory.PaletteSlots,
                1,
                TextureFormat.RGBA32,
                false)
            {
                name = "Crop Palette " + crop.Id + "|" + stage + "|" + variant,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels(palette);
            texture.Apply(false, false);
            return texture;
        }

        /// <summary>
        /// Chooses one of the two colour tones for a cell in soft patches:
        /// coarse 2x2-cell blocks dominate with a small per-cell term. Keeps
        /// plant stands patchy instead of a uniform colour grid.
        /// </summary>
        public static int ToneForCell(int x, int z)
        {
            if (ColorVariants <= 1)
            {
                return 0;
            }

            float toneNoise = Hash(x / 2, z / 2, 43) * 0.65f + Hash(x, z, 41) * 0.35f;
            return toneNoise > 0.5f ? 1 : 0;
        }

        /// <summary>
        /// Applies a colour tone. Variant 0 is the crop's stage colour; the
        /// other variants shift toward a warmer, lighter field patch.
        /// </summary>
        public static Color ApplyTone(Color baseColor, int variant)
        {
            if (variant <= 0)
            {
                return baseColor;
            }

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
            StubbleCells = 0;
            ColorVariantCount = 0;

            if (_grid == null || _crops == null)
            {
                return;
            }

            bool hasVariant0 = false;
            bool hasVariant1 = false;
            float cellSize = _grid.CellSize;
            float halfCell = cellSize * 0.5f;
            float plantLimit = Mathf.Max(0f, halfCell - 0.06f);

            float farColumnPitch = cellSize / FarColumns;
            float farRowPitch = cellSize / FarRows;

            for (int z = 0; z < _grid.CellsZ; z++)
            {
                for (int x = 0; x < _grid.CellsX; x++)
                {
                    FieldCell cell = _grid.GetCell(x, z);
                    bool cut = cell.Soil == SoilState.Stubble && !string.IsNullOrEmpty(cell.LastCropId);
                    if (!cut && cell.Soil != SoilState.Sown)
                    {
                        continue;
                    }

                    CropDefinition crop = _crops.Get(cut ? cell.LastCropId : cell.CropId);
                    if (crop == null)
                    {
                        continue;
                    }

                    CropShape shape = CropMeshFactory.ShapeFor(crop.Id);
                    Mesh mesh = cut ? (_stubble ??= CropMeshFactory.BuildStubble()) : GetMesh(shape, cell.GrowthStage);
                    if (mesh == null)
                    {
                        continue;
                    }

                    int stage = Mathf.Clamp(cell.GrowthStage, 0, StageScale.Length - 1);
                    int variant = ToneForCell(x, z);
                    if (variant == 1)
                    {
                        hasVariant1 = true;
                    }
                    else
                    {
                        hasVariant0 = true;
                    }

                    if (cut && _straw == null)
                    {
                        _straw = new Material(Shader.Find("Standard"))
                        {
                            name = "Cut straw", color = new Color(.86f, .65f, .29f), enableInstancing = true
                        };
                        _straw.SetFloat("_Glossiness", 0f);
                    }
                    Material material = cut ? _straw : GetMaterial(crop, stage, variant);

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

                    if (cut)
                    {
                        center.y = .02f;
                        float h = shape == CropShape.Corn ? 1.45f : shape == CropShape.Potato || shape == CropShape.Beet ? .45f : 1f;
                        Matrix4x4 tile = Matrix4x4.TRS(center, Quaternion.identity,
                            new Vector3(halfCell, h * (.85f + .3f * Hash(x, z, 41)), halfCell));
                        builder.Near.Add(tile);
                        builder.Far.Add(tile);
                        Encapsulate(ref builder.Bounds, ref builder.HasBounds, localBounds, tile);
                        StubbleCells++;
                        continue;
                    }

                    // Soft density patches: neighbouring cells tend to be
                    // together lush or a little thinner, with per-cell noise
                    // so the pattern never reads as a grid. Thinner cells drop
                    // one column worth of clumps, spaced evenly across the cell.
                    float densityPatch = Hash(x / 2, z / 2, 37) * 0.55f
                                         + Hash(x, z, 31) * 0.45f;
                    bool lush = densityPatch > ThinPatchThreshold;
                    float patchBoost = lush
                        ? 1f + Hash(x, z, 59) * 0.08f
                        : 0.94f;

                    // Wide leaves need actual row spacing. Keep the sparse rows fixed
                    // across zoom levels so they never switch to a denser far stand.
                    bool wide = shape == CropShape.Corn || shape == CropShape.Sunflower
                                || shape == CropShape.Beet || shape == CropShape.Potato;
                    bool bush = shape == CropShape.Canola || shape == CropShape.Soy
                                || shape == CropShape.Sorghum;
                    int columns = wide ? 3 : bush ? 4 : lush ? GridColumns : ThinColumns;
                    int rows = wide ? 3 : bush ? 4 : GridRows;
                    float columnPitch = cellSize / columns;
                    float rowPitch = cellSize / rows;
                    for (int row = 0; row < rows; row++)
                    {
                        for (int column = 0; column < columns; column++)
                        {
                            int station = row * GridColumns + column;
                            int salt = 100 + station * 17;
                            float localX = (column + 0.5f) * columnPitch - halfCell
                                           + (Hash(x, z, salt) - 0.5f) * columnPitch * 0.42f;
                            float localZ = (row + 0.5f) * rowPitch - halfCell
                                           + (Hash(x, z, salt + 1) - 0.5f) * rowPitch * 0.30f;
                            localX = Mathf.Clamp(localX, -plantLimit, plantLimit);
                            localZ = Mathf.Clamp(localZ, -plantLimit, plantLimit);

                            float yaw = Hash(x, z, salt + 2) * 360f;
                            float tiltX = (Hash(x, z, salt + 3) - 0.5f) * 12f;
                            float tiltZ = (Hash(x, z, salt + 4) - 0.5f) * 12f;
                            float variation = (0.84f
                                               + Hash(x, z, salt + 5) * 0.32f) * patchBoost;
                            float growth = StageScale[stage] * variation;
                            float widthScale = Mathf.Lerp(0.68f, 1.12f, growth)
                                               * (0.88f + Hash(x, z, salt + 6) * 0.24f);

                            if (wide || bush)
                            {
                                widthScale *= .81f;
                                tiltX *= .32f;
                                tiltZ *= .32f;
                                if (shape == CropShape.Sunflower) yaw = 162f + yaw * .14f;
                                if (shape == CropShape.Corn) yaw = 23f + yaw * .12f + (station % 2) * 180f;
                            }
                            else
                            {
                                // Keep ripe heads over their own drill row.
                                tiltX *= .52f;
                                tiltZ *= .52f;
                                if (shape == CropShape.Barley) yaw = 45f + yaw * .22f;
                            }

                            var position = new Vector3(
                                center.x + localX,
                                0.02f,
                                center.z + localZ);

                            // The clump mesh is authored at the full height
                            // in meters, so the stage only scales it: a sprout
                            // is a thin, short copy of the ripe clump.
                            Quaternion rotation = Quaternion.Euler(tiltX, yaw, tiltZ);
                            Vector3 scale = new Vector3(widthScale, growth, widthScale);
                            Matrix4x4 matrix = Matrix4x4.TRS(position, rotation, scale);

                            builder.Near.Add(matrix);
                            if (wide || bush) builder.Far.Add(matrix);
                            Encapsulate(
                                ref builder.Bounds,
                                ref builder.HasBounds,
                                localBounds,
                                matrix);
                        }
                    }

                    // Far LOD: a 4x4 stand of slightly enlarged clumps spreads
                    // across the whole cell, so zooming out keeps full field
                    // cover instead of opening holes between the rows.
                    for (int row = 0; !wide && !bush && row < FarRows; row++)
                    {
                        for (int column = 0; column < FarColumns; column++)
                        {
                            int station = row * FarColumns + column;
                            int salt = 900 + station * 23;
                            float localX = (column + 0.5f) * farColumnPitch - halfCell
                                           + (Hash(x, z, salt) - 0.5f) * farColumnPitch * 0.22f;
                            float localZ = (row + 0.5f) * farRowPitch - halfCell
                                           + (Hash(x, z, salt + 1) - 0.5f) * farRowPitch * 0.22f;
                            localX = Mathf.Clamp(localX, -halfCell + 0.04f, halfCell - 0.04f);
                            localZ = Mathf.Clamp(localZ, -halfCell + 0.04f, halfCell - 0.04f);

                            float yaw = Hash(x, z, salt + 2) * 360f;
                            float variation = 0.86f + Hash(x, z, salt + 3) * 0.28f;
                            float growth = StageScale[stage] * variation;
                            float widthScale = Mathf.Lerp(0.68f, 1.12f, growth)
                                               * (0.90f + Hash(x, z, salt + 4) * 0.20f)
                                               * FarWidthScale;

                            var position = new Vector3(
                                center.x + localX,
                                0.02f,
                                center.z + localZ);
                            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
                            Vector3 scale = new Vector3(
                                widthScale,
                                growth * FarHeightScale,
                                widthScale);
                            Matrix4x4 matrix = Matrix4x4.TRS(position, rotation, scale);
                            builder.Far.Add(matrix);
                            Encapsulate(
                                ref builder.Bounds,
                                ref builder.HasBounds,
                                localBounds,
                                matrix);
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

        internal static float Hash(int x, int z, int salt)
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

            for (int i = 0; i < _paletteTextures.Count; i++)
            {
                RuntimeUtility.Destroy(_paletteTextures[i]);
            }

            RuntimeUtility.Destroy(_straw);
            RuntimeUtility.Destroy(_stubble);
            RuntimeUtility.Destroy(_cornShoots);
            RuntimeUtility.Destroy(_cerealShoots);
            _meshes.Clear();
            _materials.Clear();
            _paletteTextures.Clear();
            _chunkBuilders.Clear();
            _builderList.Clear();
            _chunks.Clear();
        }
    }
}
