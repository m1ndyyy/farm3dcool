using System.Collections.Generic;
using UnityEngine;

namespace Farm3D.Vehicles
{
    /// <summary>
    /// Paints the body of a machine in the colour of its tier. The low-poly
    /// models ship with "Paint ..." materials for the body panels, and the
    /// tractor body uses the "Kit leaf" / "Kit leaf_light" materials instead.
    /// Every paintable panel material is swapped for a cached tinted copy;
    /// glass, metal, tires, gold trim and the dark chassis keep their original
    /// look. Copies are cached per (material, colour) pair so a fleet of the
    /// same tier shares materials.
    /// </summary>
    public static class MachinePaint
    {
        private static readonly Dictionary<string, Material> PaintedCache =
            new Dictionary<string, Material>();

        /// <summary>
        /// Applies the tier colour to every paintable body material on the
        /// visual. Returns false when there is nothing to paint (no hex, bad
        /// hex or no paintable renderer).
        /// </summary>
        public static bool Apply(GameObject visual, string paintHex)
        {
            if (visual == null || string.IsNullOrEmpty(paintHex))
            {
                return false;
            }

            if (!ColorUtility.TryParseHtmlString(paintHex, out Color color))
            {
                Debug.LogWarning("Farm3D: bad PaintHex '" + paintHex + "' for " + visual.name);
                return false;
            }

            bool changed = false;
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                Material[] materials = renderer.sharedMaterials;
                bool rendererChanged = false;
                for (int m = 0; m < materials.Length; m++)
                {
                    Material source = materials[m];
                    if (source == null || !IsPaintable(source.name))
                    {
                        continue;
                    }

                    Material painted = GetPainted(source, color);
                    if (painted != null && !ReferenceEquals(painted, source))
                    {
                        materials[m] = painted;
                        rendererChanged = true;
                    }
                }

                if (rendererChanged)
                {
                    renderer.sharedMaterials = materials;
                    changed = true;
                }
            }

            return changed;
        }

        private static bool IsPaintable(string materialName)
        {
            if (string.IsNullOrEmpty(materialName))
            {
                return false;
            }

            return materialName.IndexOf("Paint", System.StringComparison.OrdinalIgnoreCase) >= 0
                   || materialName.IndexOf("Kit leaf", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static Material GetPainted(Material source, Color color)
        {
            string key = source.name + "|" + color.r.ToString("F3")
                         + "|" + color.g.ToString("F3")
                         + "|" + color.b.ToString("F3");
            if (PaintedCache.TryGetValue(key, out Material cached) && cached != null)
            {
                return cached;
            }

            Material painted = new Material(source);
            painted.name = source.name + " (" + ToHex(color) + ")";
            if (painted.HasProperty("_Color"))
            {
                painted.color = color;
            }

            if (painted.HasProperty("_BaseColor"))
            {
                painted.SetColor("_BaseColor", color);
            }

            PaintedCache[key] = painted;
            return painted;
        }

        private static string ToHex(Color color)
        {
            return "#" + ColorUtility.ToHtmlStringRGB(color);
        }
    }
}