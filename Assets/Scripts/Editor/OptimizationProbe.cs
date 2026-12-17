using System;
using Farm3D.Core;
using Farm3D.Fields;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Farm3D.Editor
{
    /// <summary>
    /// Renders the editor preview from a mature crop view and logs the draw
    /// load after the optimization pass: total scene renderers, nature batch
    /// renderers, crop chunk counts and the draw calls/instances submitted for
    /// the near and far zoom layouts. Manual camera.Render calls in batchmode
    /// do not fill Unity's profiler frame counters, so the probe reports the
    /// game's own batch and submission numbers.
    /// </summary>
    public static class OptimizationProbe
    {
        [MenuItem("Tools/Farm3D/Optimization Probe")]
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            Game.DestroyEditorPreview();
            Game.BuildEditorPreview(true);

            GameContext context = Game.Context;
            if (context == null
                || context.Fields == null
                || context.Fields.Visualizers.Count < 4
                || context.Clock == null)
            {
                throw new Exception("Farm3D optimization probe: game context is missing.");
            }

            FieldGrid field = context.Fields.GetById("D");
            if (field == null)
            {
                throw new Exception("Farm3D optimization probe: field D is missing.");
            }

            int cells = field.CellsX * field.CellsZ;
            int centerX = field.CellsX / 2;
            int centerZ = field.CellsZ / 2;
            int radius = Mathf.Max(field.CellsX, field.CellsZ);
            field.Apply(FieldOperation.Plow, centerX, centerZ, radius, null, out _);
            field.Apply(FieldOperation.Sow, centerX, centerZ, radius, "wheat", out _);
            context.Clock.AdvanceHours(100);

            Vector3 focus = field.Center + Vector3.up * 0.6f;
            var cameraGo = new GameObject("Optimization Probe Camera");
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 14f;
            camera.aspect = 16f / 9f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 400f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.76f, 0.88f);
            camera.allowHDR = false;
            camera.allowMSAA = true;

            const float pitch = 30f * Mathf.Deg2Rad;
            const float distance = 80f;
            cameraGo.transform.position = focus + new Vector3(
                0f,
                distance * Mathf.Sin(pitch),
                -distance * Mathf.Cos(pitch));
            cameraGo.transform.rotation = Quaternion.Euler(30f, 0f, 0f);

            CropVisualizer cropVisuals = context.Fields.Visualizers[3];
            cropVisuals.RefreshForView(camera);
            CropVisualizer.VisibilityStats nearStats = cropVisuals.LastDraw;

            camera.orthographicSize = 22f;
            CropVisualizer.VisibilityStats farStats = cropVisuals.MeasureForCamera(camera);
            camera.orthographicSize = 14f;

            var renderTexture = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 1
            };
            camera.targetTexture = renderTexture;
            camera.Render();
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(renderTexture);
            UnityEngine.Object.DestroyImmediate(cameraGo);

            Transform root = context.Root;
            int renderers = root != null ? root.GetComponentsInChildren<Renderer>().Length : 0;
            Transform nature = context.World != null ? context.World.Find("Nature") : null;
            Transform natureBatches = nature != null ? nature.Find("Batches") : null;
            int natureBatchCount = natureBatches != null
                ? natureBatches.GetComponentsInChildren<MeshRenderer>().Length
                : 0;

            Debug.Log("FARM3D_OPT_PROBE fieldCells=" + cells
                      + " renderers=" + renderers
                      + " natureBatches=" + natureBatchCount
                      + " cropChunks=" + cropVisuals.ChunkCount
                      + " cropCells=" + cropVisuals.VisibleCells
                      + " cropInstances=" + cropVisuals.InstanceCount
                      + " cropFarInstances=" + cropVisuals.FarInstanceCount
                      + " nearDrawnBatches=" + nearStats.DrawCalls
                      + " nearDrawnInstances=" + nearStats.Instances
                      + " nearChunks=" + nearStats.VisibleChunks
                      + " nearCulled=" + nearStats.CulledChunks
                      + " farLod=" + farStats.FarLod
                      + " farBatches=" + farStats.DrawCalls
                      + " farInstances=" + farStats.Instances);

            Game.DestroyEditorPreview();
        }
    }
}
