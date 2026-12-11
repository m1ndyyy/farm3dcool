using System.Collections.Generic;
using Farm3D.Core;
using UnityEngine;

namespace Farm3D.Fields
{
    /// <summary>
    /// Builds the low-poly plants that grow over sown cells. The old version
    /// only re-tinted the ground texture, so a sown field looked empty until
    /// harvest. Every plant is a single-material mesh rooted at the origin and
    /// growing along +Y, so a growth stage can be scaled up without any extra
    /// bookkeeping.
    /// </summary>
    public enum CropShape
    {
        Wheat,
        Barley,
        Oats,
        Corn,
        Sorghum,
        Canola,
        Soy,
        Beet,
        Sunflower,
        Tuft
    }

    /// <summary>
    /// Small mesh concatenation helper: adds transformed copies of primitive
    /// meshes into one flat-shaded mesh.
    /// </summary>
    internal sealed class MeshBuilder
    {
        private readonly List<Vector3> _vertices = new List<Vector3>(512);
        private readonly List<Vector3> _normals = new List<Vector3>(512);
        private readonly List<int> _triangles = new List<int>(768);

        public int VertexCount => _vertices.Count;

        public void Add(Mesh source, Matrix4x4 matrix)
        {
            if (source == null)
            {
                return;
            }

            Vector3[] points = source.vertices;
            Vector3[] normals = source.normals;
            int[] triangles = source.triangles;
            if (points == null || triangles == null)
            {
                return;
            }

            int offset = _vertices.Count;

            for (int i = 0; i < points.Length; i++)
            {
                _vertices.Add(matrix.MultiplyPoint3x4(points[i]));
                _normals.Add(
                    i < normals.Length
                        ? matrix.MultiplyVector(normals[i]).normalized
                        : Vector3.up);
            }

            for (int i = 0; i < triangles.Length; i += 3)
            {
                _triangles.Add(offset + triangles[i]);
                _triangles.Add(offset + triangles[i + 1]);
                _triangles.Add(offset + triangles[i + 2]);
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

    public static class CropMeshFactory
    {
        /// <summary>
        /// Maps a crop id to the plant shape used to draw it. The shapes differ
        /// in silhouette as well as color, so crops stay readable from a
        /// distance even before the stage colors turn gold.
        /// </summary>
        public static CropShape ShapeFor(string cropId)
        {
            switch (cropId)
            {
                case "barley":
                    return CropShape.Barley;

                case "oats":
                    return CropShape.Oats;

                case "corn":
                    return CropShape.Corn;

                case "sorghum":
                    return CropShape.Sorghum;

                case "canola":
                    return CropShape.Canola;

                case "soy":
                    return CropShape.Soy;

                case "beet":
                    return CropShape.Beet;

                case "sunflower":
                    return CropShape.Sunflower;

                case "grass":
                    return CropShape.Tuft;

                default:
                    return CropShape.Wheat;
            }
        }

        /// <summary>
        /// Height in meters of a fully grown plant, used both by the visualizer
        /// and by the smoke test.
        /// </summary>
        public static float FullHeight(CropShape shape)
        {
            switch (shape)
            {
                case CropShape.Corn:
                    return 2.3f;

                case CropShape.Sorghum:
                    return 2.1f;

                case CropShape.Sunflower:
                    return 2f;

                case CropShape.Canola:
                    return 1.2f;

                case CropShape.Barley:
                    return 1.2f;

                case CropShape.Wheat:
                    return 1.05f;

                case CropShape.Oats:
                    return 0.95f;

                case CropShape.Soy:
                    return 0.7f;

                case CropShape.Beet:
                    return 0.6f;

                case CropShape.Tuft:
                    return 0.35f;

                default:
                    return 1f;
            }
        }

        public static Mesh Build(CropShape shape)
        {
            switch (shape)
            {
                case CropShape.Barley:
                    return BuildBarley();

                case CropShape.Oats:
                    return BuildOats();

                case CropShape.Corn:
                    return BuildCorn();

                case CropShape.Sorghum:
                    return BuildSorghum();

                case CropShape.Canola:
                    return BuildCanola();

                case CropShape.Soy:
                    return BuildSoy();

                case CropShape.Beet:
                    return BuildBeet();

                case CropShape.Sunflower:
                    return BuildSunflower();

                case CropShape.Tuft:
                    return BuildTuft();

                default:
                    return BuildWheat();
            }
        }

        private static Mesh BuildWheat()
        {
            var builder = new MeshBuilder();
            Mesh stem = LowPolyMesh.CreateCylinder(0.022f, 0.85f, 4);
            Mesh head = LowPolyMesh.CreateCone(0.06f, 0.24f, 5);
            Mesh awn = LowPolyMesh.CreateCone(0.012f, 0.18f, 3);

            for (int i = 0; i < 3; i++)
            {
                float angle = (Mathf.PI * 2f * i) / 3f;
                Vector3 basePoint = new Vector3(Mathf.Cos(angle) * 0.05f, 0f, Mathf.Sin(angle) * 0.05f);
                float height = 0.8f + i * 0.1f;

                builder.Add(stem, Matrix4x4.TRS(
                    basePoint + Vector3.up * height * 0.5f,
                    Quaternion.Euler(i * 3f - 3f, angle * Mathf.Rad2Deg, 0f),
                    Vector3.one * (height / 0.85f)));

                Vector3 headBase = basePoint + Vector3.up * height;
                builder.Add(head, Matrix4x4.TRS(
                    headBase,
                    Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f),
                    Vector3.one));

                // Short awns give wheat its compact, bearded ear.
                for (int j = 0; j < 3; j++)
                {
                    float spread = -26f + j * 26f;
                    builder.Add(awn, Matrix4x4.TRS(
                        headBase + Vector3.up * 0.19f,
                        Quaternion.Euler(0f, angle * Mathf.Rad2Deg, spread),
                        Vector3.one));
                }
            }

            RuntimeUtility.Destroy(stem);
            RuntimeUtility.Destroy(head);
            RuntimeUtility.Destroy(awn);
            return builder.Build("Crop Wheat");
        }

        private static Mesh BuildBarley()
        {
            var builder = new MeshBuilder();
            Mesh stem = LowPolyMesh.CreateCylinder(0.022f, 0.95f, 4);
            Mesh head = LowPolyMesh.CreateCone(0.045f, 0.3f, 5);
            Mesh awn = LowPolyMesh.CreateCone(0.009f, 0.36f, 3);

            for (int i = 0; i < 3; i++)
            {
                float angle = (Mathf.PI * 2f * i) / 3f;
                Vector3 basePoint = new Vector3(Mathf.Cos(angle) * 0.05f, 0f, Mathf.Sin(angle) * 0.05f);
                float height = 0.95f + i * 0.08f;
                float yaw = angle * Mathf.Rad2Deg;

                builder.Add(stem, Matrix4x4.TRS(
                    basePoint + Vector3.up * height * 0.5f,
                    Quaternion.Euler(i * 2f - 2f, yaw, 0f),
                    Vector3.one * (height / 0.95f)));

                Vector3 headBase = basePoint + Vector3.up * height;
                builder.Add(head, Matrix4x4.TRS(
                    headBase,
                    Quaternion.Euler(0f, yaw, 0f),
                    Vector3.one));

                // Barley is recognised by its long, bristly awns fanning out
                // above the ear.
                for (int j = 0; j < 5; j++)
                {
                    float spread = -38f + j * 19f;
                    builder.Add(awn, Matrix4x4.TRS(
                        headBase + Vector3.up * 0.24f,
                        Quaternion.Euler(0f, yaw, spread),
                        Vector3.one));
                }
            }

            RuntimeUtility.Destroy(stem);
            RuntimeUtility.Destroy(head);
            RuntimeUtility.Destroy(awn);
            return builder.Build("Crop Barley");
        }

        private static Mesh BuildOats()
        {
            var builder = new MeshBuilder();
            Mesh stem = LowPolyMesh.CreateCylinder(0.02f, 0.8f, 4);
            Mesh grain = LowPolyMesh.CreateIcosahedron(0.045f);

            for (int i = 0; i < 3; i++)
            {
                float angle = (Mathf.PI * 2f * i) / 3f;
                Vector3 basePoint = new Vector3(Mathf.Cos(angle) * 0.055f, 0f, Mathf.Sin(angle) * 0.055f);
                float height = 0.8f + i * 0.07f;

                builder.Add(stem, Matrix4x4.TRS(
                    basePoint + Vector3.up * height * 0.5f,
                    Quaternion.Euler(i * 4f - 4f, angle * Mathf.Rad2Deg, 0f),
                    Vector3.one * (height / 0.8f)));

                // Oats carry a loose, drooping panicle instead of a compact
                // ear: a small cluster of grains at the tip.
                Vector3 top = basePoint + Vector3.up * height;
                for (int j = 0; j < 5; j++)
                {
                    float around = angle + j * 1.256f;
                    float droop = 0.02f + (j % 2) * 0.05f;
                    builder.Add(grain, Matrix4x4.TRS(
                        top + new Vector3(
                            Mathf.Cos(around) * (0.03f + droop),
                            -0.02f + (j == 0 ? 0.06f : 0f),
                            Mathf.Sin(around) * (0.03f + droop)),
                        Quaternion.identity,
                        new Vector3(0.8f, 1.35f, 0.8f)));
                }
            }

            RuntimeUtility.Destroy(stem);
            RuntimeUtility.Destroy(grain);
            return builder.Build("Crop Oats");
        }

        private static Mesh BuildCorn()
        {
            var builder = new MeshBuilder();
            Mesh stem = LowPolyMesh.CreateCylinder(0.045f, 2f, 5);
            Mesh leaf = LowPolyMesh.CreateCone(0.11f, 0.62f, 3);
            Mesh cob = LowPolyMesh.CreateCylinder(0.06f, 0.26f, 5);
            Mesh tassel = LowPolyMesh.CreateCone(0.1f, 0.24f, 5);

            builder.Add(stem, Matrix4x4.TRS(Vector3.up, Quaternion.identity, new Vector3(1f, 1.1f, 1f)));

            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f + 25f;
                float height = 0.45f + i * 0.38f;
                builder.Add(leaf, Matrix4x4.TRS(
                    Vector3.up * height,
                    Quaternion.Euler(0f, angle, 72f),
                    new Vector3(1f, 1f, 0.35f)));
            }

            builder.Add(cob, Matrix4x4.TRS(
                new Vector3(0.09f, 1.05f, 0f),
                Quaternion.Euler(0f, 0f, -18f),
                Vector3.one));

            builder.Add(tassel, Matrix4x4.TRS(
                Vector3.up * 2.2f,
                Quaternion.identity,
                new Vector3(0.7f, 1f, 0.7f)));

            RuntimeUtility.Destroy(stem);
            RuntimeUtility.Destroy(leaf);
            RuntimeUtility.Destroy(cob);
            RuntimeUtility.Destroy(tassel);
            return builder.Build("Crop Corn");
        }

        private static Mesh BuildSorghum()
        {
            var builder = new MeshBuilder();
            Mesh stem = LowPolyMesh.CreateCylinder(0.04f, 1.9f, 5);
            Mesh leaf = LowPolyMesh.CreateCone(0.12f, 0.55f, 3);
            Mesh panicle = LowPolyMesh.CreateCone(0.13f, 0.32f, 6);
            Mesh grain = LowPolyMesh.CreateIcosahedron(0.045f);

            builder.Add(stem, Matrix4x4.TRS(
                Vector3.up * 0.95f,
                Quaternion.identity,
                Vector3.one));

            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f + 40f;
                builder.Add(leaf, Matrix4x4.TRS(
                    Vector3.up * (0.5f + i * 0.36f),
                    Quaternion.Euler(0f, angle, 68f),
                    new Vector3(1f, 1f, 0.32f)));
            }

            // A dense panicle on top, unlike the side cob of maize.
            builder.Add(panicle, Matrix4x4.TRS(
                Vector3.up * 1.86f,
                Quaternion.identity,
                new Vector3(1f, 1f, 0.8f)));

            for (int i = 0; i < 7; i++)
            {
                float angle = i * 0.897f;
                builder.Add(grain, Matrix4x4.TRS(
                    new Vector3(
                        Mathf.Cos(angle) * 0.09f,
                        1.95f + (i % 3) * 0.055f,
                        Mathf.Sin(angle) * 0.09f),
                    Quaternion.identity,
                    Vector3.one));
            }

            RuntimeUtility.Destroy(stem);
            RuntimeUtility.Destroy(leaf);
            RuntimeUtility.Destroy(panicle);
            RuntimeUtility.Destroy(grain);
            return builder.Build("Crop Sorghum");
        }

