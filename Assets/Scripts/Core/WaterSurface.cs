using UnityEngine;

namespace Farm3D.Core
{
    // Each ring follows the same polygon as the cliff. UV.x measures distance
    // from the shoreline, including the small overlap hidden beneath the land.
    public sealed class WaterSurface : MonoBehaviour
    {
        private Mesh mesh;
        private Material surface;

        public void Build()
        {
            const int subdivisions = 8;
            const int columns = IslandShape.Segments * subdivisions;
            const int rings = 48;
            var vertices = new Vector3[columns * rings];
            var uv = new Vector2[vertices.Length];
            var indices = new int[columns * (rings - 1) * 6];
            var random = new System.Random(348);
            int k = 0;
            for (int i = 0; i < columns; i++)
            {
                float step = Mathf.PI * 2 / IslandShape.Segments;
                int edge = i / subdivisions;
                Vector3 coast = Vector3.Lerp(IslandShape.CoastPoint(edge * step),
                    IslandShape.CoastPoint((edge + 1) * step), (float)(i % subdivisions) / subdivisions);
                Vector3 radial = coast.normalized;
                Vector3 tangent = new Vector3(-radial.z, 0, radial.x);
                for (int j = 0; j < rings; j++)
                {
                    int a = j * columns + i;
                    float distance = j < 3 ? j - 1 : 1 + (j - 2) * 1.55f;
                    if (j > 34) distance += (j - 34) * (j - 34) * 1.6f;
                    if (j > 1) distance += (float)random.NextDouble() * .66f - .33f;
                    float jitter = j < 2 ? 0 : (float)random.NextDouble() * .82f - .41f;
                    vertices[a] = coast + radial * distance + tangent * jitter;
                    uv[a] = new Vector2(distance, (float)random.NextDouble());
                    if (j == rings - 1) continue;
                    int b = j * columns + (i + 1) % columns;
                    indices[k++] = a;
                    indices[k++] = b;
                    indices[k++] = a + columns;
                    indices[k++] = b;
                    indices[k++] = b + columns;
                    indices[k++] = a + columns;
                }
            }

            mesh = new Mesh { name = "Coastal waves", vertices = vertices, uv = uv, triangles = indices };
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(1300, 3, 1300));
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            surface = new Material(Resources.Load<Shader>("CoastalWater")) { name = "Water" };
            var renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = surface;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void OnDestroy()
        {
            if (mesh != null) RuntimeUtility.Destroy(mesh);
            if (surface != null) RuntimeUtility.Destroy(surface);
        }
    }
}
