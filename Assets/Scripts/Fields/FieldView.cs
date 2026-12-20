using Farm3D.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Fields
{
    /// <summary>
    /// Renders one FieldGrid as a textured quad, one texel per cell.
    /// </summary>
    public sealed class FieldView : MonoBehaviour
    {
        /// <summary>Dedicated layer so field raycasts never hit the player or ground.</summary>
        public const int Layer = 8;

        private static readonly Color StubbleColor = new Color(0.58f, 0.50f, 0.33f);
        private static readonly Color PlowedColor = new Color(0.29f, 0.21f, 0.14f);
        private static readonly Color UnknownCropColor = new Color(0.35f, 0.55f, 0.20f);
        private static readonly Color ForSaleColor = new Color(0.42f, 0.44f, 0.25f);
        private static readonly Color ForSaleStripe = new Color(0.49f, 0.49f, 0.28f);

        private CropDatabase _crops;
        private Texture2D _texture;
        private Material _material;
        private Mesh _mesh;
        private GameObject _border;
        private Color32[] _pixels;

        public FieldGrid Grid { get; private set; }

        public static FieldView Create(Transform parent, FieldGrid grid, CropDatabase crops)
        {
            var go = new GameObject("Field " + grid.Id);
            go.layer = Layer;
            go.transform.SetParent(parent, false);
            go.transform.position = grid.Center + Vector3.up * 0.02f;

            var view = go.AddComponent<FieldView>();
            view.Build(grid, crops);
            return view;
        }

        private void Build(FieldGrid grid, CropDatabase crops)
        {
            Grid = grid;
            _crops = crops;
            name = "Field " + grid.Id;
            transform.localScale = new Vector3(grid.Width, 1f, grid.Depth);

            _pixels = new Color32[grid.CellsX * grid.CellsZ];
            _texture = new Texture2D(grid.CellsX, grid.CellsZ, TextureFormat.RGBA32, false)
            {
                name = "Field " + grid.Id + " Texture",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            _mesh = CreateQuadMesh(grid);
            var filter = gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = _mesh;

            var meshRenderer = gameObject.AddComponent<MeshRenderer>();
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = true;

            _material = new Material(Shader.Find("Standard"))
            {
                name = "Field " + grid.Id + " Material",
                mainTexture = _texture
            };

            if (_material.HasProperty("_Glossiness"))
            {
                _material.SetFloat("_Glossiness", 0f);
            }

            if (_material.HasProperty("_Metallic"))
            {
                _material.SetFloat("_Metallic", 0f);
            }

            meshRenderer.sharedMaterial = _material;

            var collider = gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = _mesh;
            collider.convex = false;

            CreateBorder(grid);
            Refresh();
            grid.Changed += Refresh;
        }

        private static Mesh CreateQuadMesh(FieldGrid grid)
        {
            var mesh = new Mesh
            {
                name = "Field " + grid.Id + " Quad"
            };

            mesh.vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, 0.5f),
                new Vector3(-0.5f, 0f, 0.5f)
            };

            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f)
            };

            mesh.triangles = new[]
            {
                0, 2, 1,
                0, 3, 2
            };

            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void CreateBorder(FieldGrid grid)
        {
            _border = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _border.name = "Border";
            _border.transform.SetParent(transform.parent, false);
            _border.transform.position = grid.Center + Vector3.up * 0.001f;
            _border.transform.localScale = new Vector3(grid.Width + 1f, 0.02f, grid.Depth + 1f);
            var renderer = _border.GetComponent<Renderer>();
            renderer.sharedMaterial = Palette.Dark;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            RuntimeUtility.Destroy(_border.GetComponent<Collider>());
        }

        public void Refresh()
        {
            if (Grid == null || _texture == null)
            {
                return;
            }

            for (int z = 0; z < Grid.CellsZ; z++)
            {
                for (int x = 0; x < Grid.CellsX; x++)
                {
                    _pixels[z * Grid.CellsX + x] = GetCellColor(Grid.GetCell(x, z), x, z);
                }
            }

            _texture.SetPixels32(_pixels);
            _texture.Apply(false, false);
        }

        private Color32 GetCellColor(FieldCell cell, int x, int z)
        {
            float checker = ((x + z) & 1) == 0 ? 1.04f : 0.96f;

            if (!Grid.IsOwned)
            {
                Color wild = ((x / 3 + z / 3) & 1) == 0 ? ForSaleColor : ForSaleStripe;
                return ToColor32(wild, checker);
            }

            Color color;

            switch (cell.Soil)
            {
                case SoilState.Plowed:
                    color = PlowedColor;
                    break;

                case SoilState.Sown:
                    color = GetCropColor(cell);
                    break;

                default:
                    color = StubbleColor;
                    break;
            }

            return ToColor32(color, checker);
        }

        private Color GetCropColor(FieldCell cell)
        {
            CropDefinition crop = _crops != null ? _crops.Get(cell.CropId) : null;
            return crop != null ? crop.GetStageColor(cell.GrowthStage) : UnknownCropColor;
        }

        private static Color32 ToColor32(Color color, float multiplier)
        {
            return new Color32(
                (byte)Mathf.Clamp(color.r * multiplier * 255f, 0f, 255f),
                (byte)Mathf.Clamp(color.g * multiplier * 255f, 0f, 255f),
                (byte)Mathf.Clamp(color.b * multiplier * 255f, 0f, 255f),
                255);
        }

        private void OnDestroy()
        {
            if (Grid != null)
            {
                Grid.Changed -= Refresh;
            }

            RuntimeUtility.Destroy(_border);
            RuntimeUtility.Destroy(_texture);
            RuntimeUtility.Destroy(_material);
            RuntimeUtility.Destroy(_mesh);
        }
    }
}
