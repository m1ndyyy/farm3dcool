using System;
using System.IO;
using Farm3D.Core;
using Farm3D.UI;
using Farm3D.Vehicles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Farm3D.Editor
{
    /// <summary>
    /// Renders Stage 5 interface screenshots without entering Play mode.
    /// The overlay canvas is temporarily switched to a screen-space camera so
    /// a render texture can capture the uGUI panels in batch mode.
    /// </summary>
    public static class Stage5Snapshot
    {
        private const int Width = 1600;
        private const int Height = 900;

        [MenuItem("Tools/Farm3D/Capture Stage 5 Screenshots")]
        public static void Capture()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            Game.Create();

            GameContext context = Game.Context;
            if (context == null || context.UI == null || context.UI.Panels == null)
            {
                throw new Exception("Stage 5 snapshot: game context is missing.");
            }

            string saveRoot = Path.Combine(
                Path.GetTempPath(),
                "farm3d_snapshot_" + Guid.NewGuid().ToString("N"));
            SaveSystem.RootOverride = saveRoot;

            try
            {
                SaveData data = SaveSystem.Capture(context);
                SaveSystem.Write(1, data, out _);
                SaveSystem.Write(2, data, out _);
                SaveSystem.Write(3, data, out _);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Stage 5 snapshot: could not seed save slots: " + exception.Message);
            }

            Canvas canvas = context.UI.GetComponent<Canvas>();
            CanvasScaler scaler = context.UI.GetComponent<CanvasScaler>();
            RenderMode previousMode = canvas.renderMode;
            Camera previousCamera = canvas.worldCamera;
            float previousPlaneDistance = canvas.planeDistance;
            float previousScaleFactor = scaler != null ? scaler.scaleFactor : 1f;

            var cameraGo = new GameObject("Stage 5 UI Camera");
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = Height / 2f / 100f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.10f, 0.14f, 0.18f);
            camera.cullingMask = 1 << 5;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            cameraGo.transform.rotation = Quaternion.identity;

            var renderTexture = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 4
            };

            camera.targetTexture = renderTexture;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10f;
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                scaler.scaleFactor = 0.8333333f;
            }

            GamePanels panels = context.UI.Panels;
            CapturePanel(panels, GamePanel.Shop, camera, renderTexture, "Screenshots/stage5.png");
            CapturePanel(panels, GamePanel.Market, camera, renderTexture, "Screenshots/stage5_market.png");
            CapturePanel(panels, GamePanel.Saves, camera, renderTexture, "Screenshots/stage5_saves.png");
            CapturePanel(panels, GamePanel.Map, camera, renderTexture, "Screenshots/stage5_map.png");
            CapturePanel(panels, GamePanel.Calendar, camera, renderTexture, "Screenshots/stage5_time.png");
            panels.Close();

            CaptureHud(context, camera, renderTexture, "Screenshots/stage5_hud.png");

            VehicleController tractor = context.Vehicles != null ? context.Vehicles.Tractor : null;
            if (tractor != null)
            {
                context.Vehicles.Enter(tractor);
                for (int i = 0; i < 20; i++)
                {
                    tractor.Tick(0.1f, 0.85f, 0.35f);
                }

                context.UI.Hud.RefreshNow();
                CaptureHud(context, camera, renderTexture, "Screenshots/stage5_drive.png");
                context.Vehicles.ExitVehicle();
            }

            canvas.renderMode = previousMode;
            canvas.worldCamera = previousCamera;
            canvas.planeDistance = previousPlaneDistance;
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.scaleFactor = previousScaleFactor;
            }

            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(renderTexture);
            UnityEngine.Object.DestroyImmediate(cameraGo);

            Game.Shutdown();
            SaveSystem.ResetRootOverride();

            try
            {
                if (Directory.Exists(saveRoot))
                {
                    Directory.Delete(saveRoot, true);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Stage 5 snapshot: could not clean save folder: " + exception.Message);
            }

            Debug.Log("FARM3D_STAGE5_SNAPSHOT_OK screen=" + Screen.width + "x" + Screen.height);
        }

        private static void CapturePanel(
            GamePanels panels,
            GamePanel panel,
            Camera camera,
            RenderTexture renderTexture,
            string path)
        {
            panels.Show(panel);
            Canvas.ForceUpdateCanvases();
            Capture(camera, renderTexture, path);
        }

        private static void CaptureHud(
            GameContext context,
            Camera camera,
            RenderTexture renderTexture,
            string path)
        {
            if (context.UI.Hud != null)
            {
                context.UI.Hud.gameObject.SetActive(true);
                context.UI.Hud.RefreshNow();
            }

            Canvas.ForceUpdateCanvases();
            Capture(camera, renderTexture, path);
        }

        private static void Capture(Camera camera, RenderTexture renderTexture, string path)
        {
            camera.Render();

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = renderTexture;
            var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0f, 0f, Width, Height), 0, 0);
            texture.Apply();

            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllBytes(path, texture.EncodeToPNG());
            Debug.Log("FARM3D_STAGE5_SNAPSHOT " + path);

            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}