        private static Mesh BuildCanola()
        {
            var builder = new MeshBuilder();
            Mesh stem = LowPolyMesh.CreateCylinder(0.022f, 0.85f, 4);
            Mesh leaf = LowPolyMesh.CreateCone(0.09f, 0.3f, 3);
            Mesh flower = LowPolyMesh.CreateIcosahedron(0.065f);

            for (int i = 0; i < 3; i++)
            {
                float angle = i * 2.094f;
                Vector3 root = new Vector3(
                    Mathf.Cos(angle) * 0.04f,
                    0f,
                    Mathf.Sin(angle) * 0.04f);
                float height = 0.85f + i * 0.1f;
                float yaw = angle * Mathf.Rad2Deg;

                builder.Add(stem, Matrix4x4.TRS(
                    root + Vector3.up * height * 0.5f,
                    Quaternion.Euler(0f, yaw, i * 3f - 3f),
                    Vector3.one * (height / 0.85f)));

                builder.Add(leaf, Matrix4x4.TRS(
                    root + Vector3.up * 0.3f,
                    Quaternion.Euler(0f, yaw + 90f, 66f),
                    new Vector3(1f, 1f, 0.3f)));

                Vector3 top = root + Vector3.up * height;
                for (int j = 0; j < 4; j++)
                {
                    float around = angle + j * 1.57f;
                    builder.Add(flower, Matrix4x4.TRS(
                        top + new Vector3(
                            Mathf.Cos(around) * 0.07f,
                            0.03f + (j % 2) * 0.06f,
                            Mathf.Sin(around) * 0.07f),
                        Quaternion.identity,
                        new Vector3(1f, 0.8f, 1f)));
                }
            }

            RuntimeUtility.Destroy(stem);
            RuntimeUtility.Destroy(leaf);
            RuntimeUtility.Destroy(flower);
            return builder.Build("Crop Canola");
        }

