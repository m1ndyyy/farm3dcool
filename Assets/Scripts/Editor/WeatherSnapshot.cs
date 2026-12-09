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
    /// Renders the weather and season screenshots: the ground palette in
    /// summer, autumn and winter, rain and snow, and the headlight cones at
    /// night. Batch mode has no frames, so the sun is snapped to the clock and
    /// the particle systems are simulated forward before the capture.
    /// </summary>
    public static class WeatherSnapshot
    {
        private const int Width = 1600;
        private const int Height = 900;

        [MenuItem("Tools/Farm3D/Capture Weather Screenshots")]
        public static void Capture()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            Game.Create();

            GameContext context = Game.Context;
            if (context == null || context.Environment == null || context.Clock == null)
            {
                throw new System.Exception("Weather snapshot: game context is missing.");
            }

            EnvironmentSystem environment = context.Environment;
            GameClock clock = context.Clock;
            Vector3 yard = new Vector3(0f, 1.4f, -70f);

            CaptureSeason(environment, clock, 7, yard, "Screenshots/stage7_ground_summer.png");
            CaptureSeason(environment, clock, 10, yard, "Screenshots/stage7_ground_autumn.png");
            CaptureSeason(environment, clock, 1, yard, "Screenshots/stage7_ground_winter.png");

            VehicleController tractor = context.Vehicles != null ? context.Vehicles.Tractor : null;
            if (tractor != null)
            {
                // Open stretch of the driveway: no combine or barn in the
                // frame, so the headlight cones are the only light source.
                context.Vehicles.TeleportVehicle(tractor, new Vector3(2f, 0f, -82f), 0f);
            }

            Vector3 focus = tractor != null
                ? tractor.transform.position + new Vector3(0f, 1.4f, 0f)
                : yard;

            CaptureWeather(
                environment,
                clock,
                7,
                FarmWeather.Rain,
                focus,
                "Screenshots/stage7_rain.png");

            CaptureWeather(
                environment,
                clock,
                1,
                FarmWeather.Snow,
                focus,
                "Screenshots/stage7_snow.png");

            CaptureHeadlights(environment, clock, tractor, focus, "Screenshots/stage7_lights.png");

            Game.Shutdown();
            Debug.Log("FARM3D_WEATHER_SNAPSHOT_OK");
        }

        private static void CaptureSeason(
            EnvironmentSystem environment,
            GameClock clock,
            int month,
            Vector3 focus,
            string path)
        {
            clock.SetMonth(month);
            clock.SetHour(12f);
            environment.UseAutomaticWeather();
            environment.RefreshNow();
            environment.SnapLighting();

            CaptureView(
                path,
                focus + new Vector3(34f, 46f, -30f),
                focus,
                40f,
                new Color(0.62f, 0.76f, 0.88f),
                true);
        }

        private static void CaptureWeather(
            EnvironmentSystem environment,
            GameClock clock,
            int month,
            FarmWeather weather,
            Vector3 focus,
            string path)
        {
            clock.SetMonth(month);
            clock.SetHour(12f);
            environment.SetWeather(weather);
            environment.SnapLighting();
            environment.SimulateWeather(6f);
            Debug.Log("FARM3D_WEATHER_PARTICLES " + weather
                      + " rain=" + environment.RainParticleCount
                      + " snow=" + environment.SnowParticleCount);

            CaptureView(
                path,
                focus + new Vector3(9f, 5.5f, -9f),
                focus,
                9f,
                new Color(0.34f, 0.40f, 0.46f),
                false);

            environment.UseAutomaticWeather();
        }

        private static void CaptureHeadlights(
            EnvironmentSystem environment,
            GameClock clock,
            VehicleController tractor,
            Vector3 focus,
            string path)
        {
            clock.SetMonth(7);
            clock.SetHour(21.5f);
            environment.UseAutomaticWeather();
            environment.SnapLighting();
            // The previous shot left snow in the air; without frames it would
            // still be hanging here.
            environment.ClearPrecipitation();

            if (tractor != null)
            {
                VehicleLights lights = tractor.GetComponent<VehicleLights>();
                if (lights != null)
                {
                    lights.SetOn(true);
                    if (lights.TryGetBeam(0, out Vector3 beam, out Vector3 aim))
                    {
                        Debug.Log("FARM3D_WEATHER_BEAM tractor=" + tractor.transform.position
                                  + " lamp=" + beam
                                  + " aim=" + aim
                                  + " hull=" + ModelLibrary.CalculateBounds(tractor.gameObject));
                    }
                }
            }

            CaptureView(
                path,
                focus + new Vector3(-7f, 5f, -6f),
                focus + new Vector3(0f, -0.4f, 5f),
                8f,
                new Color(0.02f, 0.03f, 0.06f),
                false,
                true);
        }

        private static void CaptureView(
            string path,
            Vector3 position,
            Vector3 focus,
            float orthographicSize,
            Color background,
            bool brightAmbient,
            bool dimAmbient = false)
        {
            var cameraGo = new GameObject("Weather Snapshot Camera");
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

            bool fog = RenderSettings.fog;
            AmbientMode ambientMode = RenderSettings.ambientMode;
            Color ambientSky = RenderSettings.ambientSkyColor;
            Color ambientEquator = RenderSettings.ambientEquatorColor;
            Color ambientGround = RenderSettings.ambientGroundColor;

            GameObject lightGo = null;
            if (brightAmbient)
            {
                lightGo = new GameObject("Weather Snapshot Sun");
                Light light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.25f;
                lightGo.transform.rotation = Quaternion.Euler(48f, 32f, 0f);

                RenderSettings.fog = false;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.78f, 0.80f, 0.78f);
                RenderSettings.ambientEquatorColor = new Color(0.62f, 0.64f, 0.62f);
                RenderSettings.ambientGroundColor = new Color(0.42f, 0.44f, 0.42f);
            }
            else if (dimAmbient)
            {
                // Night shot: a moonlit ambient keeps the machine readable
                // without drowning the headlight cones.
                RenderSettings.fog = false;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.16f, 0.20f, 0.30f);
                RenderSettings.ambientEquatorColor = new Color(0.10f, 0.13f, 0.19f);
                RenderSettings.ambientGroundColor = new Color(0.05f, 0.06f, 0.09f);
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
            Debug.Log("FARM3D_WEATHER_SNAPSHOT " + path);

            RenderTexture.active = previous;
            camera.targetTexture = null;
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(renderTexture);
            Object.DestroyImmediate(cameraGo);

            if (lightGo != null)
            {
                Object.DestroyImmediate(lightGo);
            }

            RenderSettings.fog = fog;
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientSkyColor = ambientSky;
            RenderSettings.ambientEquatorColor = ambientEquator;
            RenderSettings.ambientGroundColor = ambientGround;
        }
    }
}
