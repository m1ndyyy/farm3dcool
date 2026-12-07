using System.Collections.Generic;
using Farm3D.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Fields
{
    /// <summary>
    /// Draws low-poly crop clumps over sown field cells with GPU instancing.
    /// One batch per crop/stage keeps draw calls low even on the 600-cell fields.
    /// </summary>
    public sealed class CropVisualizer : MonoBehaviour
    {
        private const int MaxBatch = 1023;

        private static readonly float[] StageScale = { 0f, 0.18f, 0.38f, 0.62f, 0.84f, 1f };

        private sealed class Group
        {
            public Mesh MeshAsset;
            public Material[] Materials;
            public readonly List<Matrix4x4> Matrices = new List<Matrix4x4>(128);
        }

        private FieldGrid _grid;
        private CropDatabase _crops;
        private bool _dirty;

        private Mesh _wheatMesh;
        private Material[] _wheatMaterials;
        private Mesh _cornMesh;
        private Material[] _cornMaterials;
        private Material[] _barleyMaterials;
        private Material[] _canolaMaterials;
        private Material[] _grassMaterials;

        private readonly Dictionary<string, Group> _groups = new Dictionary<string, Group>();

        /// <summary>Number of clumps in the last rebuild; used by the smoke test.</summary>
        public int InstanceCount { get; private set; }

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

            EnsureAssets();
            _grid.Changed += MarkDirty;
            MarkDirty();
        }

        private void EnsureAssets()
        {
            if (!ModelLibrary.TryGetRenderable("Models/Wheat", out _wheatMesh, out _wheatMaterials)
                || !ModelLibrary.TryGetRenderable("Models/Corn", out _cornMesh, out _cornMaterials)
                || _wheatMaterials == null
                || _wheatMaterials.Length == 0
                || _wheatMaterials[0] == null
                || _cornMaterials == null
                || _cornMaterials.Length == 0)
            {
                Debug.LogWarning("Farm3D: crop models are missing; crop clumps are disabled.");
                return;
            }

            EnableInstancing(_wheatMaterials);
            EnableInstancing(_cornMaterials);

            _barleyMaterials = new[] { CreateTint(_wheatMaterials[0], new Color(0.82f, 0.75f, 0.42f)) };
            _canolaMaterials = new[] { CreateTint(_wheatMaterials[0], new Color(0.96f, 0.84f, 0.24f)) };
            _grassMaterials = new[] { CreateTint(_wheatMaterials[0], new Color(0.36f, 0.62f, 0.24f)) };
        }

        private static void EnableInstancing(Material[] materials)
        {
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] != null)
                {
                    materials[i].enableInstancing = true;
                }
            }
        }

        private static Material CreateTint(Material source, Color color)
        {
            var material = new Material(source)
            {
                name = source.name + " Tint",
                color = color,
                enableInstancing = true
            };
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
            Rebuild();
        }

        private void Rebuild()
        {
            _groups.Clear();
            InstanceCount = 0;

            if (_grid == null || _crops == null || _wheatMesh == null)
            {
                return;
            }

            for (int z = 0; z < _grid.CellsZ; z++)
            {
                for (int x = 0; x < _grid.CellsX; x++)
                {
                    FieldCell cell = _grid.GetCell(x, z);
                    if (cell.Soil != SoilState.Sown || cell.GrowthStage <= 0)
                    {
                        continue;
                    }

                    CropDefinition crop = _crops.Get(cell.CropId);
                    if (crop == null)
                    {
                        continue;
                    }

                    GetStyle(crop.Id, out Mesh mesh, out Material[] materials);
                    if (mesh == null || materials == null || materials.Length == 0)
                    {
                        continue;
                    }

                    string key = crop.Id + "|" + cell.GrowthStage;
                    if (!_groups.TryGetValue(key, out Group group))
                    {
                        group = new Group
                        {
                            MeshAsset = mesh,
                            Materials = materials
                        };
                        _groups.Add(key, group);
                    }

                    Vector3 center = _grid.CellCenter(x, z);
                    float cellSize = _grid.CellSize;
                    float jitterX = (Hash(x, z, 1) - 0.5f) * cellSize * 0.5f;
                    float jitterZ = (Hash(x, z, 2) - 0.5f) * cellSize * 0.5f;
                    float yaw = Hash(x, z, 3) * 360f;

                    // One clump per sown cell, so a smaller grid must also draw
                    // smaller clumps: otherwise the crop would overlap itself
                    // and the field would turn into one solid wall of green.
                    float cellScale = Mathf.Clamp(cellSize / 4f, 0.5f, 1.25f);
                    float scale = StageScale[Mathf.Clamp(cell.GrowthStage, 0, 5)]
                                  * (0.85f + Hash(x, z, 4) * 0.3f)
                                  * cellScale;

                    if (crop.Id == "corn")
                    {
                        scale *= 0.9f;
                    }

                    var position = new Vector3(center.x + jitterX, 0.02f, center.z + jitterZ);
                    group.Matrices.Add(Matrix4x4.TRS(
                        position,
                        Quaternion.Euler(0f, yaw, 0f),
                        Vector3.one * scale));
                }
            }

            foreach (Group group in _groups.Values)
            {
                InstanceCount += group.Matrices.Count;
            }
        }

        private void GetStyle(string cropId, out Mesh mesh, out Material[] materials)
        {
            switch (cropId)
            {
                case "corn":
                    mesh = _cornMesh;
                    materials = _cornMaterials;
                    return;

                case "barley":
                    mesh = _wheatMesh;
                    materials = _barleyMaterials;
                    return;

                case "canola":
                    mesh = _wheatMesh;
                    materials = _canolaMaterials;
                    return;

                case "grass":
                    mesh = _wheatMesh;
                    materials = _grassMaterials;
                    return;

                default:
                    mesh = _wheatMesh;
                    materials = _wheatMaterials;
                    return;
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

                    for (int subMesh = 0; subMesh < group.MeshAsset.subMeshCount; subMesh++)
                    {
                        Material material = group.Materials[Mathf.Min(subMesh, group.Materials.Length - 1)];
                        Graphics.DrawMeshInstanced(
                            group.MeshAsset,
                            subMesh,
                            material,
                            matrices,
                            batch,
                            null,
                            ShadowCastingMode.Off,
                            false,
                            gameObject.layer);
                    }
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

            DestroyTinted(_barleyMaterials);
            DestroyTinted(_canolaMaterials);
            DestroyTinted(_grassMaterials);
            RuntimeUtility.Destroy(_wheatMesh);
            RuntimeUtility.Destroy(_cornMesh);
        }

        private static void DestroyTinted(Material[] materials)
        {
            if (materials == null)
            {
                return;
            }

            for (int i = 0; i < materials.Length; i++)
            {
                RuntimeUtility.Destroy(materials[i]);
            }
        }
    }
}
