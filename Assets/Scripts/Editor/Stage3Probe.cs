using System;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Farm3D.Editor
{
    public static class Stage3Probe
    {
        private static readonly string[] Models =
        {
            "Assets/Resources/Models/House.fbx",
            "Assets/Resources/Models/OpenBarn.fbx",
            "Assets/Resources/Models/Silo.fbx",
            "Assets/Resources/Models/Wheat.fbx",
            "Assets/Resources/Models/Corn.fbx",
            "Assets/Resources/Models/Farmer.fbx"
        };

        public static void Probe()
        {
            var report = new StringBuilder();

            foreach (string path in Models)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
                report.AppendLine("=== " + path + " assets=" + assets.Length);

                foreach (UnityEngine.Object asset in assets)
                {
                    switch (asset)
                    {
                        case Mesh mesh:
                            report.AppendLine("MESH " + mesh.name
                                              + " tris=" + mesh.triangles.Length / 3
                                              + " subMeshes=" + mesh.subMeshCount
                                              + " bounds=" + mesh.bounds);
                            break;

                        case Material material:
                            report.AppendLine("MAT " + material.name
                                              + " color=" + (material.HasProperty("_Color")
                                                  ? material.color.ToString()
                                                  : "n/a"));
                            break;

                        case AnimationClip clip:
                            report.AppendLine("CLIP " + clip.name + " length=" + clip.length.ToString("0.00"));
                            break;

                        case Avatar avatar:
                            report.AppendLine("AVATAR " + avatar.name + " valid=" + avatar.isValid);
                            break;

                        case GameObject prefab:
                            report.AppendLine("PREFAB " + prefab.name);
                            foreach (Animator animator in prefab.GetComponentsInChildren<Animator>(true))
                            {
                                report.AppendLine("  ANIMATOR " + animator.name
                                                  + " avatar=" + (animator.avatar != null ? animator.avatar.name : "<null>")
                                                  + " controller=" + (animator.runtimeAnimatorController != null
                                                      ? animator.runtimeAnimatorController.name
                                                      : "<null>"));
                            }
                            foreach (Renderer renderer in prefab.GetComponentsInChildren<Renderer>(true))
                            {
                                report.AppendLine("  RENDERER " + renderer.name
                                                  + " type=" + renderer.GetType().Name
                                                  + " mats=" + renderer.sharedMaterials.Length
                                                  + " bounds=" + renderer.bounds);
                                foreach (Material material in renderer.sharedMaterials)
                                {
                                    report.AppendLine("    MAT " + (material != null ? material.name : "<null>"));
                                }
                            }

                            break;
                    }
                }
            }

            Debug.Log("FARM3D_PROBE_BEGIN\n" + report + "FARM3D_PROBE_END");
        }
    }
}
