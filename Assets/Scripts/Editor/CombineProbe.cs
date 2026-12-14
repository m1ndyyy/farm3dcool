using System;
using System.Text;
using Farm3D.Core;
using Farm3D.Vehicles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Farm3D.Editor
{
    /// <summary>
    /// Dumps the combine hierarchy with local transforms, world bounds and
    /// material names, so the auger mount can be placed against the real
    /// model instead of guessed numbers.
    /// </summary>
    public static class CombineProbe
    {
        [MenuItem("Tools/Farm3D/Probe Combine Model")]
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            Game.Create();

            try
            {
                GameContext context = Game.Context;
                VehicleController combine = context != null && context.Vehicles != null
                    ? context.Vehicles.Combine
                    : null;
                if (combine == null)
                {
                    throw new Exception("Combine probe: no combine.");
                }

                var builder = new StringBuilder();
                builder.AppendLine("FARM3D_COMBINE_PROBE root=" + combine.transform.position.ToString("0.00"));

                Renderer[] renderers = combine.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer renderer = renderers[i];
                    Bounds bounds = renderer.bounds;
                    Vector3 localMin = combine.transform.InverseTransformPoint(bounds.min);
                    Vector3 localMax = combine.transform.InverseTransformPoint(bounds.max);
                    Vector3 localCenter = combine.transform.InverseTransformPoint(bounds.center);

                    var materials = new StringBuilder();
                    Material[] shared = renderer.sharedMaterials;
                    for (int m = 0; m < shared.Length; m++)
                    {
                        materials.Append(shared[m] != null ? shared[m].name : "<null>");
                        if (m < shared.Length - 1)
                        {
                            materials.Append('|');
                        }
                    }

                    builder.AppendLine(
                        "FARM3D_COMBINE_PROBE node=" + Path(renderer.transform, combine.transform)
                        + " lmin=" + localMin.ToString("0.00")
                        + " lmax=" + localMax.ToString("0.00")
                        + " lcenter=" + localCenter.ToString("0.00")
                        + " size=" + bounds.size.ToString("0.00")
                        + " mat=" + materials);
                }

                Debug.Log(builder.ToString());
            }
            finally
            {
                Game.Shutdown();
            }
        }

        public static void RunForBatch()
        {
            Run();
        }

        private static string Path(Transform node, Transform root)
        {
            if (node == root)
            {
                return "<root>";
            }

            var parts = new System.Collections.Generic.List<string>(6);
            Transform current = node;
            while (current != null && current != root)
            {
                parts.Insert(0, current.name);
                current = current.parent;
            }

            return string.Join("/", parts);
        }
    }
}
