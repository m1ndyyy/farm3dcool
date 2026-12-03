using System.Text;
using UnityEditor;
using UnityEngine;

namespace Farm3D.Editor
{
    /// <summary>
    /// Prints triangle counts, bounds and child names for the Stage 4 vehicle
    /// models. Also checks the per-model triangle budgets from ASSETS.md.
    /// </summary>
    public static class Stage4Probe
    {
        private static readonly string[] Models =
        {
            "Assets/Resources/Models/Vehicles/Tractor.fbx",
            "Assets/Resources/Models/Vehicles/Combine.fbx",
            "Assets/Resources/Models/Vehicles/CombineHeader.fbx",
            "Assets/Resources/Models/Vehicles/Trailer.fbx",
            "Assets/Resources/Models/Vehicles/Plow.fbx",
            "Assets/Resources/Models/Vehicles/Seeder.fbx",
            "Assets/Resources/Models/Vehicles/Spreader.fbx"
        };

        [MenuItem("Tools/Farm3D/Probe Stage 4 Models")]
        public static void Probe()
        {
            var report = new StringBuilder();
            report.AppendLine("FARM3D_STAGE4_PROBE_BEGIN");

            foreach (string path in Models)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
                int totalTris = 0;
                Bounds totalBounds = default;
                bool hasBounds = false;
                int meshCount = 0;

                foreach (UnityEngine.Object asset in assets)
                {
                    switch (asset)
                    {
                        case Mesh mesh:
                            meshCount++;
                            int tris = mesh.triangles.Length / 3;
                            totalTris += tris;
                            if (!hasBounds)
                            {
                                totalBounds = mesh.bounds;
                                hasBounds = true;
                            }
                            else
                            {
                                totalBounds.Encapsulate(mesh.bounds);
                            }

                            report.AppendLine("  MESH " + mesh.name
                                              + " tris=" + tris
                                              + " subMeshes=" + mesh.subMeshCount
                                              + " bounds=" + mesh.bounds);
                            break;

                        case Material material:
                            report.AppendLine("  MAT " + material.name
                                              + " color=" + (material.HasProperty("_Color")
                                                  ? material.color.ToString()
                                                  : "n/a"));
                            break;

                        case GameObject prefab:
                            report.AppendLine("  PREFAB " + prefab.name
                                              + " children=" + prefab.transform.childCount);
                            foreach (Transform child in prefab.transform)
                            {
                                report.AppendLine("    CHILD " + child.name
                                                  + " localPos=" + child.localPosition
                                                  + " localRot=" + child.localEulerAngles);
                            }

                            break;
                    }
                }

                report.AppendLine("MODEL " + path
                                  + " meshes=" + meshCount
                                  + " tris=" + totalTris
                                  + " budget=" + Budget(path)
                                  + " ok=" + (totalTris <= Budget(path))
                                  + (hasBounds ? " bounds=" + totalBounds : string.Empty));

                string resourcePath = path
                    .Replace("Assets/Resources/", string.Empty)
                    .Replace(".fbx", string.Empty);
                GameObject loadedPrefab = Resources.Load<GameObject>(resourcePath);
                if (loadedPrefab != null)
                {
                    GameObject instance = UnityEngine.Object.Instantiate(loadedPrefab);
                    Bounds worldBounds = Core.ModelLibrary.CalculateBounds(instance);
                    report.AppendLine("  WORLD bounds=" + worldBounds
                                      + " size=" + worldBounds.size);
                    foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
                    {
                        foreach (Material material in renderer.sharedMaterials)
                        {
                            if (material == null)
                            {
                                continue;
                            }

                            report.AppendLine("    RENDERMAT " + material.name
                                              + " tex=" + (material.mainTexture != null
                                                  ? material.mainTexture.name
                                                  : "<none>"));
                        }
                    }

                    Transform grille = FindContains(instance.transform, "Grille");
                    Transform hitch = FindContains(instance.transform, "hitch pin");
                    report.AppendLine("  WORLD grille=" + DescribePart(grille)
                                      + " hitch=" + DescribePart(hitch));
                    UnityEngine.Object.DestroyImmediate(instance);
                }
            }

            report.AppendLine("FARM3D_STAGE4_PROBE_END");
            Debug.Log(report.ToString());
        }

        private static string DescribePart(Transform part)
        {
            if (part == null)
            {
                return "none";
            }

            Renderer renderer = part.GetComponent<Renderer>();
            return renderer != null
                ? "pos=" + part.position + " renderCenter=" + renderer.bounds.center
                : "pos=" + part.position;
        }

        private static Transform FindContains(Transform root, string fragment)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.IndexOf(fragment, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return child;
                }
            }

            return null;
        }

        private static int Budget(string path)
        {
            if (path.Contains("Tractor") || path.Contains("Combine") || path.Contains("Trailer"))
            {
                return 5000;
            }

            return 2000;
        }
    }
}
