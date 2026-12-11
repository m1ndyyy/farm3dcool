using System.Collections.Generic;
using Farm3D.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Fields
{
    /// <summary>
    /// Draws the plants growing over sown field cells with GPU instancing. One
    /// batch per crop and growth stage keeps draw calls low even on the 600-cell
    /// fields. Before this pass a sown field only changed the color of the
    /// ground texture, so it read as an empty plot; now a real plant rises out
    /// of every cell and grows with the stage.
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

        private sealed class Group
        {
            public Mesh MeshAsset;
            public Material Material;
            public readonly List<Matrix4x4> Matrices = new List<Matrix4x4>(128);
        }

        private FieldGrid _grid;
        private CropDatabase _crops;
        private bool _dirty;

        private readonly Dictionary<CropShape, Mesh> _meshes = new Dictionary<CropShape, Mesh>();
        private readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();

        private readonly Dictionary<string, Group> _groups = new Dictionary<string, Group>();

        /// <summary>Number of plants in the last rebuild; used by the smoke test.</summary>
        public int InstanceCount { get; private set; }

        /// <summary>Number of sown cells that have something above ground.</summary>
        public int VisibleCells { get; private set; }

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
            string key = crop.Id + "|" + stage;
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
                name = "Crop " + key,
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

            Draw();
        }

        public void RefreshNow()
        {
            _dirty = false;
            Rebuild();

            // LateUpdate does not run for the manual batchmode snapshots, so
            // submit the new instances here as well. In normal play this is a
            // harmless extra submission before the next LateUpdate.
            Draw();
        }

        private void Rebuild()
        {
            _groups.Clear();
            InstanceCount = 0;
            VisibleCells = 0;

            if (_grid == null || _crops == null)
            {
                return;
            }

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
                    string key = crop.Id + "|" + shape + "|" + stage;

                    if (!_groups.TryGetValue(key, out Group group))
                    {
                        group = new Group
                        {
                            MeshAsset = mesh,
                            Material = material
                        };
                        _groups.Add(key, group);
                    }

                    float cellSize = _grid.CellSize;

                    // One clump per cell would leave gaps on a 2 m grid, and one
                    // oversized clump would look like a bush. Three small ones
                    // read as a field of plants.
                    float spread = cellSize * 0.32f;

                    for (int i = 0; i < ClumpsPerCell; i++)
                    {
                        float jitterX = (Hash(x, z, i * 3 + 1) - 0.5f) * spread;
                        float jitterZ = (Hash(x, z, i * 3 + 2) - 0.5f) * spread;
                        float yaw = Hash(x, z, i * 3 + 3) * 360f;
                        float variation = 0.82f + Hash(x, z, i * 5 + 7) * 0.34f;

                        float growth = StageScale[stage] * variation;
                        float widthScale = Mathf.Lerp(0.4f, 1f, growth);

                        Vector3 center = _grid.CellCenter(x, z);
                        var position = new Vector3(
                            center.x + jitterX,
                            0.02f,
                            center.z + jitterZ);

                        // The mesh is already authored at the full height in
                        // meters, so the stage only scales it: a sprout is a
                        // thin, short copy of the ripe plant.
                        Vector3 scale = new Vector3(widthScale, growth, widthScale);

                        group.Matrices.Add(Matrix4x4.TRS(
                            position,
                            Quaternion.Euler(0f, yaw, 0f),
                            scale));
                    }

                    VisibleCells++;
                }
            }

            foreach (Group group in _groups.Values)
            {
                InstanceCount += group.Matrices.Count;
            }
        }

        private void Draw()
        {
            foreach (Group group in _groups.Values)
            {
                int count = group.Matrices.Count;
                if (count == 0)
                {
                    continue;
                }

                for (int offset = 0; offset < count; offset += MaxBatch)
                {
                    int batch = Mathf.Min(MaxBatch, count - offset);
                    Matrix4x4[] matrices;

                    if (offset == 0 && batch == count)
                    {
                        matrices = group.Matrices.ToArray();
                    }
                    else
                    {
                        matrices = new Matrix4x4[batch];
                        group.Matrices.CopyTo(offset, matrices, 0, batch);
                    }

                    Graphics.DrawMeshInstanced(
                        group.MeshAsset,
                        0,
                        group.Material,
                        matrices,
                        batch,
                        null,
                        ShadowCastingMode.Off,
                        false,
                        gameObject.layer);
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

            foreach (KeyValuePair<string, Material> pair in _materials)
            {
                RuntimeUtility.Destroy(pair.Value);
            }

            _meshes.Clear();
            _materials.Clear();
        }
    }
}