        private static Mesh BuildSoy()
        {
            var builder = new MeshBuilder();
            Mesh stem = LowPolyMesh.CreateCylinder(0.025f, 0.5f, 4);
            Mesh leaf = LowPolyMesh.CreateCone(0.13f, 0.34f, 3);
            Mesh pod = LowPolyMesh.CreateCylinder(0.022f, 0.16f, 4);

            builder.Add(stem, Matrix4x4.TRS(
                Vector3.up * 0.25f,
                Quaternion.identity,
                Vector3.one));

            // Branching stems make a low, bushy plant instead of a cereal.
            for (int i = 0; i < 3; i++)
            {
                float angle = i * 2.094f;
                builder.Add(stem, Matrix4x4.TRS(
                    new Vector3(
                        Mathf.Cos(angle) * 0.07f,
                        0.25f,
                        Mathf.Sin(angle) * 0.07f),
                    Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 26f),
                    new Vector3(0.8f, 0.7f, 0.8f)));
            }

            for (int i = 0; i < 5; i++)
            {
                float angle = i * 1.256f + 0.4f;
                builder.Add(leaf, Matrix4x4.TRS(
                    Vector3.up * (0.2f + (i % 3) * 0.1f),
                    Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 58f),
                    new Vector3(1f, 1f, 0.28f)));
            }

