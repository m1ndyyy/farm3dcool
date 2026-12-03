using TMPro;
using UnityEngine;

namespace Farm3D.UI
{
    /// <summary>
    /// Provides the dynamic TMP font with Cyrillic support.
    /// The font asset is baked from Liberation Sans by the editor builder and
    /// loaded from Resources; the OS font is only a development fallback.
    /// </summary>
    public static class TMPFontProvider
    {
        public const string ResourcePath = "Fonts/Farm3D Cyrillic SDF";

        private static TMP_FontAsset _font;
        private static bool _warned;

        public static TMP_FontAsset Font
        {
            get
            {
                if (_font == null)
                {
                    _font = Create();
                }

                return _font;
            }
        }

        private static TMP_FontAsset Create()
        {
            TMP_FontAsset baked = Resources.Load<TMP_FontAsset>(ResourcePath);
            if (baked != null)
            {
                return baked;
            }

            TMP_FontAsset osFont = TMP_FontAsset.CreateFontAsset("Segoe UI", "Regular", 90);
            if (osFont != null)
            {
                osFont.name = "Farm3D OS Font";
                return osFont;
            }

            if (!_warned)
            {
                _warned = true;
                Debug.LogWarning("Farm3D: Cyrillic TMP font is missing, falling back to the TMP default font.");
            }

            return TMP_Settings.defaultFontAsset;
        }
    }
}
