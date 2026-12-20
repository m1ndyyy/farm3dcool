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
    /// meshes into one flat-shaded mesh. Every added part stamps the UVs of
    /// one palette column, so a single material can colour leaves, stems and
    /// heads differently without splitting the mesh into submeshes.
    /// </summary>
    internal sealed class MeshBuilder
    {
        private readonly List<Vector3> _vertices = new List<Vector3>(512);
        private readonly List<Vector3> _normals = new List<Vector3>(512);
        private readonly List<Vector2> _uvs = new List<Vector2>(512);
        private readonly List<int> _triangles = new List<int>(768);

        public int VertexCount => _vertices.Count;

        public void Add(Mesh source, Matrix4x4 matrix, int paletteSlot)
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
            var uv = new Vector2(
                (Mathf.Clamp(paletteSlot, 0, CropMeshFactory.PaletteSlots - 1) + 0.5f)
                / CropMeshFactory.PaletteSlots,
                0.5f);

            for (int i = 0; i < points.Length; i++)
            {
                _vertices.Add(matrix.MultiplyPoint3x4(points[i]));
                _normals.Add(
                    i < normals.Length
                        ? matrix.MultiplyVector(normals[i]).normalized
                        : Vector3.up);
                _uvs.Add(uv);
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
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    public static class CropMeshFactory
    {
        /// <summary>
        /// Palette columns baked into a crop material's tiny 4x1 lookup
        /// texture: foliage, crop accent (cob/petals/root), dark accent
        /// (flower centre) and a shaded stem.
        /// </summary>
        public const int PaletteSlots = 4;
        public const int SlotFoliage = 0;
        public const int SlotAccent = 1;
        public const int SlotDark = 2;
        public const int SlotStem = 3;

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
            Mesh stem = LowPolyMesh.CreateCylinder(0.018f, 0.85f, 3);
            Mesh head = LowPolyMesh.CreateCone(0.055f, 0.24f, 4);
            Mesh awn = LowPolyMesh.CreateCone(0.012f, 0.18f, 3);

            // A dense seven-stalk clump instead of three isolated stalks, so
            // a field built from these clumps covers the ground like a crop.
            const int stalks = 7;
            for (int i = 0; i < stalks; i++)
            {
                float angle = i * 2.399963f + 0.35f;
                float radius = 0.03f + (i / (float)(stalks - 1)) * 0.15f;
                Vector3 root = new Vector3(
                    Mathf.Cos(angle) * radius,
                    0f,
                    Mathf.Sin(angle) * radius);
                float height = 0.82f + ((i * 37) % 24) * 0.01f;
                float yaw = angle * Mathf.Rad2Deg + 90f;
                float lean = ((i % 3) - 1) * 4f;

                Quaternion stemRotation = Quaternion.Euler(lean, yaw, lean * 0.5f);
                builder.Add(stem, Matrix4x4.TRS(
                    root + Vector3.up * (height * 0.5f),
                    stemRotation,
                    new Vector3(1f, height / 0.85f, 1f)), SlotStem);

                Vector3 top = root
                              + Vector3.up * (height * 0.5f)
                              + stemRotation * new Vector3(0f, height * 0.5f, 0f);
                builder.Add(head, Matrix4x4.TRS(
                    top,
                    Quaternion.Euler(0f, yaw, 0f),
                    Vector3.one), SlotAccent);

                // Paired awns give wheat its compact, bearded ear.
                builder.Add(awn, Matrix4x4.TRS(
                    top + Vector3.up * 0.19f,
                    Quaternion.Euler(0f, yaw, -16f),
                    Vector3.one), SlotAccent);
                builder.Add(awn, Matrix4x4.TRS(
                    top + Vector3.up * 0.19f,
                    Quaternion.Euler(0f, yaw, 16f),
                    Vector3.one), SlotAccent);
            }

            RuntimeUtility.Destroy(stem);
            RuntimeUtility.Destroy(head);
            RuntimeUtility.Destroy(awn);
            return builder.Build("Crop Wheat");
        }

        private static Mesh BuildBarley()
        {
            var builder = new MeshBuilder();
            Mesh stem = LowPolyMesh.CreateCylinder(0.018f, 0.95f, 3);
            Mesh head = LowPolyMesh.CreateCone(0.045f, 0.3f, 4);
            Mesh awn = LowPolyMesh.CreateCone(0.009f, 0.36f, 3);

            const int stalks = 7;
            for (int i = 0; i < stalks; i++)
            {
                float angle = i * 2.399963f + 0.9f;
                float radius = 0.03f + (i / (float)(stalks - 1)) * 0.14f;
                Vector3 root = new Vector3(
                    Mathf.Cos(angle) * radius,
                    0f,
                    Mathf.Sin(angle) * radius);
                float height = 0.9f + ((i * 41) % 28) * 0.01f;
                float yaw = angle * Mathf.Rad2Deg;
                float lean = ((i % 3) - 1) * 3.5f;

                Quaternion stemRotation = Quaternion.Euler(lean, yaw, lean * 0.5f);
                builder.Add(stem, Matrix4x4.TRS(
                    root + Vector3.up * (height * 0.5f),
                    stemRotation,
                    new Vector3(1f, height / 0.95f, 1f)), SlotStem);

                Vector3 top = root
                              + Vector3.up * (height * 0.5f)
                              + stemRotation * new Vector3(0f, height * 0.5f, 0f);
                builder.Add(head, Matrix4x4.TRS(
                    top,
                    Quaternion.Euler(0f, yaw, 0f),
                    Vector3.one), SlotAccent);

                // Barley is recognised by its long, bristly awns fanning out
                // above the ear.
                builder.Add(awn, Matrix4x4.TRS(
                    top + Vector3.up * 0.24f,
                    Quaternion.Euler(0f, yaw, -26f),
                    Vector3.one), SlotAccent);
                builder.Add(awn, Matrix4x4.TRS(
                    top + Vector3.up * 0.24f,
                    Quaternion.Euler(0f, yaw, 26f),
                    Vector3.one), SlotAccent);
            }

            RuntimeUtility.Destroy(stem);
            RuntimeUtility.Destroy(head);
            RuntimeUtility.Destroy(awn);
            return builder.Build("Crop Barley");
        }

        private static Mesh BuildOats()
        {
            var builder = new MeshBuilder();
            Mesh stem = LowPolyMesh.CreateCylinder(0.017f, 0.8f, 3);
            Mesh grain = LowPolyMesh.CreateCone(0.035f, 0.14f, 3);

            const int stalks = 7;
            for (int i = 0; i < stalks; i++)
            {
                float angle = i * 2.399963f + 1.5f;
                float radius = 0.03f + (i / (float)(stalks - 1)) * 0.14f;
                Vector3 root = new Vector3(
                    Mathf.Cos(angle) * radius,
                    0f,
                    Mathf.Sin(angle) * radius);
                float height = 0.78f + ((i * 43) % 20) * 0.01f;

                builder.Add(stem, Matrix4x4.TRS(
                    root + Vector3.up * (height * 0.5f),
                    Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f),
                    new Vector3(1f, height / 0.8f, 1f)), SlotStem);

                // Oats carry a loose, drooping panicle instead of a compact
                // ear: a small cluster of grain cones at the tip.
                Vector3 top = root + Vector3.up * height;
                for (int j = 0; j < 3; j++)
                {
                    float around = angle + j * 2.094f;
                    float tilt = 52f + (j % 2) * 10f;
                    Vector3 offset = new Vector3(
                        Mathf.Cos(around) * 0.07f,
                        j == 0 ? 0.03f : -0.015f,
                        Mathf.Sin(around) * 0.07f);
                    builder.Add(grain, Matrix4x4.TRS(
                        top + offset,
                        Quaternion.Euler(
                            Mathf.Sin(around) * tilt,
                            0f,
                            -Mathf.Cos(around) * tilt),
                        new Vector3(1f, 1.15f, 0.8f)), SlotAccent);
                }
            }

            RuntimeUtility.Destroy(stem);
            RuntimeUtility.Destroy(grain);
            return builder.Build("Crop Oats");
        }

        private static Mesh BuildCorn()
        {
            var builder = new MeshBuilder();
            Mesh stalk = LowPolyMesh.CreateCylinder(0.055f, 1.96f, 6);
            Mesh leaf = LowPolyMesh.CreateCone(0.15f, 0.82f, 3);
            Mesh cob = LowPolyMesh.CreateCylinder(0.085f, 0.30f, 6);
            Mesh cobTip = LowPolyMesh.CreateCone(0.078f, 0.10f, 6);
            Mesh husk = LowPolyMesh.CreateCone(0.10f, 0.20f, 3);
            Mesh tasselSpike = LowPolyMesh.CreateCone(0.04f, 0.31f, 4);
            Mesh tasselBranch = LowPolyMesh.CreateCone(0.03f, 0.26f, 3);

            builder.Add(stalk, Matrix4x4.TRS(
                Vector3.up * 0.98f,
                Quaternion.identity,
                Vector3.one), SlotStem);

            // Broad arching blades spiral around the stalk: the wide tangent
            // scale keeps them readable as maize leaves from the farm camera
            // instead of thin vertical fins.
            const int leaves = 7;
            for (int i = 0; i < leaves; i++)
            {
                float angle = i * 57.5f + 18f;
                float attachY = 0.28f + i * 0.235f;
                float lengthScale = 1.05f - i * 0.055f;
                float tilt = 72f - i * 2.2f;
                builder.Add(leaf, Matrix4x4.TRS(
                    Vector3.up * attachY,
                    Quaternion.Euler(0f, angle, tilt),
                    new Vector3(0.22f, lengthScale, 1.18f)), SlotFoliage);
            }

            // Two golden ears on opposite sides, wrapped in a short green
            // husk at the base so the cobs read against the stalk.
            for (int i = 0; i < 2; i++)
            {
                float angle = 28f + i * 174f;
                float attachY = 0.94f + i * 0.26f;
                float cobScale = i == 0 ? 1f : 0.86f;
                Quaternion rotation = Quaternion.Euler(0f, angle, 24f);
                Vector3 rootPos = new Vector3(0f, attachY, 0f);
                Vector3 along = rotation * Vector3.up;

                builder.Add(husk, Matrix4x4.TRS(
                    rootPos,
                    rotation,
                    new Vector3(0.85f, cobScale, 1f)), SlotFoliage);
                builder.Add(cob, Matrix4x4.TRS(
                    rootPos + along * (0.15f * cobScale),
                    rotation,
                    new Vector3(1f, cobScale, 1f)), SlotAccent);
                builder.Add(cobTip, Matrix4x4.TRS(
                    rootPos + along * (0.30f * cobScale),
                    rotation,
                    new Vector3(1f, cobScale, 1f)), SlotAccent);
            }

            // Branching golden tassel at the crown, a silhouette no other
            // crop in the catalog has.
            Vector3 tasselRoot = Vector3.up * 1.94f;
            builder.Add(tasselSpike, Matrix4x4.TRS(
                tasselRoot,
                Quaternion.identity,
                Vector3.one), SlotAccent);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f + 25f;
                builder.Add(tasselBranch, Matrix4x4.TRS(
                    tasselRoot + Vector3.up * 0.02f,
                    Quaternion.Euler(0f, angle, 34f),
                    Vector3.one), SlotAccent);
            }

            RuntimeUtility.Destroy(stalk);
            RuntimeUtility.Destroy(leaf);
            RuntimeUtility.Destroy(cob);
            RuntimeUtility.Destroy(cobTip);
            RuntimeUtility.Destroy(husk);
            RuntimeUtility.Destroy(tasselSpike);
            RuntimeUtility.Destroy(tasselBranch);
            return builder.Build("Crop Corn");
        }

        private static Mesh BuildSorghum()
        {
            var builder = new MeshBuilder();
            Mesh stem = LowPolyMesh.CreateCylinder(0.038f, 1.9f, 4);
            Mesh leaf = LowPolyMesh.CreateCone(0.13f, 0.55f, 3);
            Mesh panicle = LowPolyMesh.CreateCone(0.14f, 0.32f, 5);
            Mesh bud = LowPolyMesh.CreateCone(0.045f, 0.16f, 3);

            // Two stalks per clump give sorghum a fuller, tillering stand.
            for (int stalk = 0; stalk < 2; stalk++)
            {
                float heightScale = stalk == 0 ? 1f : 0.82f;
                Vector3 root = stalk == 0
                    ? new Vector3(-0.04f, 0f, 0.02f)
                    : new Vector3(0.07f, 0f, -0.04f);
                float yawOffset = stalk * 45f;

                builder.Add(stem, Matrix4x4.TRS(
                    root + Vector3.up * (0.95f * heightScale),
                    Quaternion.identity,
                    new Vector3(1f, heightScale, 1f)), SlotStem);

                for (int i = 0; i < 4; i++)
                {
                    float angle = yawOffset + i * 90f + 40f;
                    builder.Add(leaf, Matrix4x4.TRS(
                        root + Vector3.up * ((0.5f + i * 0.34f) * heightScale),
                        Quaternion.Euler(0f, angle, 68f),
                        new Vector3(0.24f, heightScale, 1.14f)), SlotFoliage);
                }

                // A dense warm panicle on top, unlike the side cob of maize.
                Vector3 top = root + Vector3.up * (1.86f * heightScale);
                builder.Add(panicle, Matrix4x4.TRS(
                    top,
                    Quaternion.identity,
                    new Vector3(1f, heightScale, 0.8f)), SlotAccent);

                for (int i = 0; i < 4; i++)
                {
                    float angle = i * 1.571f + stalk * 0.8f;
                    builder.Add(bud, Matrix4x4.TRS(
                        top + new Vector3(
                            Mathf.Cos(angle) * 0.09f,
                            0.1f + (i % 2) * 0.06f,
                            Mathf.Sin(angle) * 0.09f),
                        Quaternion.Euler(
                            Mathf.Sin(angle) * 30f,
                            0f,
                            -Mathf.Cos(angle) * 30f),
                        Vector3.one), SlotAccent);
                }
            }

            RuntimeUtility.Destroy(stem);
            RuntimeUtility.Destroy(leaf);
            RuntimeUtility.Destroy(panicle);
            RuntimeUtility.Destroy(bud);
            return builder.Build("Crop Sorghum");
        }

        private static Mesh BuildCanola()
        {
            var builder = new MeshBuilder();
            Mesh stem = LowPolyMesh.CreateCylinder(0.018f, 0.85f, 3);
            Mesh leaf = LowPolyMesh.CreateCone(0.09f, 0.3f, 3);
            Mesh flower = LowPolyMesh.CreateIcosahedron(0.07f);

            const int stalks = 5;
            for (int i = 0; i < stalks; i++)
            {
                float angle = i * 2.399963f + 0.5f;
                float radius = 0.03f + (i / (float)(stalks - 1)) * 0.13f;
                Vector3 root = new Vector3(
                    Mathf.Cos(angle) * radius,
                    0f,
                    Mathf.Sin(angle) * radius);
                float height = 0.84f + ((i * 31) % 28) * 0.01f;
                float yaw = angle * Mathf.Rad2Deg;
                float lean = ((i % 3) - 1) * 4f;

                Quaternion stemRotation = Quaternion.Euler(lean, yaw, lean * 0.5f);
                builder.Add(stem, Matrix4x4.TRS(
                    root + Vector3.up * (height * 0.5f),
                    stemRotation,
                    new Vector3(1f, height / 0.85f, 1f)), SlotStem);

                for (int j = 0; j < 2; j++)
                {
                    builder.Add(leaf, Matrix4x4.TRS(
                        root + Vector3.up * (height * (0.32f + j * 0.24f)),
                        Quaternion.Euler(0f, yaw + 90f + j * 180f, 64f),
                        new Vector3(0.28f, 1f, 1.18f)), SlotFoliage);
                }

                Vector3 top = root
                              + Vector3.up * (height * 0.5f)
                              + stemRotation * new Vector3(0f, height * 0.5f, 0f);
                builder.Add(flower, Matrix4x4.TRS(
                    top + Vector3.up * 0.05f,
                    Quaternion.identity,
                    new Vector3(1f, 0.8f, 1f)), SlotAccent);
            }

            RuntimeUtility.Destroy(stem);
            RuntimeUtility.Destroy(leaf);
            RuntimeUtility.Destroy(flower);
            return builder.Build("Crop Canola");
        }

        private static Mesh BuildSoy()
        {
            var builder = new MeshBuilder();
            Mesh stem = LowPolyMesh.CreateCylinder(0.02f, 0.5f, 3);
            Mesh leaf = LowPolyMesh.CreateCone(0.1f, 0.28f, 3);
            Mesh pod = LowPolyMesh.CreateCone(0.03f, 0.15f, 3);

            const int stems = 5;
            for (int i = 0; i < stems; i++)
            {
                float angle = i * 2.399963f + 0.2f;
                float radius = 0.03f + (i / (float)(stems - 1)) * 0.12f;
                Vector3 root = new Vector3(
                    Mathf.Cos(angle) * radius,
                    0f,
                    Mathf.Sin(angle) * radius);
                float height = 0.42f + ((i * 29) % 20) * 0.01f;
                const float tilt = 10f;

                builder.Add(stem, Matrix4x4.TRS(
                    root + Vector3.up * (height * 0.5f),
                    Quaternion.Euler(
                        Mathf.Sin(angle) * tilt,
                        0f,
                        -Mathf.Cos(angle) * tilt),
                    new Vector3(1f, height / 0.5f, 1f)), SlotStem);

                // Branching broad leaves make a low, bushy plant instead of a
                // cereal, with pale pods hanging near the stem.
                for (int j = 0; j < 2; j++)
                {
                    float leafAngle = angle + j * Mathf.PI + 0.6f;
                    float leafTilt = 58f + j * 8f;
                    builder.Add(leaf, Matrix4x4.TRS(
                        root + Vector3.up * (height * (0.55f + j * 0.28f)),
                        Quaternion.Euler(
                            Mathf.Sin(leafAngle) * leafTilt,
                            0f,
                            -Mathf.Cos(leafAngle) * leafTilt),
                        new Vector3(0.26f, 1f, 1.15f)), SlotFoliage);
                }

                for (int j = 0; j < 2; j++)
                {
                    float podAngle = angle + j * 2.094f + 1f;
                    builder.Add(pod, Matrix4x4.TRS(
                        root + Vector3.up * (height * 0.35f)
                             + new Vector3(
                                 Mathf.Cos(podAngle) * 0.06f,
                                 0f,
                                 Mathf.Sin(podAngle) * 0.06f),
                        Quaternion.Euler(
                            Mathf.Sin(podAngle) * 68f,
                            0f,
                            -Mathf.Cos(podAngle) * 68f),
                        Vector3.one), SlotAccent);
                }
            }

            RuntimeUtility.Destroy(stem);
            RuntimeUtility.Destroy(leaf);
            RuntimeUtility.Destroy(pod);
            return builder.Build("Crop Soy");
        }

        private static Mesh BuildBeet()
        {
            var builder = new MeshBuilder();
            Mesh root = LowPolyMesh.CreateIcosahedron(0.20f);
            Mesh leaf = LowPolyMesh.CreateCone(0.14f, 0.40f, 4);

            // Sugar beet is read by its swollen crimson root shoulder sitting
            // half above the soil; the palette's accent column colours only
            // this bulb while the rosette keeps the crop's foliage colour.
            builder.Add(root, Matrix4x4.TRS(
                new Vector3(0f, 0.07f, 0f),
                Quaternion.identity,
                new Vector3(1.05f, 0.92f, 1.05f)), SlotAccent);

            // Outer ring of six broad, spreading leaves.
            const int outerLeaves = 6;
            for (int i = 0; i < outerLeaves; i++)
            {
                float yaw = i * 60f + 12f;
                float tilt = 60f + (i % 2) * 7f;
                float lengthScale = 0.94f + (i % 3) * 0.05f;
                Quaternion rotation = Quaternion.Euler(0f, yaw, tilt);
                Vector3 direction = rotation * Vector3.up;
                direction.y = 0f;
                direction = direction.sqrMagnitude > 0.0001f
                    ? direction.normalized
                    : Vector3.forward;

                builder.Add(leaf, Matrix4x4.TRS(
                    new Vector3(direction.x * 0.055f, 0.17f, direction.z * 0.055f),
                    rotation,
                    new Vector3(0.22f, lengthScale, 1.18f)), SlotFoliage);
            }

            // Upright inner rosette fills the crown and lifts the silhouette.
            const int innerLeaves = 4;
            for (int i = 0; i < innerLeaves; i++)
            {
                float yaw = i * 90f + 38f;
                float tilt = 32f + (i % 2) * 6f;
                float lengthScale = 1.0f + (i % 2) * 0.04f;
                Quaternion rotation = Quaternion.Euler(0f, yaw, tilt);
                Vector3 direction = rotation * Vector3.up;
                direction.y = 0f;
                direction = direction.sqrMagnitude > 0.0001f
                    ? direction.normalized
                    : Vector3.forward;

                builder.Add(leaf, Matrix4x4.TRS(
                    new Vector3(direction.x * 0.025f, 0.225f, direction.z * 0.025f),
                    rotation,
                    new Vector3(0.22f, lengthScale, 1.10f)), SlotFoliage);
            }

            RuntimeUtility.Destroy(root);
            RuntimeUtility.Destroy(leaf);
            return builder.Build("Crop Beet");
        }

        private static Mesh BuildSunflower()
        {
            var builder = new MeshBuilder();
            Mesh stem = LowPolyMesh.CreateCylinder(0.05f, 1.64f, 6);
            Mesh leaf = LowPolyMesh.CreateCone(0.15f, 0.48f, 4);
            Mesh disc = LowPolyMesh.CreateCylinder(0.165f, 0.10f, 10);
            Mesh dome = LowPolyMesh.CreateIcosahedron(0.14f);
            Mesh petal = LowPolyMesh.CreateCone(0.075f, 0.21f, 3);

            builder.Add(stem, Matrix4x4.TRS(
                Vector3.up * 0.82f,
                Quaternion.identity,
                Vector3.one), SlotStem);

            // Broad spiral leaves along the stalk.
            const int leaves = 6;
            for (int i = 0; i < leaves; i++)
            {
                float yaw = i * 137.5f + 20f;
                float attachY = 0.30f + i * 0.205f;
                float lengthScale = 1.08f - i * 0.04f;
                float tilt = 64f + (i % 2) * 5f;
                builder.Add(leaf, Matrix4x4.TRS(
                    Vector3.up * attachY,
                    Quaternion.Euler(0f, yaw, tilt),
                    new Vector3(0.22f, lengthScale, 1.16f)), SlotFoliage);
            }

            // The flower head is a large dark seed disc surrounded by a full
            // ring of bright ray petals, tilted up and forward so the face
            // reads from the farm camera instead of a thin edge-on coin.
            Quaternion headRotation = Quaternion.Euler(58f, 0f, 0f);
            Vector3 headCenter = new Vector3(0f, 1.63f, 0.04f);
            builder.Add(disc, Matrix4x4.TRS(
                headCenter,
                headRotation,
                Vector3.one), SlotDark);
            builder.Add(dome, Matrix4x4.TRS(
                headCenter + headRotation * new Vector3(0f, 0.055f, 0f),
                headRotation,
                new Vector3(1f, 0.34f, 1f)), SlotDark);

            const int petals = 14;
            for (int i = 0; i < petals; i++)
            {
                float angle = i * (360f / petals) + 8f;
                float lengthScale = i % 2 == 0 ? 1f : 0.90f;
                Quaternion radialRotation =
                    Quaternion.Euler(0f, angle, 0f) * Quaternion.Euler(90f, 0f, 0f);
                Vector3 radial = radialRotation * Vector3.up;
                Vector3 petalBase = headCenter + headRotation * (radial * 0.105f);

                builder.Add(petal, Matrix4x4.TRS(
                    petalBase,
                    headRotation * radialRotation,
                    new Vector3(1.12f, lengthScale, 0.26f)), SlotAccent);
            }

            RuntimeUtility.Destroy(stem);
            RuntimeUtility.Destroy(leaf);
            RuntimeUtility.Destroy(disc);
            RuntimeUtility.Destroy(dome);
            RuntimeUtility.Destroy(petal);
            return builder.Build("Crop Sunflower");
        }

        private static Mesh BuildTuft()
        {
            var builder = new MeshBuilder();
            Mesh blade = LowPolyMesh.CreateCone(0.05f, 0.36f, 3);

            const int blades = 8;
            for (int i = 0; i < blades; i++)
            {
                float angle = i * 2.399963f;
                float radius = 0.02f + (i / (float)(blades - 1)) * 0.14f;
                float heightScale = 0.85f + ((i * 23) % 20) * 0.01f;
                float tilt = 14f + (i % 3) * 6f;
                builder.Add(blade, Matrix4x4.TRS(
                    new Vector3(
                        Mathf.Cos(angle) * radius,
                        0.01f,
                        Mathf.Sin(angle) * radius),
                    Quaternion.Euler(
                        Mathf.Sin(angle) * tilt,
                        0f,
                        -Mathf.Cos(angle) * tilt),
                    new Vector3(1f, heightScale, 0.4f)), SlotFoliage);
            }

            RuntimeUtility.Destroy(blade);
            return builder.Build("Crop Tuft");
        }
    }
}
