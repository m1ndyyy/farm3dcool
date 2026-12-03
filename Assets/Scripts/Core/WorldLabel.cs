using Farm3D.UI;
using TMPro;
using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Creates a small world-space TMP label that faces the camera.
    /// Used for field names and the sell point sign.
    /// </summary>
    public static class WorldLabel
    {
        public static TextMeshPro Create(
            Transform parent,
            string text,
            Vector3 position,
            Color color,
            float size = 4f)
        {
            var go = new GameObject("Label " + text, typeof(RectTransform), typeof(TextMeshPro));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;

            var tmp = go.GetComponent<TextMeshPro>();
            TMP_FontAsset font = TMPFontProvider.Font;
            if (font != null)
            {
                tmp.font = font;
                if (font.material != null)
                {
                    tmp.fontSharedMaterial = font.material;
                }
            }

            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;
            tmp.rectTransform.sizeDelta = new Vector2(24f, 6f);

            go.AddComponent<Billboard>();
            return tmp;
        }
    }
}
