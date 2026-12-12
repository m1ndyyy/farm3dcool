using System;
using System.Collections.Generic;
using System.IO;
using Farm3D.Core;
using Farm3D.UI;
using Farm3D.Vehicles;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Farm3D.Editor
{
    /// <summary>
    /// Renders the separate machinery dealership east of the farm: the aerial
    /// lot, the four open hangars, a machine delivered into the first bay and
    /// the walk-up shop office. Runs without entering Play mode, so the same
    /// method can be used from batchmode.
    /// </summary>
    public static class ShopSnapshot
    {
        private const int Width = 1600;
        private const int Height = 900;

        [MenuItem("Tools/Farm3D/Capture Shop Screenshots")]
        public static void Capture()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            Game.Create();

            GameContext context = Game.Context;
            if (context == null || context.Vehicles == null || context.Shop == null)
            {
                throw new Exception("Shop snapshot: game context is missing.");
            }

            try
            {
                Physics.SyncTransforms();

                // Aerial view: office, apron, four hangars, access road and
                // the east gate of the farm must read as one dealership.
                Capture3DView(
                    "Screenshots/stage7_shop_area.png",
                    new Vector3(70f, 62f, -160f),
                    new Vector3(70f, 0f, -98f),
                    38f);

                // Deliver a tractor into the first bay. The other three bays
                // stay free, matching the occupancy rule of the buy flow.
                context.Wallet.Add(60000);
                MachineDefinition tractor = context.Shop.Catalog != null
                    ? context.Shop.Catalog.Get("tractor")
                    : null;
                int clearBefore = context.Vehicles.ClearHangarCount;
                bool delivered = tractor != null && context.Shop.Buy(tractor.Id);
                Physics.SyncTransforms();

                Capture3DView(
                    "Screenshots/stage7_shop_hangars.png",
                    new Vector3(74f, 9f, -80f),
                    new Vector3(74f, 1.8f, -108f),
                    18f);

                HangarBay firstBay = ShopArea.Bays.Length > 0 ? ShopArea.Bays[0] : null;
                if (firstBay != null)
                {
                    Capture3DView(
                        "Screenshots/stage7_shop_delivery.png",
                        new Vector3(48f, 3.6f, -90f),
                        new Vector3(56f, 1.2f, -106f),
                        7f);

                    CaptureRoofFade(context, firstBay);
                }

                CaptureShopOffice();

                CaptureShopPanel(context);

                Debug.Log(
                    "FARM3D_SHOP_SNAPSHOT_OK delivered="
                    + delivered
                    + " clearBefore="
                    + clearBefore
                    + " clearAfter="
                    + context.Vehicles.ClearHangarCount);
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

        /// <summary>
        /// Office close-up. Distant field and sell-point labels would cross the
        /// dealership signs in this framing, so only the two shop signs stay
        /// visible for this one shot; everything is restored afterwards. The
        /// camera sits south of the office: the entrance arch reads on the
        /// left, the roof sign on the right, and the walk-up counter stays
        /// visible without turning the office into a dark side wall.
        /// </summary>
        private static void CaptureShopOffice()
        {
            var hiddenLabels = new List<GameObject>();
            TextMeshPro[] labels = UnityEngine.Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Include);
            for (int i = 0; i < labels.Length; i++)
            {
                TextMeshPro label = labels[i];
                if (label == null || label.text == null)
                {
                    continue;
                }

                bool isShopSign = label.text.Contains("МАГАЗИН")
                                  || label.text.Contains("ТЕХНИКА");
                if (!isShopSign)
                {
                    hiddenLabels.Add(label.gameObject);
                    label.gameObject.SetActive(false);
                }
            }

            try
            {
                Capture3DView(
                    "Screenshots/stage7_shop_office.png",
                    new Vector3(49f, 3.4f, -92f),
                    new Vector3(43.5f, 2.4f, -71f),
                    10.8f);
            }
            finally
            {
                for (int i = 0; i < hiddenLabels.Count; i++)
                {
                    if (hiddenLabels[i] != null)
                    {
                        hiddenLabels[i].SetActive(true);
                    }
                }
            }
        }

        /// <summary>
        /// Roof fade check. The same bay is rendered twice from the gameplay
        /// camera angle: once with the player outside (solid roof) and once
        /// with the player inside the bay (transparent roof, machine visible).
        /// Update does not run in batchmode, so the fade is stepped by hand.
        /// </summary>
        private static void CaptureRoofFade(GameContext context, HangarBay bay)
        {
            Transform hangar = context.World != null
                ? context.World.Find("Machinery Shop/Hangar 1")
                : null;
            HangarRoofFade fade = hangar != null ? hangar.GetComponent<HangarRoofFade>() : null;
            if (fade == null)
            {
                Debug.LogWarning("Farm3D shop snapshot: HangarRoofFade is missing on Hangar 1.");
                return;
            }

            Vector3 bayCenter = new Vector3(bay.Center.x, 0f, bay.Center.z);
            Vector3 eye = new Vector3(0f, 23f, -40f);
            float orthoSize = 13f;

            Vector3 outside = bayCenter + new Vector3(0f, 0f, 26f);
            fade.Tick(30f, outside);
            Capture3DView(
                "Screenshots/stage7_hangar_roof_solid.png",
                bayCenter + eye,
                bayCenter,
                orthoSize);

            Vector3 inside = bayCenter + new Vector3(-2.6f, 0f, 1.5f);
            fade.Tick(30f, inside);
            Capture3DView(
                "Screenshots/stage7_hangar_roof_faded.png",
                inside + eye,
                inside,
                orthoSize);

            fade.Tick(30f, outside);
            Debug.Log("FARM3D_SHOP_ROOF_FADE alpha=" + fade.Alpha.ToString("0.00")
                      + " hidden=" + fade.IsHidden);
        }

        private static void CaptureShopPanel(GameContext context)
        {
            if (context.UI == null || context.UI.Panels == null)
            {
                return;
            }

            Canvas canvas = context.UI.GetComponent<Canvas>();
            CanvasScaler scaler = context.UI.GetComponent<CanvasScaler>();
            RenderMode previousMode = canvas.renderMode;
            Camera previousCamera = canvas.worldCamera;
            float previousPlaneDistance = canvas.planeDistance;
            float previousScaleFactor = scaler != null ? scaler.scaleFactor : 1f;

            var cameraGo = new GameObject("Shop UI Camera");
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

            context.UI.Panels.Show(GamePanel.Shop);
            Canvas.ForceUpdateCanvases();
            Capture(camera, renderTexture, "Screenshots/stage7_shop_panel.png");
            context.UI.Panels.Close();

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
            Debug.Log("FARM3D_SHOP_SNAPSHOT " + path);

            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(texture);
        }

        /// <summary>
        /// Plain 3D scene view rendered with its own camera and a fixed daylight
        /// sun. The world clock can be at night in the saved scene, so fog is
        /// disabled and ambient is brightened only for the captured frame.
        /// </summary>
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

            var cameraGo = new GameObject("Shop Snapshot Camera");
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

            // Billboard.LateUpdate does not run in edit mode/batchmode, so
            // orient every world label to the capture camera just like the
            // runtime component would. Otherwise signs read mirrored.
            Billboard[] labels = UnityEngine.Object.FindObjectsByType<Billboard>(FindObjectsInactive.Include);
            float yaw = cameraGo.transform.eulerAngles.y;
            for (int i = 0; i < labels.Length; i++)
            {
                labels[i].transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }

            var lightGo = new GameObject("Shop Snapshot Sun");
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
            Capture(camera, renderTexture, path);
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

