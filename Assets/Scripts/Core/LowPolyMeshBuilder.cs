using System.Collections.Generic;
using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Assembles flat-shaded low-poly meshes from convex faces, chamfered
    /// boxes, tapered blocks and lathed bodies. One builder may fill several
    /// submeshes so a multi-material prop stays one mesh and one renderer
    /// instead of a pile of Unity primitives.
    /// </summary>
    public sealed class LowPolyMeshBuilder
    {
        private readonly List<Vector3>[] _vertices;
        private readonly List<Vector3>[] _normals;
        private readonly List<int>[] _triangles;

        public LowPolyMeshBuilder(int submeshCount)
        {
            submeshCount = Mathf.Max(1, submeshCount);
            _vertices = new List<Vector3>[submeshCount];
            _normals = new List<Vector3>[submeshCount];
            _triangles = new List<int>[submeshCount];
            for (int i = 0; i < submeshCount; i++)
            {
                _vertices[i] = new List<Vector3>();
                _normals[i] = new List<Vector3>();
                _triangles[i] = new List<int>();
            }
        }

        public void AddTriangle(int submesh, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude < 1e-12f)
            {
                return;
            }

            normal.Normalize();
            List<Vector3> vertices = _vertices[submesh];
            List<Vector3> normals = _normals[submesh];
            List<int> triangles = _triangles[submesh];
            int index = vertices.Count;

            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            normals.Add(normal);
            normals.Add(normal);
            normals.Add(normal);
            triangles.Add(index);
            triangles.Add(index + 1);
            triangles.Add(index + 2);
        }

        /// <summary>
        /// Adds a convex polygon face, flipping its winding when the computed
        /// normal points toward <paramref name="inside"/> instead of away.
        /// </summary>
        public void AddConvexPolygon(int submesh, Vector3[] points, Vector3 inside)
        {
            if (points == null || points.Length < 3)
            {
                return;
            }

            Vector3 normal = Vector3.Cross(points[1] - points[0], points[2] - points[0]);
            if (normal.sqrMagnitude < 1e-12f)
            {
                return;
            }

            Vector3 centroid = Vector3.zero;
            for (int i = 0; i < points.Length; i++)
            {
                centroid += points[i];
            }

            centroid /= points.Length;
            bool flip = Vector3.Dot(normal, centroid - inside) < 0f;
            for (int i = 1; i < points.Length - 1; i++)
            {
                if (flip)
                {
                    AddTriangle(submesh, points[0], points[i + 1], points[i]);
                }
                else
                {
                    AddTriangle(submesh, points[0], points[i], points[i + 1]);
                }
            }
        }

        public void AddBox(int submesh, Vector3 center, Vector3 size, Quaternion rotation)
        {
            Vector3 h = size * 0.5f;
            Vector3 p000 = center + rotation * new Vector3(-h.x, -h.y, -h.z);
            Vector3 p100 = center + rotation * new Vector3(h.x, -h.y, -h.z);
            Vector3 p010 = center + rotation * new Vector3(-h.x, h.y, -h.z);
            Vector3 p110 = center + rotation * new Vector3(h.x, h.y, -h.z);
            Vector3 p001 = center + rotation * new Vector3(-h.x, -h.y, h.z);
            Vector3 p101 = center + rotation * new Vector3(h.x, -h.y, h.z);
            Vector3 p011 = center + rotation * new Vector3(-h.x, h.y, h.z);
            Vector3 p111 = center + rotation * new Vector3(h.x, h.y, h.z);

            AddConvexPolygon(submesh, new[] { p000, p100, p110, p010 }, center);
            AddConvexPolygon(submesh, new[] { p001, p101, p111, p011 }, center);
            AddConvexPolygon(submesh, new[] { p000, p100, p101, p001 }, center);
            AddConvexPolygon(submesh, new[] { p010, p110, p111, p011 }, center);
            AddConvexPolygon(submesh, new[] { p000, p010, p011, p001 }, center);
            AddConvexPolygon(submesh, new[] { p100, p110, p111, p101 }, center);
        }

        /// <summary>
        /// A box with all six faces inset and twelve beveled edges plus eight
        /// corner triangles: soft low-poly edges without smoothing normals.
        /// </summary>
        public void AddChamferedBox(
            int submesh,
            Vector3 center,
            Vector3 size,
            Quaternion rotation,
            float bevel)
        {
            float hx = size.x * 0.5f;
            float hy = size.y * 0.5f;
            float hz = size.z * 0.5f;
            float c = Mathf.Min(bevel, Mathf.Min(hx, Mathf.Min(hy, hz)) * 0.45f);
            if (c <= 0.0001f)
            {
                AddBox(submesh, center, size, rotation);
                return;
            }

            Vector3 P(float x, float y, float z) => center + rotation * new Vector3(x, y, z);

            // Six main faces, inset by the bevel on every edge.
            AddConvexPolygon(submesh, new[]
            {
                P(hx, -hy + c, -hz + c), P(hx, hy - c, -hz + c),
                P(hx, hy - c, hz - c), P(hx, -hy + c, hz - c)
            }, center);
            AddConvexPolygon(submesh, new[]
            {
                P(-hx, -hy + c, -hz + c), P(-hx, hy - c, -hz + c),
                P(-hx, hy - c, hz - c), P(-hx, -hy + c, hz - c)
            }, center);
            AddConvexPolygon(submesh, new[]
            {
                P(-hx + c, hy, -hz + c), P(hx - c, hy, -hz + c),
                P(hx - c, hy, hz - c), P(-hx + c, hy, hz - c)
            }, center);
            AddConvexPolygon(submesh, new[]
            {
                P(-hx + c, -hy, -hz + c), P(hx - c, -hy, -hz + c),
                P(hx - c, -hy, hz - c), P(-hx + c, -hy, hz - c)
            }, center);
            AddConvexPolygon(submesh, new[]
            {
                P(-hx + c, -hy + c, hz), P(hx - c, -hy + c, hz),
                P(hx - c, hy - c, hz), P(-hx + c, hy - c, hz)
            }, center);
            AddConvexPolygon(submesh, new[]
            {
                P(-hx + c, -hy + c, -hz), P(hx - c, -hy + c, -hz),
                P(hx - c, hy - c, -hz), P(-hx + c, hy - c, -hz)
            }, center);

            // Twelve edge bevels.
            for (int sy = -1; sy <= 1; sy += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    AddConvexPolygon(submesh, new[]
                    {
                        P(-hx + c, sy * hy, sz * (hz - c)),
                        P(hx - c, sy * hy, sz * (hz - c)),
                        P(hx - c, sy * (hy - c), sz * hz),
                        P(-hx + c, sy * (hy - c), sz * hz)
                    }, center);
                }
            }

            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    AddConvexPolygon(submesh, new[]
                    {
                        P(sx * hx, -hy + c, sz * (hz - c)),
                        P(sx * hx, hy - c, sz * (hz - c)),
                        P(sx * (hx - c), hy - c, sz * hz),
                        P(sx * (hx - c), -hy + c, sz * hz)
                    }, center);
                }
            }

            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    AddConvexPolygon(submesh, new[]
                    {
                        P(sx * hx, sy * (hy - c), -hz + c),
                        P(sx * hx, sy * (hy - c), hz - c),
                        P(sx * (hx - c), sy * hy, hz - c),
                        P(sx * (hx - c), sy * hy, -hz + c)
                    }, center);
                }
            }

            // Eight corner facets.
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        AddConvexPolygon(submesh, new[]
                        {
                            P(sx * hx, sy * (hy - c), sz * (hz - c)),
                            P(sx * (hx - c), sy * hy, sz * (hz - c)),
                            P(sx * (hx - c), sy * (hy - c), sz * hz)
                        }, center);
                    }
                }
            }
        }

        /// <summary>
        /// Four-sided tapered block along local +Y: fence posts, sign posts and
        /// pyramid caps. The top can shrink to a tiny square for a point.
        /// </summary>
        public void AddTaperedBlock(
            int submesh,
            Vector3 basePosition,
            float height,
            Vector2 bottomSize,
            Vector2 topSize,
            Quaternion rotation)
        {
            Vector3 center = basePosition + rotation * new Vector3(0f, height * 0.5f, 0f);
            float bx = bottomSize.x * 0.5f;
            float bz = bottomSize.y * 0.5f;
            float tx = topSize.x * 0.5f;
            float tz = topSize.y * 0.5f;

            Vector3 b00 = basePosition + rotation * new Vector3(-bx, 0f, -bz);
            Vector3 b10 = basePosition + rotation * new Vector3(bx, 0f, -bz);
            Vector3 b11 = basePosition + rotation * new Vector3(bx, 0f, bz);
            Vector3 b01 = basePosition + rotation * new Vector3(-bx, 0f, bz);
            Vector3 t00 = basePosition + rotation * new Vector3(-tx, height, -tz);
            Vector3 t10 = basePosition + rotation * new Vector3(tx, height, -tz);
            Vector3 t11 = basePosition + rotation * new Vector3(tx, height, tz);
            Vector3 t01 = basePosition + rotation * new Vector3(-tx, height, tz);

            AddConvexPolygon(submesh, new[] { b00, b10, b11, b01 }, center);
            AddConvexPolygon(submesh, new[] { t00, t10, t11, t01 }, center);
            AddConvexPolygon(submesh, new[] { b00, b10, t10, t00 }, center);
            AddConvexPolygon(submesh, new[] { b10, b11, t11, t10 }, center);
            AddConvexPolygon(submesh, new[] { b11, b01, t01, t11 }, center);
            AddConvexPolygon(submesh, new[] { b01, b00, t00, t01 }, center);
        }

        /// <summary>
        /// Faceted lathe around local +Y. Ring heights ascend from the bottom
        /// to the top; caps close the first and last rings as flat fans.
        /// </summary>
        public void AddLathe(
            int submesh,
            Vector3 center,
            Quaternion rotation,
            float[] ringHeights,
            float[] ringRadii,
            int segments,
            bool caps)
        {
            if (ringHeights == null || ringRadii == null)
            {
                return;
            }

            int ringCount = Mathf.Min(ringHeights.Length, ringRadii.Length);
            if (ringCount < 2)
            {
                return;
            }

            segments = Mathf.Max(3, segments);
            var loops = new Vector3[ringCount][];
            for (int r = 0; r < ringCount; r++)
            {
                loops[r] = new Vector3[segments];
                for (int i = 0; i < segments; i++)
                {
                    float angle = Mathf.PI * 2f * i / segments;
                    Vector3 local = new Vector3(
                        Mathf.Cos(angle) * ringRadii[r],
                        ringHeights[r],
                        Mathf.Sin(angle) * ringRadii[r]);
                    loops[r][i] = center + rotation * local;
                }
            }

            for (int r = 0; r < ringCount - 1; r++)
            {
                float midHeight = (ringHeights[r] + ringHeights[r + 1]) * 0.5f;
                Vector3 axisCenter = center + rotation * new Vector3(0f, midHeight, 0f);
                for (int i = 0; i < segments; i++)
                {
                    int next = (i + 1) % segments;
                    AddConvexPolygon(submesh, new[]
                    {
                        loops[r][i], loops[r][next],
                        loops[r + 1][next], loops[r + 1][i]
                    }, axisCenter);
                }
            }

            if (caps)
            {
                float minHeight = ringHeights[0];
                float maxHeight = ringHeights[0];
                for (int r = 1; r < ringCount; r++)
                {
                    minHeight = Mathf.Min(minHeight, ringHeights[r]);
                    maxHeight = Mathf.Max(maxHeight, ringHeights[r]);
                }

                Vector3 inside = center + rotation * new Vector3(0f, (minHeight + maxHeight) * 0.5f, 0f);
                AddConvexPolygon(submesh, loops[0], inside);
                AddConvexPolygon(submesh, loops[ringCount - 1], inside);
            }
        }

        public Mesh Build(string name)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            int submeshCount = _vertices.Length;
            var triangles = new List<int>[submeshCount];

            for (int s = 0; s < submeshCount; s++)
            {
                int offset = vertices.Count;
                vertices.AddRange(_vertices[s]);
                normals.AddRange(_normals[s]);
                triangles[s] = new List<int>(_triangles[s].Count);
                for (int i = 0; i < _triangles[s].Count; i++)
                {
                    triangles[s].Add(_triangles[s][i] + offset);
                }
            }

            var mesh = new Mesh
            {
                name = name
            };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.subMeshCount = submeshCount;
            for (int s = 0; s < submeshCount; s++)
            {
                mesh.SetTriangles(triangles[s], s);
            }

            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
