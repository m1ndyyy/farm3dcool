using System;
using System.IO;
using Farm3D.Core;
using Farm3D.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Farm3D.Editor
{
    /// <summary>
    /// Renders the title screen so the generated artwork and the menu card
    /// can be reviewed without entering Play mode.
    /// </summary>
    public static class MenuSnapshot
    {
        private const int Width = 1920;
        private const int Height = 1080;

        [MenuItem("Tools/Farm3D/Capture Main Menu Screenshot")]
        public static void Capture()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            Game.Create();

            GameContext context = Game.Context;
            if (context == null || context.UI == null || context.UI.Menu == null)
            {
                throw new Exception("Menu snapshot: game context is missing.");
            }

            try
            {
                MainMenu menu = context.UI.Menu;
                menu.Show();

                Canvas rootCanvas = context.UI.GetComponent<Canvas>();
                CanvasScaler scaler = context.UI.GetComponent<CanvasScaler>();

                // The menu owns a nested Canvas with its own sorting order.
                // A nested canvas is not drawn by a ScreenSpaceCamera parent
                // during a manual render, so it is detached for the shot and
                // re-attached afterwards.
                Canvas menuCanvas = menu.GetComponent<Canvas>();
                Transform menuTransform = menu.transform;
                Transform previousParent = menuTransform.parent;
                int previousSibling = menuTransform.GetSiblingIndex();

                RenderMode previousMode = rootCanvas.renderMode;
                Camera previousCamera = rootCanvas.worldCamera;
                float previousPlaneDistance = rootCanvas.planeDistance;
                float previousScale = scaler != null ? scaler.scaleFactor : 1f;

                var cameraGo = new GameObject("Menu UI Camera");
                var camera = cameraGo.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = Height / 2f / 100f;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 100f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.06f, 0.09f, 0.12f);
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
                rootCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                rootCanvas.worldCamera = camera;
                rootCanvas.planeDistance = 10f;
                if (scaler != null)
                {
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                    scaler.scaleFactor = 1f;
                }

                // Flatten the menu into the root canvas for the capture.
                UnityEngine.Object.DestroyImmediate(menuCanvas);
                menuTransform.SetParent(rootCanvas.transform, false);
                RectTransform menuRect = (RectTransform)menuTransform;
                menuRect.anchorMin = Vector2.zero;
                menuRect.anchorMax = Vector2.one;
                menuRect.offsetMin = Vector2.zero;
                menuRect.offsetMax = Vector2.zero;

                Canvas.ForceUpdateCanvases();
                Capture(camera, renderTexture, "Screenshots/stage7_main_menu.png");

                if (menuTransform != null && previousParent != null)
                {
                    menuTransform.SetParent(previousParent, false);
                    menuTransform.SetSiblingIndex(previousSibling);
                }

                rootCanvas.renderMode = previousMode;
                rootCanvas.worldCamera = previousCamera;
                rootCanvas.planeDistance = previousPlaneDistance;
                if (scaler != null)
                {
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.scaleFactor = previousScale;
                }

                camera.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(renderTexture);
                UnityEngine.Object.DestroyImmediate(cameraGo);

                Debug.Log(
                    "FARM3D_MENU_SNAPSHOT_OK backdrop="
                    + menu.BackdropReady
                    + " buttons="
                    + menu.ButtonCount);
            }
            finally
            {
                Game.Shutdown();
            }
        }

        public static void CaptureForBatch()
        {
            Capture();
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
            Debug.Log("FARM3D_MENU_SNAPSHOT " + path);

            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}
