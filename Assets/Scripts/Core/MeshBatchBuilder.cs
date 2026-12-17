using System.Collections.Generic;
using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Read-only copy of one source mesh so many transformed copies can be
    /// appended to a shared static batch without allocating on every add.
    /// </summary>
    internal sealed class MeshBatchSource
    {
        public readonly Vector3[] Vertices;
        public readonly Vector3[] Normals;
        public readonly int[] Triangles;

        public MeshBatchSource(Mesh mesh)
        {
            if (mesh == null)
            {
                Vertices = null;
                Normals = null;
                Triangles = null;
                return;
            }

            Vertices = mesh.vertices;
            Normals = mesh.normals;
            Triangles = mesh.triangles;
        }

        public bool IsValid => Vertices != null
                               && Vertices.Length > 0
                               && Triangles != null
                               && Triangles.Length > 0;
    }

    /// <summary>
    /// Concatenates transformed copies of low-poly meshes into one mesh.
    /// Normals use the inverse-transpose so non-uniformly scaled cones and
    /// crowns keep the lighting they had as individual renderers.
    /// </summary>
    internal sealed class MeshBatchBuilder
    {
        private readonly List<Vector3> _vertices = new List<Vector3>(1024);
        private readonly List<Vector3> _normals = new List<Vector3>(1024);
        private readonly List<int> _triangles = new List<int>(2048);

        public int VertexCount => _vertices.Count;

        public void Add(MeshBatchSource source, Matrix4x4 matrix)
        {
            if (source == null || !source.IsValid)
            {
                return;
            }

            int vertexCount = source.Vertices.Length;
            int normalCount = source.Normals != null ? source.Normals.Length : 0;
            Matrix4x4 normalMatrix = matrix.inverse.transpose;
            int offset = _vertices.Count;

            for (int i = 0; i < vertexCount; i++)
            {
                _vertices.Add(matrix.MultiplyPoint3x4(source.Vertices[i]));
                Vector3 normal = i < normalCount
                    ? normalMatrix.MultiplyVector(source.Normals[i]).normalized
                    : Vector3.up;
                _normals.Add(normal);
            }

            for (int i = 0; i < source.Triangles.Length; i++)
            {
                _triangles.Add(offset + source.Triangles[i]);
            }
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh
            {
                name = name
            };

            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
