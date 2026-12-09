using System.Collections.Generic;
using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Tiny flat-shaded meshes used by the procedural trees and rocks.
    /// </summary>
    public static class LowPolyMesh
    {
        public static Mesh CreateIcosahedron(float radius)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] points =
            {
                new Vector3(-1f, t, 0f), new Vector3(1f, t, 0f),
                new Vector3(-1f, -t, 0f), new Vector3(1f, -t, 0f),
                new Vector3(0f, -1f, t), new Vector3(0f, 1f, t),
                new Vector3(0f, -1f, -t), new Vector3(0f, 1f, -t),
                new Vector3(t, 0f, -1f), new Vector3(t, 0f, 1f),
                new Vector3(-t, 0f, -1f), new Vector3(-t, 0f, 1f)
            };

            int[] faces =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
                1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
                4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };

            for (int i = 0; i < points.Length; i++)
            {
                points[i] = points[i].normalized * radius;
            }

            return BuildFlatMesh("Icosahedron", points, faces);
        }

        public static Mesh CreateCone(float radius, float height, int segments)
        {
            segments = Mathf.Max(3, segments);
            var points = new List<Vector3>(segments + 2);
            var faces = new List<int>(segments * 6);

            points.Add(new Vector3(0f, height, 0f));
            for (int i = 0; i < segments; i++)
            {
                float angle = (Mathf.PI * 2f * i) / segments;
                points.Add(new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
            }

            points.Add(Vector3.zero);

            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                faces.Add(0);
                faces.Add(1 + next);
                faces.Add(1 + i);

                faces.Add(segments + 1);
                faces.Add(1 + i);
                faces.Add(1 + next);
            }

            return BuildFlatMesh("Cone", points.ToArray(), faces.ToArray());
        }

        public static Mesh CreateCylinder(float radius, float height, int segments)
        {
            segments = Mathf.Max(3, segments);
            float half = height * 0.5f;
            var points = new List<Vector3>(segments * 2 + 2);
            var faces = new List<int>(segments * 12);

            for (int i = 0; i < segments; i++)
            {
                float angle = (Mathf.PI * 2f * i) / segments;
                points.Add(new Vector3(Mathf.Cos(angle) * radius, -half, Mathf.Sin(angle) * radius));
            }

            for (int i = 0; i < segments; i++)
            {
                float angle = (Mathf.PI * 2f * i) / segments;
                points.Add(new Vector3(Mathf.Cos(angle) * radius, half, Mathf.Sin(angle) * radius));
            }

            int bottomCenter = points.Count;
            points.Add(new Vector3(0f, -half, 0f));
            int topCenter = points.Count;
            points.Add(new Vector3(0f, half, 0f));

            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                int top = segments + i;
                int topNext = segments + next;

                faces.Add(i);
                faces.Add(top);
                faces.Add(next);

                faces.Add(next);
                faces.Add(top);
                faces.Add(topNext);

                faces.Add(bottomCenter);
                faces.Add(i);
                faces.Add(next);

                faces.Add(topCenter);
                faces.Add(topNext);
                faces.Add(top);
            }

            return BuildFlatMesh("Cylinder", points.ToArray(), faces.ToArray());
        }

        private static Mesh BuildFlatMesh(string name, Vector3[] points, int[] faces)
        {
            var vertices = new Vector3[faces.Length];
            var normals = new Vector3[faces.Length];
            var triangles = new int[faces.Length];

            for (int i = 0; i < faces.Length; i += 3)
            {
                Vector3 a = points[faces[i]];
                Vector3 b = points[faces[i + 1]];
                Vector3 c = points[faces[i + 2]];
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;

                vertices[i] = a;
                vertices[i + 1] = b;
                vertices[i + 2] = c;
                normals[i] = normal;
                normals[i + 1] = normal;
                normals[i + 2] = normal;
                triangles[i] = i;
                triangles[i + 1] = i + 1;
                triangles[i + 2] = i + 2;
            }

            var mesh = new Mesh
            {
                name = name
            };

            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
