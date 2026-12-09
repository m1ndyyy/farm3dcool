using System.IO;
using Farm3D.Core;
using Farm3D.Fields;
using Farm3D.Vehicles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Editor
{
    /// <summary>
    /// Renders Stage 4 verification screenshots without entering Play mode.
    /// The game world is built from code, then a temporary orthographic camera
    /// captures the tractor with its plow and a farmyard overview.
    /// </summary>
    public static class Stage4Snapshot
    {
        private const int Width = 1600;
        private const int Height = 900;

        [MenuItem("Tools/Farm3D/Capture Stage 4 Screenshots")]
        public static void Capture()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            Game.Create();

            GameContext context = Game.Context;
            if (context == null || context.Vehicles == null)
            {
                throw new System.Exception("Stage 4 snapshot: game context is missing.");
            }

            VehicleManager vehicles = context.Vehicles;
            VehicleController tractor = vehicles.Tractor;
            FieldGrid field = context.Fields.GetById("C");

            if (tractor != null && field != null)
            {
                var start = new Vector3(field.Center.x, 0f, field.Origin.z + 6f);
                vehicles.TeleportVehicle(tractor, start, 0f);
                vehicles.Enter(tractor);
                vehicles.SelectImplement(0);
                vehicles.SetWorkLowered(true);

                for (int i = 0; i < 34; i++)
                {
                    tractor.Tick(0.1f, 0.9f, 0f);
                }

                vehicles.SetWorkLowered(false);
                Debug.Log("FARM3D_STAGE4_SNAPSHOT_PLOW pos=" + tractor.transform.position
                          + " plowed=" + field.CountSoil(SoilState.Plowed)
                          + " applied=" + (vehicles.ActiveImplement != null
                              ? vehicles.ActiveImplement.AppliedTotal
                              : -1));

                Vector3 focus = tractor.transform.position + new Vector3(0f, 1.1f, 0f);
                CaptureView(
                    "Screenshots/stage4.png",
                    focus + new Vector3(9f, 11f, -9f),
                    focus,
                    7.5f,
                    new Color(0.62f, 0.76f, 0.88f));

                vehicles.ExitVehicle();
                vehicles.TeleportVehicle(tractor, new Vector3(2f, 0f, -70f), 0f);
            }

            if (vehicles.Combine != null)
            {
                var focus = new Vector3(0f, 1.4f, -70f);
                CaptureView(
                    "Screenshots/stage4_yard.png",
                    focus + new Vector3(30f, 32f, -30f),
                    focus,
                    24f,
                    new Color(0.62f, 0.76f, 0.88f));
            }

            Game.Shutdown();
            Debug.Log("FARM3D_STAGE4_SNAPSHOT_OK");
        }

        private static void CaptureView(
            string path,
            Vector3 position,
            Vector3 focus,
            float orthographicSize,
            Color background)
        {
            var cameraGo = new GameObject("Stage 4 Snapshot Camera");
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = orthographicSize;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 500f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            cameraGo.transform.position = position;
            cameraGo.transform.LookAt(focus);

            // The world clock keeps running between runs, so a shot taken at
            // night came out almost black. A flat bright ambient, fog off and
            // one temporary sun make the screenshots readable at any hour; the
            // scene settings are restored right after the frame.
            bool fog = RenderSettings.fog;
            AmbientMode ambientMode = RenderSettings.ambientMode;
            Color ambientSky = RenderSettings.ambientSkyColor;
            Color ambientEquator = RenderSettings.ambientEquatorColor;
            Color ambientGround = RenderSettings.ambientGroundColor;

            var lightGo = new GameObject("Stage 4 Snapshot Sun");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            lightGo.transform.rotation = Quaternion.Euler(48f, 32f, 0f);

            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.80f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.64f, 0.62f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.44f, 0.42f);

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
            Debug.Log("FARM3D_STAGE4_SNAPSHOT " + path);

            RenderTexture.active = previous;
            camera.targetTexture = null;
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(renderTexture);
            Object.DestroyImmediate(lightGo);
            Object.DestroyImmediate(cameraGo);

            RenderSettings.fog = fog;
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientSkyColor = ambientSky;
            RenderSettings.ambientEquatorColor = ambientEquator;
            RenderSettings.ambientGroundColor = ambientGround;
        }
    }
}
