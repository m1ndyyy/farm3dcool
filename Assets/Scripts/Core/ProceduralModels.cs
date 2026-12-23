using UnityEngine;


namespace Farm3D.Core
{
    public static class ProceduralModels
    {
        private const int Paint = 0;
        private const int Dark = 1;
        private const int Metal = 2;
        private const int Glass = 3;
        public const float CarWheelRadius = .37f;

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
            var b = new LowPolyMeshBuilder(6);
            var q = Quaternion.identity;
            // Low wedge nose, swept glass canopy, rear engine cover and wing.
            // The centre spine clears the tyres at full steering lock. Split the
            // side panels around the axles instead of running them through the hubs.
            b.AddChamferedBox(Dark,new Vector3(0,.23f,0),new Vector3(1.24f,.16f,4.62f),q,.06f);
            b.AddChamferedBox(Paint,new Vector3(0,.48f,-.37f),new Vector3(1.23f,.51f,3.8f),q,.10f);
            b.AddChamferedBox(Paint,new Vector3(0,.51f,1.52f),new Vector3(1.23f,.39f,1.55f),
                Quaternion.Euler(10,0,0),.09f);
            b.AddChamferedBox(Dark,new Vector3(0,.224f,0),new Vector3(2.04f,.16f,2.01f),q,.05f);
            b.AddChamferedBox(Paint,new Vector3(0,.485f,0),new Vector3(2.01f,.51f,2.03f),q,.09f);
            foreach (int end in new[] {-1,1})
            {
                b.AddChamferedBox(Dark,new Vector3(0,.22f,end*2.11f),new Vector3(2.02f,.15f,.407f),q,.045f);
                b.AddChamferedBox(Paint,new Vector3(0,end>0?.427f:.48f,end*2.082f),
                    new Vector3(1.97f,end>0?.37f:.51f,.387f),end>0?Quaternion.Euler(9,0,0):q,.065f);
            }
            b.AddChamferedBox(Paint,new Vector3(0,.745f,-1.47f),new Vector3(2.02f,.11f,1.08f),q,.045f);
            b.AddChamferedBox(Paint,new Vector3(0,.735f,1.43f),new Vector3(2.02f,.10f,1.08f),Quaternion.Euler(7,0,0),.04f);
            b.AddTaperedBlock(Glass, new Vector3(0,.69f,-.09f),.51f,
                new Vector2(1.87f,2.77f),new Vector2(1.41f,1.02f),q);
            b.AddChamferedBox(Paint,new Vector3(0,1.2f,-.09f),new Vector3(1.46f,.07f,1.1f),q,.03f);
            for (int i=0; i<5; i++)
                b.AddBox(Dark,new Vector3(0,.76f,-1.37f-i*.14f),new Vector3(1.23f,.06f,.09f),q);
            foreach (int side in new[] {-1,1})
            {
                b.AddBox(Dark,new Vector3(side*.53f,.84f,-2),new Vector3(.06f,.33f,.13f),q);
                b.AddBox(Dark,new Vector3(side*1.01f,.47f,-.68f),new Vector3(.05f,.31f,.68f),Quaternion.Euler(19,0,0));
                b.AddBox(Paint,new Vector3(side*.83f,.94f,-.78f),new Vector3(.11f,.66f,.19f),Quaternion.Euler(36,0,side*19));
                b.AddBox(Paint,new Vector3(side*1.03f,.87f,.52f),new Vector3(.27f,.10f,.16f),q);
                b.AddBox(4,new Vector3(side*.68f,.626f,2.08f),new Vector3(.48f,.05f,.12f),Quaternion.Euler(10,side*24,0));
                b.AddBox(5,new Vector3(side*.62f,.57f,-2.275f),new Vector3(.6f,.08f,.04f),q);
                b.AddBox(Metal,new Vector3(side*.38f,.31f,-2.31f),new Vector3(.26f,.13f,.12f),q);
            }
            b.AddBox(Dark,new Vector3(0,1f,-2),new Vector3(2.12f,.07f,.32f),Quaternion.Euler(-8,0,0));
            var car = new GameObject("Lamba V12");
            car.AddComponent<MeshFilter>().sharedMesh = b.Build("Lamba V12");
            car.AddComponent<MeshRenderer>().sharedMaterials = new[] {
                Create("Paint Citrus",new Color(.72f,.98f,.04f),.8f,.3f), DarkMaterial, MetalMaterial,
                GlassMaterial, Create("LED",Color.white,.7f,0),Create("Tail",Color.red,.7f,0)
            };
            var wheel = BuildCarWheel();
            foreach (int side in new[] {-1,1})
            foreach (float z in new[] {1.45f,-1.47f})
            {
                var pivot = new GameObject("Car wheel");
                pivot.transform.SetParent(car.transform,false);
                pivot.transform.localPosition = new Vector3(side*.96f,CarWheelRadius,z);
                pivot.AddComponent<MeshFilter>().sharedMesh = wheel;
                pivot.AddComponent<MeshRenderer>().sharedMaterials = new[] { TireMaterial, DarkMaterial, MetalMaterial };
            }
            return car;
        }

        // All visible parts of a wheel share one local origin and one rotation.
        private static Mesh BuildCarWheel()
        {
            var b = new LowPolyMeshBuilder(3);
            var axle = Quaternion.Euler(0,0,90);
            b.AddLathe(0,Vector3.zero,axle,new[] {-.145f,-.116f,.116f,.145f},
                new[] {.34f,CarWheelRadius,CarWheelRadius,.34f},20,true);
            b.AddLathe(2,Vector3.zero,axle,new[] {-.151f,.151f},new[] {.261f,.261f},20,true);
            b.AddLathe(1,Vector3.zero,axle,new[] {-.155f,.155f},new[] {.231f,.231f},20,true);
            foreach (int face in new[] {-1,1})
            for (int i=0;i<5;i++)
            {
                var turn = Quaternion.AngleAxis(i*72,Vector3.right);
                b.AddBox(2,turn*new Vector3(face*.16f,.135f,0),new Vector3(.016f,.209f,.049f),turn);
            }
            b.AddLathe(2,Vector3.zero,axle,new[] {-.175f,.175f},new[] {.075f,.075f},10,true);
            return b.Build("Lamba wheel");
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