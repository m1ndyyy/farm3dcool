using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Farm3D.UI
{
    /// <summary>
    /// Shared look of the farm UI: dark graphite cards, rounded corners, a soft
    /// drop shadow and amber accents. Sprites are generated in code so the
    /// project needs no extra art assets; the editor preview builds the same UI
    /// in the Main scene.
    /// </summary>
    public static class UITheme
    {
        public static readonly Color Paper = new Color32(25, 31, 27, 248);
        public static readonly Color PaperAlt = new Color32(31, 39, 34, 248);
        public static readonly Color PaperDeep = new Color32(42, 52, 45, 255);
        public static readonly Color Ink = new Color32(232, 237, 230, 255);
        public static readonly Color InkSoft = new Color32(158, 176, 161, 255);
        public static readonly Color GreenDark = new Color32(15, 21, 18, 248);
        public static readonly Color Green = new Color32(64, 118, 76, 255);
        public static readonly Color GreenLight = new Color32(111, 175, 118, 255);
        public static readonly Color Orange = new Color32(208, 138, 62, 255);
        public static readonly Color OrangeLight = new Color32(240, 176, 90, 255);
        public static readonly Color Cream = new Color32(242, 244, 239, 255);
        public static readonly Color CreamSoft = new Color32(185, 198, 186, 255);
        public static readonly Color Good = new Color32(88, 164, 92, 255);
        public static readonly Color Bad = new Color32(201, 88, 75, 255);
        public static readonly Color Overlay = new Color32(4, 7, 5, 218);
        public static readonly Color Transparent = new Color(0f, 0f, 0f, 0f);

        private static Sprite _rounded;
        private static Sprite _softDot;

        public static Sprite Rounded => _rounded != null ? _rounded : _rounded = BuildRounded();

        public static Sprite SoftDot => _softDot != null ? _softDot : _softDot = BuildDot();

        /// <summary>
        /// Turns an Image into a rounded card. Shadow is optional and only
        /// applied to real panels, not to tiny map markers.
        /// </summary>
        public static void StylePanel(Image image, Color color, bool shadow = true, float border = 14f)
        {
            if (image == null)
            {
                return;
            }

            image.sprite = Rounded;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = color.a > 0.01f;

            if (border > 0f)
            {
                image.pixelsPerUnitMultiplier = Mathf.Max(0.2f, 64f / Mathf.Max(8f, border));
            }

            if (!shadow)
            {
                return;
            }

            Shadow shadowEffect = image.GetComponent<Shadow>();
            if (shadowEffect == null)
            {
                shadowEffect = image.gameObject.AddComponent<Shadow>();
            }

            shadowEffect.effectColor = new Color(0f, 0f, 0f, 0.55f);
            shadowEffect.effectDistance = new Vector2(0f, -3f);
            shadowEffect.useGraphicAlpha = true;
        }

        public static void StyleButton(Image image, bool primary = true)
        {
            if (image == null)
            {
                return;
            }

            image.sprite = Rounded;
            image.type = Image.Type.Sliced;
            image.color = primary ? Green : PaperDeep;
            image.raycastTarget = true;
        }

        public static TextMeshProUGUI ConfigureText(
            TextMeshProUGUI text,
            float size,
            Color color,
            TextAlignmentOptions alignment,
            bool wrap = false)
        {
            TMP_FontAsset font = TMPFontProvider.Font;
            if (font != null)
            {
                text.font = font;
                if (font.material != null)
                {
                    text.fontSharedMaterial = font.material;
                }
            }

            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }

        public static Image CreateImage(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 position,
            Vector2 size,
            Color color,
            bool rounded = true,
            bool shadow = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            var image = go.GetComponent<Image>();
            if (rounded)
            {
                StylePanel(image, color, shadow);
            }
            else
            {
                image.color = color;
                image.raycastTarget = color.a > 0.01f;
            }

            return image;
        }

        private static Sprite BuildRounded()
        {
            const int size = 64;
            const float radius = 16f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Farm3D Rounded",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float qx = Mathf.Abs(px - half) - (half - radius);
                    float qy = Mathf.Abs(py - half) - (half - radius);
                    float outside = Mathf.Sqrt(
                        Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f)
                        + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
                    float distance = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    byte alpha = (byte)(Mathf.Clamp01(1f - distance) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(18f, 18f, 18f, 18f));
        }

        private static Sprite BuildDot()
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Farm3D Dot",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            var pixels = new Color32[size * size];
            float center = (size - 1) * 0.5f;
            float radius = center - 1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    byte alpha = (byte)(Mathf.Clamp01(radius - distance + 0.5f) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f);
        }
    }
}
