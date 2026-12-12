using System.IO;
using Farm3D.Core;
using Farm3D.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Editor
{
    /// <summary>
    /// Renders a native high-resolution farm backdrop for the main menu.
    /// The player-provided chat screenshot was only 1020x538, so upscaling
    /// could not add detail. This capture renders the same starting view at
    /// menu resolution with the real scene, lighting and labels.
    /// </summary>
    public static class MenuBackdropSnapshot
    {
        private const int Width = 2040;
        private const int Height = 1076;
        private const string OutputPath = "Screenshots/menu_backdrop_hd.png";
        private const string AssetPath = "Assets/Resources/UI/main_menu_photo.png";

        [MenuItem("Tools/Farm3D/Capture Menu Backdrop")]
        public static void Capture()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            Game.Create();

            GameContext context = Game.Context;
            if (context == null)
            {
                throw new System.Exception("Menu backdrop: game context is missing.");
            }

            // New games start at 10:00; force the same daylight for the shot
            // even if the editor preview kept another clock time.
            context.Clock?.SetHour(10f);
            context.Environment?.SnapLighting();

            Vector3 focus = new Vector3(0f, 1.4f, -74f);
            Vector3 position = focus + new Vector3(30f, 32f, -30f);
            CaptureView(OutputPath, position, focus, 16.5f);

            Game.Shutdown();
            Debug.Log("FARM3D_MENU_BACKDROP_OK " + OutputPath);
        }

        public static void CaptureForBatch()
        {
            Capture();
        }

        private static void CaptureView(
            string path,
            Vector3 position,
            Vector3 focus,
            float orthographicSize)
        {
            var cameraGo = new GameObject("Menu Backdrop Camera");
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = orthographicSize;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 500f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.76f, 0.88f);
            camera.allowHDR = false;
            camera.allowMSAA = true;
            cameraGo.transform.position = position;
            cameraGo.transform.LookAt(focus);

            // Billboard.LateUpdate does not run in edit mode or batchmode.
            // Face every world label to this camera so signs are readable.
            float yaw = cameraGo.transform.eulerAngles.y;
            Billboard[] labels = Object.FindObjectsByType<Billboard>(FindObjectsInactive.Include);
            for (int i = 0; i < labels.Length; i++)
            {
                labels[i].transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }

            var renderTexture = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 4
            };

            camera.targetTexture = renderTexture;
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
            if (path != AssetPath)
            {
                // Keep the menu asset in sync with the latest capture. The
                // importer settings live in the .meta and are reused.
                File.Copy(path, AssetPath, true);
                AssetDatabase.ImportAsset(AssetPath, ImportAssetOptions.ForceUpdate);
                Debug.Log("FARM3D_MENU_BACKDROP_ASSET " + AssetPath);
            }

            Debug.Log("FARM3D_MENU_BACKDROP " + path);

            RenderTexture.active = previous;
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(texture);
            UnityEngine.Object.DestroyImmediate(renderTexture);
            UnityEngine.Object.DestroyImmediate(cameraGo);
        }
    }
}
