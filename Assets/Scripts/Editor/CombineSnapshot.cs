using System;
using System.IO;
using Farm3D.Core;
using Farm3D.Vehicles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Editor
{
    /// <summary>
    /// Renders the combine from six angles, twice: with the auger folded and
    /// with it swung out. Used to check where the unloading auger sits on the
    /// real model and what the added support beam looks like.
    /// </summary>
    public static class CombineSnapshot
    {
        private const int Width = 1280;
        private const int Height = 720;

        [MenuItem("Tools/Farm3D/Capture Combine Angles")]
        public static void Capture()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            Game.Create();

            GameContext context = Game.Context;
            VehicleController combine = context != null && context.Vehicles != null
                ? context.Vehicles.Combine
                : null;
            if (combine == null)
            {
                throw new Exception("Combine snapshot: no combine.");
            }

            try
            {
                Physics.SyncTransforms();
                Vector3 focus = combine.transform.position + Vector3.up * 1.5f;
                CaptureAngles(combine, focus, "stowed");

                CombineHarvester harvester = combine.GetComponent<CombineHarvester>();
                TrailerController trailer = context.Vehicles.Trailer;
                if (harvester != null && harvester.Auger != null && trailer != null)
                {
                    harvester.Tank.Add("wheat", 2500f);
                    context.Vehicles.PlaceTrailerNear(combine.transform.position);
                    harvester.UnloadTo(trailer);
                    for (int i = 0; i < 20; i++)
                    {
                        harvester.Auger.Tick(0.05f);
                    }

                    CaptureAngles(combine, focus, "deployed");
                }

                Debug.Log("FARM3D_COMBINE_SNAPSHOT_OK");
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

        private static void CaptureAngles(VehicleController combine, Vector3 focus, string tag)
        {
            Capture3DView(
                "Screenshots/combine_" + tag + "_left.png",
                focus + new Vector3(-14f, 4.5f, 0f),
                focus,
                5.4f);

            Capture3DView(
                "Screenshots/combine_" + tag + "_right.png",
                focus + new Vector3(14f, 4.5f, 0f),
                focus,
                5.4f);

            Capture3DView(
                "Screenshots/combine_" + tag + "_front.png",
                focus + new Vector3(0f, 4.5f, 14f),
                focus,
                5.4f);

            Capture3DView(
                "Screenshots/combine_" + tag + "_rear.png",
                focus + new Vector3(0f, 4.5f, -14f),
                focus,
                5.4f);

            Capture3DView(
                "Screenshots/combine_" + tag + "_top.png",
                focus + new Vector3(0f, 18f, 0.01f),
                focus,
                5.4f);

            Capture3DView(
                "Screenshots/combine_" + tag + "_iso.png",
                focus + Quaternion.Euler(0f, 135f, 0f) * new Vector3(0f, 6f, -13f),
                focus,
                5.4f);
        }

        private static void Capture3DView(
            string path,
            Vector3 position,
            Vector3 focus,
            float orthographicSize)
        {
            bool fog = RenderSettings.fog;
            AmbientMode ambientMode = RenderSettings.ambientMode;
            Color ambientSky = RenderSettings.ambientSkyColor;
            Color ambientEquator = RenderSettings.ambientEquatorColor;
            Color ambientGround = RenderSettings.ambientGroundColor;

            var cameraGo = new GameObject("Combine Snapshot Camera");
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = orthographicSize;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 400f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.70f, 0.80f, 0.88f);
            camera.allowHDR = false;
            camera.allowMSAA = true;
            cameraGo.transform.position = position;
            cameraGo.transform.LookAt(focus);

            var lightGo = new GameObject("Combine Snapshot Sun");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            lightGo.transform.rotation = Quaternion.Euler(48f, 32f, 0f);

            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.80f, 0.82f, 0.80f);
            RenderSettings.ambientEquatorColor = new Color(0.64f, 0.66f, 0.64f);
            RenderSettings.ambientGroundColor = new Color(0.44f, 0.46f, 0.44f);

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
            RenderTexture.active = previous;

            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllBytes(path, texture.EncodeToPNG());
            Debug.Log("FARM3D_COMBINE_SNAPSHOT " + path);

            UnityEngine.Object.DestroyImmediate(texture);
            camera.targetTexture = null;

            RenderSettings.fog = fog;
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientSkyColor = ambientSky;
            RenderSettings.ambientEquatorColor = ambientEquator;
            RenderSettings.ambientGroundColor = ambientGround;

            UnityEngine.Object.DestroyImmediate(renderTexture);
            UnityEngine.Object.DestroyImmediate(lightGo);
            UnityEngine.Object.DestroyImmediate(cameraGo);
        }
    }
}
