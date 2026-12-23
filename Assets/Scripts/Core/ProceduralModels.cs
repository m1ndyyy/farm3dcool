using UnityEngine;


namespace Farm3D.Core
{
    public static class ProceduralModels
    {
        private const int Paint = 0;
        private const int Dark = 1;
        private const int Metal = 2;
        private const int Glass = 3;
        private const int Tire = 4;

        private static Material _darkMaterial;
        private static Material _metalMaterial;
        private static Material _glassMaterial;
        private static Material _tireMaterial;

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