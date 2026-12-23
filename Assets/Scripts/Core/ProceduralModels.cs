using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Core
{
    /// <summary>
    /// Code-built vehicle models that do not ship as FBX. The top-tier yellow
    /// combine is a distinct flagship machine: a longer and wider body, a
    /// sloped panoramic cab, a bigger grain tank with rails, a side unloading
    /// auger, an exhaust stack and a boarding ladder. The whole model is
    /// assembled from LowPolyMeshBuilder primitives into one multi-material
    /// mesh, so the wheel rig, the paint swap and the bounds collider keep
    /// working exactly like on the FBX models.
    /// </summary>
    public static class ProceduralModels
    {
        public const string CombineYellowPath = "Models/Vehicles/CombineYellow";

        private const int Paint = 0;
        private const int Dark = 1;
        private const int Metal = 2;
        private const int Glass = 3;
        private const int Tire = 4;

        private static Material _paintMaterial;
        private static Material _darkMaterial;
        private static Material _metalMaterial;
        private static Material _glassMaterial;
        private static Material _tireMaterial;

        private static Material PaintMaterial =>
            _paintMaterial ??= Create("Paint Body", new Color(0.95f, 0.76f, 0.19f), 0.25f, 0.35f);

        private static Material DarkMaterial =>
            _darkMaterial ??= Create("Dark Metal", new Color(0.10f, 0.11f, 0.12f), 0.70f, 0.20f);

        private static Material MetalMaterial =>
            _metalMaterial ??= Create("Metal", new Color(0.42f, 0.44f, 0.47f), 0.55f, 0.30f);

        private static Material GlassMaterial =>
            _glassMaterial ??= Create("Glass", new Color(0.16f, 0.34f, 0.42f), 0.25f, 0.10f);

        private static Material TireMaterial =>
            _tireMaterial ??= Create("Tire", new Color(0.035f, 0.035f, 0.04f), 0.95f, 0.0f);

        /// <summary>
        /// Builds the model for a procedural resource path. Returns null for
        /// anything else so the caller keeps its "model not found" warning.
        /// </summary>
        public static GameObject TryCreate(string resourcePath)
        {
            if (resourcePath == "Models/Vehicles/Lamba") return CreateLamba();
            if (string.Equals(resourcePath, CombineYellowPath, System.StringComparison.OrdinalIgnoreCase))
            {
                return CreateCombineYellow();
            }

            return null;
        }

        private static GameObject CreateLamba()
        {
            var b = new LowPolyMeshBuilder(7);
            var q = Quaternion.identity;
            // Low wedge nose, swept glass canopy, rear engine cover and wing.
            b.AddChamferedBox(Dark, new Vector3(0,.23f,0), new Vector3(2.04f,.16f,4.62f), q,.07f);
            b.AddChamferedBox(Paint, new Vector3(0,.48f,-.37f), new Vector3(2.01f,.51f,3.8f), q,.13f);
            b.AddChamferedBox(Paint, new Vector3(0,.51f,1.52f), new Vector3(1.96f,.39f,1.55f),
                Quaternion.Euler(10,0,0),.09f);
            b.AddTaperedBlock(Glass, new Vector3(0,.69f,-.09f),.51f,
                new Vector2(1.87f,2.77f),new Vector2(1.41f,1.02f),q);
            b.AddChamferedBox(Paint,new Vector3(0,1.2f,-.09f),new Vector3(1.46f,.07f,1.1f),q,.03f);
            for (int i=0; i<5; i++)
                b.AddBox(Dark,new Vector3(0,.76f,-1.37f-i*.14f),new Vector3(1.23f,.06f,.09f),q);
            foreach (int side in new[] {-1,1})
            {
                foreach (float z in new[] {-1.47f,1.45f})
                    AddWheel(b,new Vector3(side*.96f,.37f,z),.37f,.29f,.26f);
                b.AddBox(Dark,new Vector3(side*.53f,.84f,-2),new Vector3(.06f,.33f,.13f),q);
                b.AddBox(Dark,new Vector3(side*1.01f,.47f,-.68f),new Vector3(.05f,.31f,.68f),Quaternion.Euler(19,0,0));
                b.AddBox(Paint,new Vector3(side*.83f,.94f,-.78f),new Vector3(.11f,.66f,.19f),Quaternion.Euler(36,0,side*19));
                b.AddBox(Paint,new Vector3(side*1.03f,.87f,.52f),new Vector3(.27f,.10f,.16f),q);
                b.AddBox(5,new Vector3(side*.68f,.605f,2.04f),new Vector3(.48f,.05f,.12f),Quaternion.Euler(10,side*24,0));
                b.AddBox(6,new Vector3(side*.62f,.57f,-2.275f),new Vector3(.6f,.08f,.04f),q);
                b.AddBox(Metal,new Vector3(side*.38f,.31f,-2.31f),new Vector3(.26f,.13f,.12f),q);
            }
            b.AddBox(Dark,new Vector3(0,1f,-2),new Vector3(2.12f,.07f,.32f),Quaternion.Euler(-8,0,0));
            var car = new GameObject("Lamba V12");
            car.AddComponent<MeshFilter>().sharedMesh = b.Build("Lamba V12");
            car.AddComponent<MeshRenderer>().sharedMaterials = new[] {
                Create("Paint Citrus",new Color(.72f,.98f,.04f),.8f,.3f), DarkMaterial, MetalMaterial,
                GlassMaterial, TireMaterial, Create("LED",Color.white,.7f,0),Create("Tail",Color.red,.7f,0)
            };
            return car;
        }

        private static GameObject CreateCombineYellow()
        {
            var builder = new LowPolyMeshBuilder(5);
            Quaternion identity = Quaternion.identity;

            // Chassis and engine bay at the back of the machine.
            builder.AddChamferedBox(
                Dark, new Vector3(0f, 0.95f, -0.2f), new Vector3(2.6f, 0.35f, 6.6f), identity, 0.05f);
            builder.AddChamferedBox(
                Dark, new Vector3(0f, 1.95f, -3.35f), new Vector3(2.35f, 1.15f, 1.1f), identity, 0.06f);
            builder.AddBox(Metal, new Vector3(0f, 1.95f, -3.93f), new Vector3(2.0f, 0.85f, 0.07f), identity);
            builder.AddBox(Dark, new Vector3(0f, 2.45f, -3.35f), new Vector3(2.45f, 0.12f, 1.2f), identity);

            // Exhaust stack rising behind the cab.
            builder.AddLathe(
                Dark, new Vector3(0.98f, 3.75f, -2.75f), identity,
                new[] { -0.7f, 0.7f }, new[] { 0.1f, 0.1f }, 8, true);
            builder.AddLathe(
                Dark, new Vector3(0.98f, 4.5f, -2.75f), identity,
                new[] { -0.08f, 0.08f }, new[] { 0.14f, 0.14f }, 8, true);

            // Main body with a sloped hood over the engine deck.
            builder.AddChamferedBox(
                Paint, new Vector3(0f, 1.8f, -0.3f), new Vector3(3.0f, 1.4f, 5.5f), identity, 0.09f);
            builder.AddChamferedBox(
                Paint, new Vector3(0f, 2.6f, -2.3f), new Vector3(2.7f, 0.5f, 1.5f), identity, 0.08f);

            // Grain tank with a lid and side rails.
            builder.AddChamferedBox(
                Paint, new Vector3(0f, 2.85f, -1.6f), new Vector3(2.75f, 0.9f, 2.7f), identity, 0.07f);
            builder.AddBox(Dark, new Vector3(0f, 3.32f, -1.6f), new Vector3(2.85f, 0.08f, 2.8f), identity);
            builder.AddBox(Dark, new Vector3(-1.4f, 3.45f, -1.6f), new Vector3(0.06f, 0.3f, 2.6f), identity);
            builder.AddBox(Dark, new Vector3(1.4f, 3.45f, -1.6f), new Vector3(0.06f, 0.3f, 2.6f), identity);

            // Cab: base, sloped windshield, side and rear glass, roof and visor.
            builder.AddChamferedBox(
                Paint, new Vector3(0f, 2.6f, 1.55f), new Vector3(2.1f, 1.5f, 1.6f), identity, 0.06f);
            Quaternion slope = Quaternion.Euler(-18f, 0f, 0f);
            builder.AddBox(Glass, new Vector3(0f, 3.15f, 2.42f), new Vector3(1.9f, 1.0f, 0.08f), slope);
            builder.AddBox(Glass, new Vector3(-1.06f, 3.05f, 1.6f), new Vector3(0.07f, 0.85f, 1.25f), identity);
            builder.AddBox(Glass, new Vector3(1.06f, 3.05f, 1.6f), new Vector3(0.07f, 0.85f, 1.25f), identity);
            builder.AddBox(Glass, new Vector3(0f, 3.05f, 0.92f), new Vector3(1.85f, 0.8f, 0.07f), identity);
            builder.AddChamferedBox(
                Dark, new Vector3(0f, 3.85f, 1.6f), new Vector3(2.2f, 0.14f, 1.95f), identity, 0.05f);
            builder.AddChamferedBox(
                Paint, new Vector3(0f, 3.5f, 2.5f), new Vector3(2.15f, 0.13f, 0.55f), slope, 0.04f);

            // Unloading auger folded along the right flank.
            builder.AddLathe(
                Paint, new Vector3(2.15f, 3.2f, -1.1f), Quaternion.Euler(0f, 0f, 90f),
                new[] { -1.3f, 1.3f }, new[] { 0.17f, 0.17f }, 10, true);
            builder.AddLathe(
                Dark, new Vector3(3.5f, 2.95f, -1.1f), identity,
                new[] { -0.25f, 0.25f }, new[] { 0.2f, 0.2f }, 8, true);

            // Boarding ladder on the left side of the cab.
            builder.AddBox(Metal, new Vector3(-1.62f, 1.4f, 1.15f), new Vector3(0.06f, 0.06f, 0.6f), identity);
            builder.AddBox(Metal, new Vector3(-1.62f, 1.9f, 1.15f), new Vector3(0.06f, 0.06f, 0.6f), identity);
            builder.AddBox(Metal, new Vector3(-1.62f, 2.4f, 1.15f), new Vector3(0.06f, 0.06f, 0.6f), identity);
            builder.AddBox(Metal, new Vector3(-1.62f, 1.9f, 0.8f), new Vector3(0.05f, 1.5f, 0.05f), identity);
            builder.AddBox(Metal, new Vector3(-1.62f, 1.9f, 1.5f), new Vector3(0.05f, 1.5f, 0.05f), identity);

            // Wheels: a big front pair and a smaller rear pair, both on the X axis.
            AddWheel(builder, new Vector3(-1.65f, 1.05f, 1.5f), 1.05f, 0.68f, 0.42f);
            AddWheel(builder, new Vector3(1.65f, 1.05f, 1.5f), 1.05f, 0.68f, 0.42f);
            AddWheel(builder, new Vector3(-1.45f, 0.78f, -2.8f), 0.78f, 0.5f, 0.28f);
            AddWheel(builder, new Vector3(1.45f, 0.78f, -2.8f), 0.78f, 0.5f, 0.28f);

            Mesh mesh = builder.Build("Combine Yellow");
            var visual = new GameObject("Combine Yellow");
            var filter = visual.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = visual.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[]
            {
                PaintMaterial,
                DarkMaterial,
                MetalMaterial,
                GlassMaterial,
                TireMaterial
            };
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return visual;
        }

        private static void AddWheel(
            LowPolyMeshBuilder builder,
            Vector3 center,
            float radius,
            float width,
            float hubRadius)
        {
            Quaternion alongX = Quaternion.Euler(0f, 0f, 90f);
            builder.AddLathe(
                Tire, center, alongX,
                new[] { -width * 0.5f, width * 0.5f },
                new[] { radius, radius },
                14,
                true);
            builder.AddLathe(
                Metal, center, alongX,
                new[] { -width * 0.5f - 0.02f, width * 0.5f + 0.02f },
                new[] { hubRadius, hubRadius },
                8,
                true);
        }

        private static Material Create(string name, Color color, float gloss, float metallic)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            var material = new Material(shader)
            {
                name = name,
                color = color
            };

            if (material.HasProperty("_Glossiness"))
            {
                material.SetFloat("_Glossiness", gloss);
            }

            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", metallic);
            }

            return material;
        }
    }
}