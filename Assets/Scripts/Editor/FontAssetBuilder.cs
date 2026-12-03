using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Farm3D.Editor
{
    /// <summary>
    /// Builds the single dynamic TMP font asset used by the game.
    /// Liberation Sans is shipped with TMP Essential Resources (SIL OFL) and
    /// contains Cyrillic, so the prototype does not depend on Windows fonts.
    /// </summary>
    public static class FontAssetBuilder
    {
        public const string AssetPath = "Assets/Resources/Fonts/Farm3D Cyrillic SDF.asset";
        public const string ResourcePath = "Fonts/Farm3D Cyrillic SDF";
        private const string SourceFontPath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";

        private const string PrebakedCharacters =
            "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯ" +
            "абвгдеёжзийклмнопрстуфхцчшщъыьэюя" +
            "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz" +
            "0123456789 .,:;!?%+-—–/()[]°×";

        public static TMP_FontAsset EnsureFontAsset()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
            if (existing != null)
            {
                return existing;
            }

            return Rebuild();
        }

        public static TMP_FontAsset Rebuild()
        {
            var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            if (sourceFont == null)
            {
                Debug.LogError("Farm3D: source font is missing at " + SourceFontPath);
                return null;
            }

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);

            if (fontAsset == null)
            {
                Debug.LogError("Farm3D: failed to create the TMP font asset from " + SourceFontPath);
                return null;
            }

            fontAsset.name = "Farm3D Cyrillic SDF";

            Directory.CreateDirectory(Path.GetDirectoryName(AssetPath) ?? "Assets/Resources/Fonts");
            AssetDatabase.CreateAsset(fontAsset, AssetPath);

            if (fontAsset.material != null)
            {
                fontAsset.material.name = fontAsset.name + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    Texture2D texture = fontAsset.atlasTextures[i];
                    if (texture == null)
                    {
                        continue;
                    }

                    texture.name = fontAsset.name + " Atlas " + i;
                    AssetDatabase.AddObjectToAsset(texture, fontAsset);
                }
            }

            bool added = fontAsset.TryAddCharacters(PrebakedCharacters, out string missing);
            Debug.Log("Farm3D: font prebake added=" + added + " missing=" + (missing ?? "<none>"));

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("Farm3D: created font asset at " + AssetPath);
            return fontAsset;
        }
    }
}
