using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Farm3D.Core;

namespace Farm3D.Editor
{
    /// <summary>
    /// Temporary visual check for the code-built yellow combine: it builds
    /// the procedural model on a clean ground plane and renders the same
    /// orthographic angles as the combine snapshot.
    /// </summary>
    public static class YellowCombineSnapshot
    {
        private const int Width = 1280;
        private const int Height = 720;

        [MenuItem("Tools/Farm3D/Capture Yellow Combine")]
        public static void CaptureForBatch()
        {
            Capture();
        }

        public static void Capture()
        {
            GameObject model = ModelLibrary.Load(ProceduralModels.CombineYellowPath);
            if (model == null)
            {
                Debug.LogError("YellowCombineSnapshot: model missing.");
                return;
            }

            var scene = new GameObject("Yellow Combine Scene");
            GameObject visual = Object.Instantiate(model, scene.transform, false);
            visual.name = "Combine Yellow Visual";

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.SetParent(scene.transform, false);
            ground.transform.localScale = new Vector3(2f, 1f, 2f);
            var groundRenderer = ground.GetComponent<MeshRenderer>();
            if (groundRenderer != null)
            {
                groundRenderer.sharedMaterial = Palette.GrassA;
            }

            Bounds bounds = ModelLibrary.CalculateBounds(visual);
            Vector3 focus = visual.transform.position + bounds.center;
            float ortho = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z) * 1.15f;

            Capture3DView(
                "Screenshots/yellow_combine_left.png",
                focus + new Vector3(-14f, 4.5f, 0f),
                focus,
                ortho);
            Capture3DView(
                "Screenshots/yellow_combine_front.png",
                focus + new Vector3(0f, 4.5f, 14f),
                focus,
                ortho);
            Capture3DView(
                "Screenshots/yellow_combine_rear.png",
                focus + new Vector3(0f, 4.5f, -14f),
                focus,
                ortho);
            Capture3DView(
                "Screenshots/yellow_combine_iso.png",
                focus + Quaternion.Euler(0f, 135f, 0f) * new Vector3(0f, 6f, -13f),
                focus,
                ortho);

            Object.DestroyImmediate(ground);
            Object.DestroyImmediate(scene);
            AssetDatabase.Refresh();
        }

        private static void Capture3DView(
            string path,
            Vector3 position,
            Vector3 focus,
            float orthographicSize)
        {
            var cameraGo = new GameObject("Yellow Combine Camera");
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

            var lightGo = new GameObject("Yellow Combine Sun");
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
            Debug.Log("FARM3D_YELLOW_SNAPSHOT " + path);

            Object.DestroyImmediate(texture);
            camera.targetTexture = null;

            Object.DestroyImmediate(renderTexture);
            Object.DestroyImmediate(lightGo);
            Object.DestroyImmediate(cameraGo);
        }
    }
}