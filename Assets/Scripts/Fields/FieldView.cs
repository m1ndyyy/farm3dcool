using Farm3D.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Fields
{
    /// <summary>
    /// Renders one FieldGrid as a textured quad. Every 2x2 m cell is painted
    /// as a 6x6 mosaic of soil texels: tilled furrow bands for plowed and
    /// sown cells and mottled dry stubble, so the ground reads as worked
    /// earth beneath the instanced plants. Sown cells stay neutral soil on
    /// purpose: the crop colour and silhouette come only from the 3D plants,
    /// never from a second crop-coloured texture underneath them.
    /// </summary>
    public sealed class FieldView : MonoBehaviour
    {
        /// <summary>Dedicated layer so field raycasts never hit the player or ground.</summary>
        public const int Layer = 8;

        private const int TexelsPerCell = 6;

        private static readonly Color StubbleColor = new Color(0.58f, 0.50f, 0.33f);
        private static readonly Color PlowedColor = new Color(0.29f, 0.21f, 0.14f);
        private static readonly Color SownSoilColor = new Color(0.24f, 0.17f, 0.11f);
        private static readonly Color ForSaleColor = new Color(0.42f, 0.44f, 0.25f);
        private static readonly Color ForSaleStripe = new Color(0.49f, 0.49f, 0.28f);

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
            name = "Field " + grid.Id;
            transform.localScale = new Vector3(grid.Width, 1f, grid.Depth);

            int texelsX = grid.CellsX * TexelsPerCell;
            int texelsZ = grid.CellsZ * TexelsPerCell;
            _pixels = new Color32[texelsX * texelsZ];
            _texture = new Texture2D(texelsX, texelsZ, TextureFormat.RGBA32, false)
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

            int texelsX = Grid.CellsX * TexelsPerCell;
            for (int z = 0; z < Grid.CellsZ; z++)
            {
                for (int x = 0; x < Grid.CellsX; x++)
                {
                    FieldCell cell = Grid.GetCell(x, z);
                    for (int ty = 0; ty < TexelsPerCell; ty++)
                    {
                        int rowStart = (z * TexelsPerCell + ty) * texelsX + x * TexelsPerCell;
                        for (int tx = 0; tx < TexelsPerCell; tx++)
                        {
                            _pixels[rowStart + tx] = GetTexelColor(cell, x, z, tx, ty);
                        }
                    }
                }
            }

            _texture.SetPixels32(_pixels);
            _texture.Apply(false, false);
        }

        private Color32 GetTexelColor(FieldCell cell, int cellX, int cellZ, int tx, int ty)
        {
            int worldTx = cellX * TexelsPerCell + tx;
            int worldTz = cellZ * TexelsPerCell + ty;
            float noise = CropVisualizer.Hash(worldTx, worldTz, 71);
            float warmth = CropVisualizer.Hash(worldTx, worldTz, 83) * 2f - 1f;

            if (!Grid.IsOwned)
            {
                Color wild = ((cellX / 3 + cellZ / 3) & 1) == 0
                    ? ForSaleColor
                    : ForSaleStripe;
                return ToColor32(wild, 0.92f + noise * 0.12f, warmth);
            }

            switch (cell.Soil)
            {
                case SoilState.Plowed:
                {
                    // Alternating tilled furrow bands with soil grain.
                    float furrow = (ty & 1) == 0 ? 1.07f : 0.90f;
                    return ToColor32(
                        PlowedColor,
                        furrow * (0.86f + noise * 0.24f),
                        warmth);
                }

                case SoilState.Sown:
                {
                    // Sown ground is dark tilled soil with subtle furrow
                    // bands. No crop-coloured undergrowth is painted here:
                    // layering a crop texture under the 3D crop caused the
                    // old double-texture look and hid crop silhouettes.
                    float furrow = (ty & 1) == 0 ? 1.05f : 0.91f;
                    float shade = (0.84f + noise * 0.16f) * furrow;
                    return ToColor32(SownSoilColor, shade, warmth);
                }

                default:
                {
                    // Dry stubble with pale flecks.
                    float shade = 0.84f
                                  + noise * 0.20f
                                  + (warmth > 0.72f ? 0.06f : 0f);
                    return ToColor32(StubbleColor, shade, warmth);
                }
            }
        }

        private static Color32 ToColor32(Color color, float multiplier, float warmth)
        {
            float warm = 1f + warmth * 0.06f;
            return new Color32(
                (byte)Mathf.Clamp(color.r * multiplier * warm * 255f, 0f, 255f),
                (byte)Mathf.Clamp(color.g * multiplier * 255f, 0f, 255f),
                (byte)Mathf.Clamp(color.b * multiplier * (2f - warm) * 255f, 0f, 255f),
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
