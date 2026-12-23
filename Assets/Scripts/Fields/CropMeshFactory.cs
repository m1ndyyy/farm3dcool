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
        Potato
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

            Matrix4x4 normalMatrix = matrix.inverse.transpose;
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
                        ? normalMatrix.MultiplyVector(normals[i]).normalized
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

        // A folded blade with a rising base, curved midrib and drooping tip.
        // Each face has a reverse winding for viewing the underside from a cab.
        public void Leaf(Vector3 root, float yaw, float length, float rise, float drop, float width, int slot)
        {
            Quaternion turn = Quaternion.Euler(0, yaw, 0);
            Vector3 forward = turn * Vector3.forward;
            Vector3 side = turn * Vector3.right;
            Vector3 left = root, mid = root, right = root;
            for (int i = 1; i <= 4; i++)
            {
                float t = i * .25f;
                float spread = i == 4 ? 0f : width * (i == 1 ? .75f : i == 2 ? 1f : .65f);
                Vector3 ridge = root + forward * (length * t)
                    + Vector3.up * (rise * t * (2f - t) - drop * t * t * t);
                Vector3 edge = ridge - Vector3.up * (spread * .28f);
                Vector3 a = edge - side * spread, b = edge + side * spread;
                if (i > 1)
                {
                    Face(left, a, mid, slot);
                    Face(mid, b, right, slot);
                }
                if (i < 4)
                {
                    Face(mid, a, ridge, slot);
                    Face(mid, ridge, b, slot);
                }
                left = a;
                right = b;
                mid = ridge;
            }
        }

        private void Face(Vector3 a, Vector3 b, Vector3 c, int slot)
        {
            int start = _vertices.Count;
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
            Vector2 uv = new Vector2((slot + .5f) / CropMeshFactory.PaletteSlots, .5f);
            _vertices.Add(a); _vertices.Add(b); _vertices.Add(c);
            _vertices.Add(c); _vertices.Add(b); _vertices.Add(a);
            for (int i = 0; i < 6; i++)
            {
                _normals.Add(i < 3 ? normal : -normal);
                _uvs.Add(uv);
                _triangles.Add(start + i);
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

                case "grass": // Persistent crop key used by existing saves and the market.
                    return CropShape.Potato;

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

                case CropShape.Potato:
                    return 0.64f;

                default:
                    return 1f;
            }
        }

        public static Mesh Build(CropShape shape)
        {
            switch (shape)
            {
                case CropShape.Barley:
                case CropShape.Oats:
                    return BuildCereal(shape);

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

                case CropShape.Potato:
                    return BuildPotato();

                default:
                    return BuildCereal(CropShape.Wheat);
            }
        }

        // One instanced tile per harvested cell. Short, uneven stalks retain
        // their drill rows and can be drawn without individual GameObjects.
        public static Mesh BuildStubble()
        {
            var builder = new MeshBuilder();
            Mesh straw = LowPolyMesh.CreateCylinder(.017f, 1f, 3);
            for (int x = 0; x < 6; x++)
            for (int z = 0; z < 12; z++)
            {
                int seed = x * 37 + z * 17 + x * z;
                float height = .09f + seed % 9 * .013f;
                Vector3 root = new Vector3((x + .5f) / 3f - 1f + (seed % 5 - 2) * .019f,
                    0, (z + .5f) / 6f - 1f);
                Quaternion lean = Quaternion.Euler(seed % 27 - 13, seed * 31, seed % 39 - 19);
                builder.Add(straw, Matrix4x4.TRS(root + lean * Vector3.up * (height * .5f),
                    lean, new Vector3(1, height, 1)), SlotStem);
            }
            RuntimeUtility.Destroy(straw);
            return builder.Build("Cut stems");
        }

        public static Mesh BuildCereal(CropShape shape, bool shoots = false)
        {
            var builder = new MeshBuilder();
            bool barley = shape == CropShape.Barley;
            bool oats = shape == CropShape.Oats;
            Mesh straw = LowPolyMesh.CreateCylinder(.011f, 1f, 3);
            Mesh grain = shoots ? null : LowPolyMesh.CreateIcosahedron(1f);
            Mesh awn = barley && !shoots ? LowPolyMesh.CreateCone(.006f, 1f, 3) : null;

            // Limit each drill station to a few stems so adjacent heads stay distinct.
            int count = oats || barley ? 2 : 3;
            float headHeight = barley ? .43f : oats ? .28f : .23f;
            for (int i = 0; i < count; i++)
            {
                float yaw = 23f + i * (360f / count);
                Quaternion turn = Quaternion.Euler(0, yaw, 0);
                Vector3 root = turn * Vector3.forward * .076f;
                float height = (FullHeight(shape) - headHeight) * (1f - .063f * i);
                Vector3 top = root + Vector3.up * height;
                builder.Add(straw, Matrix4x4.TRS(root + Vector3.up * (height * .5f),
                    turn, new Vector3(1, height, 1)), SlotStem);
                builder.Leaf(root + Vector3.up * (height * .35f), yaw, .135f, .22f, .065f, .024f, SlotFoliage);
                builder.Leaf(root + Vector3.up * (height * .66f), yaw + 162, .108f, .17f, .035f, .018f, SlotFoliage);
                if (shoots)
                {
                    builder.Leaf(top, yaw, .09f, .29f, .02f, .024f, SlotFoliage);
                    continue;
                }

                if (oats)
                {
                    // A central rachis with separate drooping grains on slender branches.
                    builder.Add(straw, Matrix4x4.TRS(top + Vector3.up * .136f,
                        turn, new Vector3(.65f, .272f, .65f)), SlotStem);
                    for (int j = 0; j < 5; j++)
                    {
                        Vector3 joint = top + Vector3.up * (.048f * j);
                        Quaternion branch = Quaternion.Euler(0, yaw + 137.5f * j, 0);
                        Vector3 reach = branch * new Vector3(0, .079f, .113f - j * .018f);
                        builder.Add(straw, Matrix4x4.TRS(joint + reach * .5f,
                            Quaternion.FromToRotation(Vector3.up, reach),
                            new Vector3(.5f, reach.magnitude, .5f)), SlotStem);
                        Quaternion hang = branch * Quaternion.Euler(152, 0, 0);
                        builder.Add(grain, Matrix4x4.TRS(joint + reach + hang * Vector3.up * .045f,
                            hang, new Vector3(.029f, .061f, .024f)), SlotAccent);
                    }
                    continue;
                }

                // Wheat has paired plump kernels. Barley leans and fans long awns
                // out from each pair of narrow spikelets.
                Quaternion axis = barley ? Quaternion.Euler(27, 0, 0) : turn * Quaternion.Euler(6, 0, 0);
                builder.Add(straw, Matrix4x4.TRS(top + axis * Vector3.up * .097f,
                    axis, new Vector3(1, .194f, 1)), SlotDark);
                for (int row = 0; row < 4; row++)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float spread = (barley ? .014f : .024f) * (1f - row * .10f);
                        Vector3 center = top + axis * new Vector3(side * spread, .032f + row * .049f, 0);
                        Quaternion tilt = axis * Quaternion.Euler(0, 0, -side * (barley ? 12 : 27));
                        builder.Add(grain, Matrix4x4.TRS(center, tilt, barley
                            ? new Vector3(.019f,.049f,.024f) : new Vector3(.028f,.048f,.036f)),
                            row % 2 == 0 ? SlotDark : SlotAccent);
                        if (barley)
                        {
                            builder.Add(awn, Matrix4x4.TRS(center + tilt * Vector3.up * .03f,
                                axis * Quaternion.Euler(row * 5 - 8, 0, -side * (18 - row * 4)),
                                new Vector3(1, .25f, 1)), SlotAccent);
                        }
                    }
                }
            }

            RuntimeUtility.Destroy(straw);
            if (grain != null) RuntimeUtility.Destroy(grain);
            if (awn != null) RuntimeUtility.Destroy(awn);
            return builder.Build(shoots ? "Cereal shoots" : "Crop " + shape);
        }

        public static Mesh BuildCorn(bool young = false)
        {
            var builder = new MeshBuilder();
            Mesh stalk = LowPolyMesh.CreateCylinder(.035f, 1.94f, 6);
            builder.Add(stalk, Matrix4x4.Translate(Vector3.up * .97f), SlotStem);
            RuntimeUtility.Destroy(stalk);
            for (int i = 0; i < 8; i++)
            {
                float t = i / 7f;
                float yaw = (i % 2) * 180f + i * 7f;
                builder.Leaf(Vector3.up * (.24f + i * .224f), yaw,
                    .49f - .19f * t, .29f + .16f * t, .37f - .29f * t,
                    .095f - .023f * t, i % 3 == 0 ? SlotDark : SlotFoliage);
            }
            if (young) return builder.Build("Corn shoots");

            // A continuous ridged ear avoids stacking separate kernel meshes.
            var cob = new LowPolyMeshBuilder(1);
            cob.AddLathe(0, Vector3.zero, Quaternion.identity,
                new[] { .09f, .14f, .19f, .205f, .26f, .275f, .33f, .345f, .39f, .43f },
                new[] { .061f, .088f, .091f, .083f, .09f, .081f, .085f, .078f, .073f, .044f },
                7, true);
            Mesh ear = cob.Build("Maize ear");
            Mesh husk = LowPolyMesh.CreateCylinder(.074f, .123f, 7);
            Mesh silk = LowPolyMesh.CreateCone(.029f, .067f, 5);
            for (int i = 0; i < 2; i++)
            {
                float yaw = 105f + i * 180f;
                Quaternion turn = Quaternion.Euler(0, yaw, 0);
                Quaternion rotation = turn * Quaternion.Euler(29, 0, 0);
                Vector3 along = rotation * Vector3.up;
                Vector3 root = Vector3.up * (.79f + i * .37f) + turn * Vector3.forward * .026f;
                builder.Add(husk, Matrix4x4.TRS(root + along * .0615f, rotation, Vector3.one), SlotDark);
                builder.Add(ear, Matrix4x4.TRS(root, rotation, Vector3.one), SlotAccent);
                builder.Add(silk, Matrix4x4.TRS(root + along * .427f, rotation, Vector3.one), SlotStem);
                builder.Leaf(root, yaw, .27f, .25f, .11f, .055f, SlotStem);
            }
            RuntimeUtility.Destroy(husk);
            RuntimeUtility.Destroy(ear);
            RuntimeUtility.Destroy(silk);
            Mesh spike = LowPolyMesh.CreateCone(.022f, .34f, 4);
            for (int i = 0; i < 6; i++)
            {
                builder.Add(spike, Matrix4x4.TRS(Vector3.up * 1.925f,
                    Quaternion.Euler(0, i * 72f, i == 0 ? 0 : 30),
                    i == 0 ? Vector3.one : Vector3.one * .72f), SlotStem);
            }
            RuntimeUtility.Destroy(spike);
            return builder.Build("Crop Corn");
        }

        private static Mesh BuildSorghum()
        {
            var builder = new MeshBuilder();
            Mesh stem = LowPolyMesh.CreateCylinder(0.038f, 1.9f, 4);
            Mesh panicle = LowPolyMesh.CreateIcosahedron(.104f);
            Mesh bud = LowPolyMesh.CreateIcosahedron(.057f);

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
                    builder.Leaf(root + Vector3.up * ((.5f + i * .34f) * heightScale),
                        angle, .29f, .27f, .19f, .055f, SlotFoliage);
                }

                // A dense warm panicle on top, unlike the side cob of maize.
                Vector3 top = root + Vector3.up * (1.86f * heightScale);
                builder.Add(panicle, Matrix4x4.TRS(
                    top + Vector3.up * .136f,
                    Quaternion.identity,
                    new Vector3(1f, 1.94f * heightScale, .95f)), SlotAccent);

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
                    builder.Leaf(root + Vector3.up * (height * (.55f + j * .28f)),
                        leafAngle * Mathf.Rad2Deg, .185f, .12f, .075f, .078f, SlotFoliage);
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
            RuntimeUtility.Destroy(pod);
            return builder.Build("Crop Soy");
        }

        private static Mesh BuildBeet()
        {
            var builder = new MeshBuilder();
            Mesh root = LowPolyMesh.CreateIcosahedron(0.20f);

            // Sugar beet is read by its swollen crimson root shoulder sitting
            // half above the soil; the palette's accent column colours only
            // this bulb while the rosette keeps the crop's foliage colour.
            builder.Add(root, Matrix4x4.TRS(
                new Vector3(0f, 0.07f, 0f),
                Quaternion.identity,
                new Vector3(1.05f, 0.92f, 1.05f)), SlotAccent);

            for (int i = 0; i < 9; i++)
            {
                bool center = i >= 6;
                builder.Leaf(Vector3.up * .19f, i * 137.5f, center ? .16f : .34f,
                    center ? .38f : .24f, center ? .03f : .19f, .102f, center ? SlotStem : SlotFoliage);
            }
            RuntimeUtility.Destroy(root);
            return builder.Build("Crop Beet");
        }

        private static Mesh BuildSunflower()
        {
            var builder = new MeshBuilder();
            Mesh stem = LowPolyMesh.CreateCylinder(0.05f, 1.64f, 6);
            Mesh disc = LowPolyMesh.CreateCylinder(0.165f, 0.10f, 10);
            Mesh dome = LowPolyMesh.CreateIcosahedron(0.14f);
            Mesh petal = LowPolyMesh.CreateCone(0.075f, 0.21f, 3);

            builder.Add(stem, Matrix4x4.TRS(
                Vector3.up * 0.82f,
                Quaternion.identity,
                Vector3.one), SlotStem);

            for (int i = 0; i < 6; i++)
                builder.Leaf(Vector3.up * (.28f + i * .205f), i * 137.5f,
                    .34f - i * .016f, .16f, .23f, .117f, SlotFoliage);

            // The flower head is a large dark seed disc surrounded by a full
            // ring of bright ray petals, tilted up and forward so the face
            // reads from the farm camera instead of a thin edge-on coin.
            Quaternion headRotation = Quaternion.Euler(35f, 0f, 0f);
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
            RuntimeUtility.Destroy(disc);
            RuntimeUtility.Destroy(dome);
            RuntimeUtility.Destroy(petal);
            return builder.Build("Crop Sunflower");
        }

        private static Mesh BuildPotato()
        {
            var builder = new MeshBuilder();
            Mesh stem = LowPolyMesh.CreateCylinder(.015f, 1f, 4);
            Mesh oval = LowPolyMesh.CreateIcosahedron(1f);
            for (int i = 0; i < 4; i++)
            {
                float yaw = i * 137.5f;
                Quaternion turn = Quaternion.Euler(0, yaw, 0);
                Quaternion lean = turn * Quaternion.Euler(i == 0 ? 6 : 24, 0, 0);
                Vector3 tip = lean * Vector3.up * (.58f - i * .052f);
                builder.Add(stem, Matrix4x4.TRS(tip * .5f, lean,
                    new Vector3(1, tip.magnitude, 1)), SlotStem);
                for (int j = 0; j < 3; j++)
                {
                    float angle = yaw + j * 122f;
                    Vector3 joint = tip * (.43f + j * .23f);
                    builder.Leaf(joint, angle, .205f, .103f, .111f, .091f,
                        j == 0 ? SlotStem : SlotFoliage);
                }
                if (i < 2)
                {
                    for (int petal = 0; petal < 5; petal++)
                    {
                        Quaternion rotation = Quaternion.Euler(0, yaw + petal * 72, 0);
                        builder.Add(oval, Matrix4x4.TRS(tip + rotation * Vector3.forward * .046f,
                            rotation, new Vector3(.035f, .021f, .048f)), SlotAccent);
                    }
                    builder.Add(oval, Matrix4x4.TRS(tip + Vector3.up * .016f,
                        Quaternion.identity, Vector3.one * .029f), SlotDark);
                }
                Vector3 tuber = turn * new Vector3(0, .013f, .14f);
                builder.Add(oval, Matrix4x4.TRS(tuber, turn,
                    new Vector3(.099f, .073f, .069f)), SlotDark);
            }
            RuntimeUtility.Destroy(stem);
            RuntimeUtility.Destroy(oval);
            return builder.Build("Crop Potato");
        }
    }
}
