using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Shared low-poly palette. Materials are created once and reused.
    /// </summary>
    public static class Palette
    {
        private static Material _grassA;
        private static Material _grassB;
        private static Material _dirt;
        private static Material _field;
        private static Material _player;
        private static Material _playerAccent;
        private static Material _dark;
        private static Material _sellPad;
        private static Material _silo;
        private static Material _siloRoof;
        private static Material _wood;
        private static Material _straw;
        private static Material _leafA;
        private static Material _leafB;
        private static Material _rock;
        private static Material _concrete;

        public static Material GrassA => _grassA ??= Create("Grass A", new Color(0.31f, 0.49f, 0.23f));
        public static Material GrassB => _grassB ??= Create("Grass B", new Color(0.36f, 0.55f, 0.26f));
        public static Material Dirt => _dirt ??= Create("Dirt", new Color(0.43f, 0.31f, 0.20f));
        public static Material Field => _field ??= Create("Field Soil", new Color(0.30f, 0.22f, 0.15f));
        public static Material Player => _player ??= Create("Player", new Color(0.18f, 0.42f, 0.75f));
        public static Material PlayerAccent => _playerAccent ??= Create("Player Accent", new Color(0.95f, 0.78f, 0.24f));
        public static Material Dark => _dark ??= Create("Dark", new Color(0.10f, 0.11f, 0.12f));
        public static Material SellPad => _sellPad ??= Create("Sell Pad", new Color(0.26f, 0.50f, 0.30f));
        public static Material Silo => _silo ??= Create("Silo", new Color(0.72f, 0.73f, 0.68f));
        public static Material SiloRoof => _siloRoof ??= Create("Silo Roof", new Color(0.34f, 0.38f, 0.42f));
        public static Material Wood => _wood ??= Create("Wood", new Color(0.42f, 0.26f, 0.14f));
        public static Material Straw => _straw ??= Create("Straw", new Color(0.82f, 0.68f, 0.30f));
        public static Material LeafA => _leafA ??= Create("Leaf A", new Color(0.24f, 0.45f, 0.19f));
        public static Material LeafB => _leafB ??= Create("Leaf B", new Color(0.32f, 0.54f, 0.23f));
        public static Material Rock => _rock ??= Create("Rock", new Color(0.46f, 0.47f, 0.44f));
        public static Material Concrete => _concrete ??= Create("Concrete", new Color(0.42f, 0.44f, 0.42f));

        private static Material Create(string name, Color color)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            var material = new Material(shader)
            {
                name = name,
                color = color,
                enableInstancing = true
            };

            if (material.HasProperty("_Glossiness"))
            {
                material.SetFloat("_Glossiness", 0f);
            }

            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", 0f);
            }

            return material;
        }
    }
}