            for (int i = 0; i < 4; i++)
            {
                float angle = i * 1.57f + 0.2f;
                builder.Add(pod, Matrix4x4.TRS(
                    new Vector3(
                        Mathf.Cos(angle) * 0.11f,
                        0.18f + (i % 2) * 0.12f,
                        Mathf.Sin(angle) * 0.11f),
                    Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 72f),
                    Vector3.one));
            }

            RuntimeUtility.Destroy(stem);
            RuntimeUtility.Destroy(leaf);
            RuntimeUtility.Destroy(pod);
            return builder.Build("Crop Soy");
        }

        private static Mesh BuildBeet()
        {
            var builder = new MeshBuilder();
            Mesh leaf = LowPolyMesh.CreateCone(0.2f, 0.56f, 3);
            Mesh crown = LowPolyMesh.CreateIcosahedron(0.11f);

            builder.Add(crown, Matrix4x4.TRS(
                new Vector3(0f, 0.04f, 0f),
                Quaternion.identity,
                new Vector3(1f, 0.55f, 1f)));

            // Sugar beet grows as a wide rosette of leaves with no tall stem.
            for (int i = 0; i < 7; i++)
            {
                float angle = i * 0.897f;
                builder.Add(leaf, Matrix4x4.TRS(
                    new Vector3(
                        Mathf.Cos(angle) * 0.06f,
                        0.02f,
                        Mathf.Sin(angle) * 0.06f),
                    Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 64f),
                    new Vector3(1f, 1f, 0.38f)));
            }

            RuntimeUtility.Destroy(leaf);
            RuntimeUtility.Destroy(crown);
            return builder.Build("Crop Beet");
        }

        private static Mesh BuildSunflower()
        {
            var builder = new MeshBuilder();
            Mesh stem = LowPolyMesh.CreateCylinder(0.04f, 1.7f, 5);
            Mesh leaf = LowPolyMesh.CreateCone(0.16f, 0.5f, 3);
            Mesh disc = LowPolyMesh.CreateCylinder(0.22f, 0.07f, 8);

            builder.Add(stem, Matrix4x4.TRS(Vector3.up * 0.85f, Quaternion.identity, Vector3.one));
            builder.Add(disc, Matrix4x4.TRS(
                Vector3.up * 1.74f,
                Quaternion.Euler(78f, 0f, 0f),
                Vector3.one));

            for (int i = 0; i < 3; i++)
            {
                builder.Add(leaf, Matrix4x4.TRS(
                    Vector3.up * (0.5f + i * 0.42f),
                    Quaternion.Euler(0f, i * 137f, 74f),
                    new Vector3(1f, 1f, 0.3f)));
            }

            RuntimeUtility.Destroy(stem);
            RuntimeUtility.Destroy(leaf);
            RuntimeUtility.Destroy(disc);
            return builder.Build("Crop Sunflower");
        }

        private static Mesh BuildTuft()
        {
            var builder = new MeshBuilder();
            Mesh blade = LowPolyMesh.CreateCone(0.05f, 0.34f, 3);

            for (int i = 0; i < 5; i++)
            {
                float angle = (Mathf.PI * 2f * i) / 5f;
                builder.Add(blade, Matrix4x4.TRS(
                    new Vector3(Mathf.Cos(angle) * 0.07f, 0.16f, Mathf.Sin(angle) * 0.07f),
                    Quaternion.Euler(Mathf.Cos(angle) * 22f, angle * Mathf.Rad2Deg, Mathf.Sin(angle) * -22f),
                    new Vector3(1f, 1f + i * 0.06f, 0.4f)));
            }

            RuntimeUtility.Destroy(blade);
            return builder.Build("Crop Tuft");
        }
    }
}
