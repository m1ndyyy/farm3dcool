using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Core
{
    /// <summary>
    /// Creates transparent runtime copies of opaque palette and model
    /// materials. The source material is never modified, so a faded building
    /// restores its exact solid look when it stops covering the camera focus.
    /// </summary>
    public static class FadeMaterial
    {
        private const float FadeMode = 3f;

        // Use explicit alpha blending for structures in standalone players too.
        // Unity may strip transparent Standard variants from opaque FBX materials.
        public static Material CreateStructure(Material source)
        {
            if (source == null) return null;
            var material = new Material(Resources.Load<Shader>("RoofFade"))
            {
                name = source.name + " (Faded)"
            };
            if (source.HasProperty("_Color")) material.color = source.color;
            if (source.HasProperty("_MainTex"))
            {
                material.mainTexture = source.mainTexture;
                material.mainTextureScale = source.mainTextureScale;
                material.mainTextureOffset = source.mainTextureOffset;
            }
            return material;
        }

        public static Material Create(Material source)
        {
            if (source == null)
            {
                return null;
            }

            Material material;
            if (source.HasProperty("_SrcBlend") && source.HasProperty("_DstBlend"))
            {
                material = new Material(source);
            }
            else
            {
                // Imported model materials occasionally use a shader without
                // blend controls. Rebuild them on Standard so alpha works.
                Shader standard = Shader.Find("Standard");
                if (standard == null)
                {
                    return null;
                }

                material = new Material(standard);
                if (source.HasProperty("_Color"))
                {
                    material.SetColor("_Color", source.GetColor("_Color"));
                }

                if (source.HasProperty("_MainTex"))
                {
                    material.mainTexture = source.GetTexture("_MainTex");
                }

                if (material.HasProperty("_Glossiness"))
                {
                    material.SetFloat("_Glossiness", 0f);
                }

                if (material.HasProperty("_Metallic"))
                {
                    material.SetFloat("_Metallic", 0f);
                }
            }

            material.name = source.name + " (Faded)";
            material.SetOverrideTag("RenderType", "Transparent");
            if (material.HasProperty("_Mode"))
            {
                material.SetFloat("_Mode", FadeMode);
            }

            if (material.HasProperty("_SrcBlend"))
            {
                material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            }

            if (material.HasProperty("_DstBlend"))
            {
                material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            }

            if (material.HasProperty("_ZWrite"))
            {
                material.SetInt("_ZWrite", 0);
            }

            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = (int)RenderQueue.Transparent;
            SetAlpha(material, 1f);
            return material;
        }

        public static void SetAlpha(Material material, float alpha)
        {
            if (material == null)
            {
                return;
            }

            SetColorAlpha(material, "_Color", alpha);
            SetColorAlpha(material, "_BaseColor", alpha);
            SetColorAlpha(material, "_TintColor", alpha);
        }

        private static void SetColorAlpha(Material material, string property, float alpha)
        {
            if (!material.HasProperty(property))
            {
                return;
            }

            Color color = material.GetColor(property);
            if (!Mathf.Approximately(color.a, alpha))
            {
                color.a = alpha;
                material.SetColor(property, color);
            }
        }
    }
}
