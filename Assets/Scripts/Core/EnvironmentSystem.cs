using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Core
{
    public enum FarmWeather
    {
        Clear = 0,
        Cloudy = 1,
        Rain = 2,
        Fog = 3,
        Snow = 4
    }

    /// <summary>
    /// Day/night lighting, seasonal colors and deterministic weather. The
    /// weather is derived from the clock, so it survives save/load without
    /// extra serialized state. Rain and snow are code-built particle systems.
    /// </summary>
    public sealed class EnvironmentSystem : MonoBehaviour
    {
        private GameClock _clock;
        private Light _sun;
        private Camera _camera;
        private Renderer _ground;
        private ParticleSystem _rain;
        private ParticleSystem _snow;
        private float _rainAmount;
        private float _snowAmount;
        private bool _hasWeatherOverride;
        private FarmWeather _weatherOverride;
        private float _daylight;
        private float _daylightVelocity;
        private float _sunElevation;
        private float _sunElevationVelocity;
        private float _sunIntensity;
        private float _sunIntensityVelocity;

        public FarmWeather CurrentWeather { get; private set; } = FarmWeather.Clear;
        public string WeatherName { get; private set; } = "Ясно";
        public int TemperatureC { get; private set; } = 14;
        public float Daylight01 { get; private set; }
        public float WeatherGrowthMultiplier { get; private set; } = 1f;
        public bool WeatherOverrideActive => _hasWeatherOverride;
        public Light Sun => _sun;

        public static EnvironmentSystem Create(
            Transform parent,
            Transform world,
            GameClock clock,
            Camera camera)
        {
            var go = new GameObject("Environment");
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<EnvironmentSystem>();
            system.Initialize(world, clock, camera);
            return system;
        }

        private void Initialize(Transform world, GameClock clock, Camera camera)
        {
            _clock = clock;
            _camera = camera;
            _sun = world != null ? world.Find("Sun")?.GetComponent<Light>() : null;
            Transform ground = world != null ? world.Find("Ground") : null;
            _ground = ground != null ? ground.GetComponent<Renderer>() : null;

            BuildWeatherEffects();
            RefreshNow();
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Public so batchmode smoke tests and snapshots can force a refresh.</summary>
        public void RefreshNow()
        {
            Tick(0f);
        }

        public void Tick(float deltaTime)
        {
            if (_clock == null)
            {
                return;
            }

            UpdateWeather();
            ApplyLighting();
            UpdateParticles(deltaTime);
        }

        /// <summary>
        /// Manual weather from the time panel. It replaces the deterministic
        /// forecast until the player selects the automatic mode again.
        /// </summary>
        public void SetWeather(FarmWeather weather)
        {
            _weatherOverride = weather;
            _hasWeatherOverride = true;
            RefreshNow();
        }

        public void UseAutomaticWeather()
        {
            _hasWeatherOverride = false;
            RefreshNow();
        }

        private void UpdateWeather()
        {
            FarmWeather weather = _hasWeatherOverride
                ? _weatherOverride
                : ResolveWeather(
                    _clock.Year,
                    _clock.Month,
                    _clock.Day,
                    _clock.Hour);

            if (weather != CurrentWeather)
            {
                CurrentWeather = weather;
                WeatherName = NameFor(weather);
            }

            WeatherGrowthMultiplier = weather switch
            {
                FarmWeather.Clear => 1.05f,
                FarmWeather.Cloudy => 0.95f,
                FarmWeather.Rain => 1.1f,
                FarmWeather.Fog => 0.9f,
                FarmWeather.Snow => 0.55f,
                _ => 1f
            };

            _clock.WeatherGrowthMultiplier = WeatherGrowthMultiplier;
        }

        private void ApplyLighting()
        {
            float hour = _clock.Hour;
            // The sun arc is damped towards the target so even a jump of the
            // hour (night -> day from a panel button) slides smoothly instead
            // of snapping, exactly like the sun slowly moving across the sky.
            float targetDaylight = Mathf.Clamp01(Mathf.Sin((hour - 6f) / 15f * Mathf.PI));
            _daylight = Mathf.SmoothDamp(_daylight, targetDaylight, ref _daylightVelocity, 2f);
            Daylight01 = Mathf.Clamp01(_daylight);
            float daylight = Daylight01;

            if (_sun != null)
            {
                float targetElevation = Mathf.Lerp(-12f, 192f, Mathf.InverseLerp(6f, 21f, hour));
                _sunElevation = Mathf.SmoothDamp(_sunElevation, targetElevation, ref _sunElevationVelocity, 2f);
                float elevation = _sunElevation;

                float weatherLight = CurrentWeather switch
                {
                    FarmWeather.Clear => 1f,
                    FarmWeather.Cloudy => 0.62f,
                    FarmWeather.Rain => 0.44f,
                    FarmWeather.Fog => 0.48f,
                    FarmWeather.Snow => 0.68f,
                    _ => 1f
                };
                float targetIntensity = Mathf.Lerp(0.025f, 1.25f, daylight) * weatherLight;
                _sunIntensity = Mathf.SmoothDamp(_sunIntensity, targetIntensity, ref _sunIntensityVelocity, 2f);
                float intensity = _sunIntensity;

                _sun.transform.rotation = Quaternion.Euler(
                    elevation,
                    -35f,
                    0f);
                _sun.intensity = intensity;
                _sun.color = Color.Lerp(
                    new Color(1f, 0.62f, 0.34f),
                    new Color(1f, 0.96f, 0.86f),
                    Mathf.Clamp01(daylight * 2.2f));
                _sun.shadowStrength = Mathf.Lerp(0.2f, 0.72f, daylight);
            }

            float weatherTint = CurrentWeather switch
            {
                FarmWeather.Clear => 1f,
                FarmWeather.Cloudy => 0.72f,
                FarmWeather.Rain => 0.5f,
                FarmWeather.Fog => 0.55f,
                FarmWeather.Snow => 0.8f,
                _ => 1f
            };

            Color nightSky = new Color(0.015f, 0.022f, 0.045f);
            Color daySky = new Color(0.45f, 0.58f, 0.76f) * weatherTint;
            Color sky = Color.Lerp(nightSky, daySky, Daylight01);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = Color.Lerp(
                new Color(0.02f, 0.025f, 0.03f),
                new Color(0.40f, 0.46f, 0.38f) * weatherTint,
                Daylight01);
            RenderSettings.ambientGroundColor = Color.Lerp(
                new Color(0.01f, 0.012f, 0.015f),
                new Color(0.18f, 0.20f, 0.16f) * weatherTint,
                Daylight01);

            GetFog(CurrentWeather, out float fogStart, out float fogEnd);
            Color fogNight = new Color(0.02f, 0.03f, 0.05f);
            Color fogDay = CurrentWeather switch
            {
                FarmWeather.Rain => new Color(0.48f, 0.55f, 0.60f),
                FarmWeather.Fog => new Color(0.58f, 0.62f, 0.64f),
                FarmWeather.Snow => new Color(0.74f, 0.79f, 0.84f),
                FarmWeather.Cloudy => new Color(0.58f, 0.65f, 0.72f),
                _ => new Color(0.62f, 0.76f, 0.88f)
            };

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Color.Lerp(fogNight, fogDay, Daylight01);
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;

            if (_camera != null)
            {
                _camera.backgroundColor = Color.Lerp(fogNight, fogDay, Daylight01);
            }

            ApplySeasonColors();
            UpdateTemperature();
        }

        private void ApplySeasonColors()
        {
            Color groundTint;
            Color leafA;
            Color leafB;

            if (_clock.Month == 12 || _clock.Month <= 2)
            {
                groundTint = new Color(1.32f, 1.36f, 1.42f);
                leafA = new Color(0.62f, 0.69f, 0.73f);
                leafB = new Color(0.53f, 0.60f, 0.66f);
            }
            else if (_clock.Month <= 5)
            {
                groundTint = new Color(1.04f, 1.16f, 0.92f);
                leafA = new Color(0.30f, 0.58f, 0.24f);
                leafB = new Color(0.38f, 0.66f, 0.28f);
            }
            else if (_clock.Month <= 8)
            {
                groundTint = new Color(0.88f, 1.05f, 0.82f);
                leafA = new Color(0.22f, 0.48f, 0.17f);
                leafB = new Color(0.28f, 0.55f, 0.21f);
            }
            else
            {
                groundTint = new Color(1.22f, 0.88f, 0.58f);
                leafA = new Color(0.72f, 0.46f, 0.14f);
                leafB = new Color(0.62f, 0.34f, 0.11f);
            }

            if (_ground != null && _ground.material != null)
            {
                _ground.material.color = groundTint;
            }

            Palette.LeafA.color = leafA;
            Palette.LeafB.color = leafB;
        }

        private void UpdateTemperature()
        {
            int baseTemperature;
            if (_clock.Month == 12 || _clock.Month <= 2)
            {
                baseTemperature = -8;
            }
            else if (_clock.Month <= 5)
            {
                baseTemperature = 10;
            }
            else if (_clock.Month <= 8)
            {
                baseTemperature = 24;
            }
            else
            {
                baseTemperature = 9;
            }

            int weatherOffset = CurrentWeather switch
            {
                FarmWeather.Rain => -3,
                FarmWeather.Snow => -5,
                FarmWeather.Fog => -2,
                FarmWeather.Cloudy => -1,
                _ => 0
            };

            TemperatureC = baseTemperature
                           + Mathf.RoundToInt(Daylight01 * 6f)
                           + weatherOffset;
        }

        private void BuildWeatherEffects()
        {
            _rain = CreateRain();
            _snow = CreateSnow();
        }

        private ParticleSystem CreateRain()
        {
            var go = new GameObject("Rain");
            go.transform.SetParent(transform, false);

            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(18f, 28f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.06f);
            main.startColor = new Color(0.72f, 0.82f, 0.95f, 0.65f);
            main.maxParticles = 2200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.9f;

            var emission = system.emission;
            emission.rateOverTime = 0f;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(90f, 1f, 90f);
            shape.position = new Vector3(0f, 26f, 0f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.08f;
            renderer.lengthScale = 3f;
            renderer.sharedMaterial = CreateParticleMaterial("Rain Material");

            system.Play();
            return system;
        }

        private ParticleSystem CreateSnow()
        {
            var go = new GameObject("Snow");
            go.transform.SetParent(transform, false);

            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startColor = new Color(0.95f, 0.97f, 1f, 0.9f);
            main.maxParticles = 1600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.05f;

            var emission = system.emission;
            emission.rateOverTime = 0f;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(80f, 1f, 80f);
            shape.position = new Vector3(0f, 22f, 0f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = CreateParticleMaterial("Snow Material");

            system.Play();
            return system;
        }

        private static Material CreateParticleMaterial(string name)
        {
            Shader shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            var material = new Material(shader)
            {
                name = name,
                color = Color.white
            };
            return material;
        }

        private void UpdateParticles(float deltaTime)
        {
            if (_rain == null || _snow == null)
            {
                return;
            }

            float targetRain = CurrentWeather == FarmWeather.Rain ? 1f : 0f;
            float targetSnow = CurrentWeather == FarmWeather.Snow ? 1f : 0f;
            float lerp = deltaTime > 0f ? Mathf.Clamp01(deltaTime * 1.6f) : 1f;
            _rainAmount = Mathf.Lerp(_rainAmount, targetRain, lerp);
            _snowAmount = Mathf.Lerp(_snowAmount, targetSnow, lerp);

            var rainEmission = _rain.emission;
            rainEmission.rateOverTime = _rainAmount * 1100f;

            var snowEmission = _snow.emission;
            snowEmission.rateOverTime = _snowAmount * 650f;

            Vector3 focus = ResolveFocus();
            _rain.transform.position = new Vector3(focus.x, 0f, focus.z);
            _snow.transform.position = new Vector3(focus.x, 0f, focus.z);
        }

        private static Vector3 ResolveFocus()
        {
            GameContext context = Game.Context;
            if (context == null)
            {
                return Vector3.zero;
            }

            if (context.Vehicles != null && context.Vehicles.ActiveVehicle != null)
            {
                return context.Vehicles.ActiveVehicle.transform.position;
            }

            if (context.Player != null)
            {
                return context.Player.transform.position;
            }

            return Vector3.zero;
        }

        private static FarmWeather ResolveWeather(int year, int month, int day, float hour)
        {
            int block = Mathf.FloorToInt(Mathf.Clamp(hour, 0f, 23.99f) / 6f);
            int seed = (year * 12 + month) * 37 + day * 7 + block * 131;
            int roll = Mathf.Abs(Hash(seed)) % 100;

            bool winter = month == 12 || month <= 2;
            if (winter)
            {
                if (roll < 34)
                {
                    return FarmWeather.Snow;
                }

                if (roll < 56)
                {
                    return FarmWeather.Cloudy;
                }

                return roll < 68 ? FarmWeather.Fog : FarmWeather.Clear;
            }

            if (roll < 46)
            {
                return FarmWeather.Clear;
            }

            if (roll < 70)
            {
                return FarmWeather.Cloudy;
            }

            return roll < 88 ? FarmWeather.Rain : FarmWeather.Fog;
        }

        private static int Hash(int value)
        {
            unchecked
            {
                uint x = (uint)value;
                x ^= x >> 16;
                x *= 0x7feb352d;
                x ^= x >> 15;
                x *= 0x846ca68b;
                x ^= x >> 16;
                return (int)(x & 0x7fffffff);
            }
        }

        private static string NameFor(FarmWeather weather)
        {
            return weather switch
            {
                FarmWeather.Clear => "Ясно",
                FarmWeather.Cloudy => "Облачно",
                FarmWeather.Rain => "Дождь",
                FarmWeather.Fog => "Туман",
                FarmWeather.Snow => "Снег",
                _ => "Ясно"
            };
        }

        private static void GetFog(FarmWeather weather, out float start, out float end)
        {
            switch (weather)
            {
                case FarmWeather.Fog:
                    start = 12f;
                    end = 95f;
                    break;

                case FarmWeather.Rain:
                    start = 45f;
                    end = 155f;
                    break;

                case FarmWeather.Snow:
                    start = 35f;
                    end = 140f;
                    break;

                case FarmWeather.Cloudy:
                    start = 100f;
                    end = 260f;
                    break;

                default:
                    start = 130f;
                    end = 330f;
                    break;
            }
        }
    }
}
