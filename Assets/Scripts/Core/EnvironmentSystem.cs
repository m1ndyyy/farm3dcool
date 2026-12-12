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
    /// Day/night lighting, seasonal colors and scheduled weather. The whole
    /// forecast is a pure function of the clock, so it survives save/load
    /// without extra serialized state. Weather events start every third game
    /// day, last a season-dependent number of hours and then give way to
    /// clear skies. Rain and snow are code-built particle systems.
    /// </summary>
    public sealed class EnvironmentSystem : MonoBehaviour
    {
        /// <summary>Game days between two scheduled weather events.</summary>
        public const int EventPeriodDays = 3;

        // Seasonal ground palette: the checker texture of the ground plane is
        // repainted, because a plain material tint is invisible on top of the
        // already saturated grass texture.
        private static readonly Color WinterLight = new Color(0.88f, 0.92f, 0.97f);
        private static readonly Color WinterDark = new Color(0.80f, 0.86f, 0.93f);
        private static readonly Color SpringLight = new Color(0.44f, 0.66f, 0.31f);
        private static readonly Color SpringDark = new Color(0.34f, 0.56f, 0.26f);
        private static readonly Color SummerLight = new Color(0.36f, 0.55f, 0.24f);
        private static readonly Color SummerDark = new Color(0.27f, 0.45f, 0.19f);
        private static readonly Color AutumnLight = new Color(0.62f, 0.51f, 0.27f);
        private static readonly Color AutumnDark = new Color(0.49f, 0.39f, 0.20f);

        private GameClock _clock;
        private Light _sun;
        private Camera _camera;
        private Renderer _ground;
        private Texture2D _groundTexture;
        private Color _groundLight = SummerLight;
        private Color _groundDark = SummerDark;
        private Color _groundLightTarget = SummerLight;
        private Color _groundDarkTarget = SummerDark;
        private float _groundRepaintTimer;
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
        private bool _snapLighting;

        public FarmWeather CurrentWeather { get; private set; } = FarmWeather.Clear;
        public string WeatherName { get; private set; } = "Ясно";
        public int TemperatureC { get; private set; } = 14;
        public float Daylight01 { get; private set; }
        public float WeatherGrowthMultiplier { get; private set; } = 1f;
        public bool WeatherOverrideActive => _hasWeatherOverride;
        public Light Sun => _sun;

        /// <summary>Game hours left before the running weather event ends.</summary>
        public float WeatherHoursLeft { get; private set; }
        public Color SeasonGroundLightColor => _groundLightTarget;
        public bool GroundPaletteReady => _groundTexture != null;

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
            CacheGround(world);

            BuildWeatherEffects();
            // New games start at 10:00; jump straight to that lighting instead
            // of SmoothDamp-ing from the default night state for the first
            // seconds. Loading a save calls SnapLighting for the same reason.
            SnapLighting();
        }

        /// <summary>
        /// Finds the ground plane and takes a private copy of its checker
        /// texture so the seasonal repaint never edits the shared asset.
        /// </summary>
        private void CacheGround(Transform world)
        {
            Transform ground = world != null ? world.Find("Ground") : null;
            if (ground == null)
            {
                Debug.LogWarning("Farm3D: ground plane not found, seasonal colors are disabled.");
                return;
            }

            _ground = ground.GetComponent<Renderer>();
            if (_ground == null)
            {
                return;
            }

            Material material = _ground.material;
            Texture texture = material != null ? material.mainTexture : null;
            _groundTexture = texture as Texture2D;
            if (_groundTexture == null)
            {
                _groundTexture = CreateGroundTexture(64);
                material.mainTexture = _groundTexture;
            }

            RepaintGround(true);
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

        /// <summary>
        /// Jumps the sun, ambient and fog to the current clock instead of the
        /// smooth damp, so a batchmode screenshot does not need frames.
        /// </summary>
        public void SnapLighting()
        {
            _snapLighting = true;
            Tick(0f);
            _snapLighting = false;
        }

        /// <summary>Runs the particle systems for a few seconds without frames.</summary>
        public void SimulateWeather(float seconds)
        {
            if (_rain != null && _rain.gameObject.activeInHierarchy)
            {
                _rain.Simulate(seconds, true, true);
            }

            if (_snow != null && _snow.gameObject.activeInHierarchy)
            {
                _snow.Simulate(seconds, true, true);
            }
        }

        /// <summary>Live particle counts, for the batchmode snapshots and smoke test.</summary>
        public int RainParticleCount => _rain != null ? _rain.particleCount : 0;
        public int SnowParticleCount => _snow != null ? _snow.particleCount : 0;

        /// <summary>
        /// Kills every live drop and flake at once. Used by the batchmode
        /// snapshots, where no frames run and the fade-out would otherwise
        /// leave the previous weather hanging in the shot.
        /// </summary>
        public void ClearPrecipitation()
        {
            _rainAmount = 0f;
            _snowAmount = 0f;

            if (_rain != null)
            {
                _rain.Clear(true);
            }

            if (_snow != null)
            {
                _snow.Clear(true);
            }
        }

        public void Tick(float deltaTime)
        {
            if (_clock == null)
            {
                return;
            }

            UpdateWeather();
            ApplyLighting();
            UpdateGroundPalette(deltaTime);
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
            FarmWeather weather;
            if (_hasWeatherOverride)
            {
                weather = _weatherOverride;
                WeatherHoursLeft = 0f;
            }
            else
            {
                weather = ResolveWeather(
                    _clock.Year,
                    _clock.Month,
                    _clock.Day,
                    _clock.Hour,
                    out float hoursLeft);
                WeatherHoursLeft = hoursLeft;
            }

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
            if (_snapLighting)
            {
                _daylight = targetDaylight;
                _daylightVelocity = 0f;
            }
            else
            {
                _daylight = Mathf.SmoothDamp(_daylight, targetDaylight, ref _daylightVelocity, 2f);
            }

            Daylight01 = Mathf.Clamp01(_daylight);
            float daylight = Daylight01;

            if (_sun != null)
            {
                float targetElevation = Mathf.Lerp(-12f, 192f, Mathf.InverseLerp(6f, 21f, hour));
                if (_snapLighting)
                {
                    _sunElevation = targetElevation;
                    _sunElevationVelocity = 0f;
                }
                else
                {
                    _sunElevation = Mathf.SmoothDamp(_sunElevation, targetElevation, ref _sunElevationVelocity, 2f);
                }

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
                if (_snapLighting)
                {
                    _sunIntensity = targetIntensity;
                    _sunIntensityVelocity = 0f;
                }
                else
                {
                    _sunIntensity = Mathf.SmoothDamp(_sunIntensity, targetIntensity, ref _sunIntensityVelocity, 2f);
                }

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
            Color leafA;
            Color leafB;

            if (_clock.Month == 12 || _clock.Month <= 2)
            {
                _groundLightTarget = WinterLight;
                _groundDarkTarget = WinterDark;
                leafA = new Color(0.62f, 0.69f, 0.73f);
                leafB = new Color(0.53f, 0.60f, 0.66f);
            }
            else if (_clock.Month <= 5)
            {
                _groundLightTarget = SpringLight;
                _groundDarkTarget = SpringDark;
                leafA = new Color(0.30f, 0.58f, 0.24f);
                leafB = new Color(0.38f, 0.66f, 0.28f);
            }
            else if (_clock.Month <= 8)
            {
                _groundLightTarget = SummerLight;
                _groundDarkTarget = SummerDark;
                leafA = new Color(0.22f, 0.48f, 0.17f);
                leafB = new Color(0.28f, 0.55f, 0.21f);
            }
            else
            {
                _groundLightTarget = AutumnLight;
                _groundDarkTarget = AutumnDark;
                leafA = new Color(0.72f, 0.46f, 0.14f);
                leafB = new Color(0.62f, 0.34f, 0.11f);
            }

            Palette.LeafA.color = leafA;
            Palette.LeafB.color = leafB;
        }

        /// <summary>
        /// Eases the ground checker towards the current season and repaints
        /// the texture while it moves. Repainting is throttled: the 64x64
        /// texture costs very little, but a new upload every frame is pointless.
        /// </summary>
        private void UpdateGroundPalette(float deltaTime)
        {
            if (_groundTexture == null)
            {
                return;
            }

            bool settled = ColorDistance(_groundLight, _groundLightTarget) < 0.002f
                           && ColorDistance(_groundDark, _groundDarkTarget) < 0.002f;
            if (settled)
            {
                return;
            }

            float lerp = deltaTime > 0f
                ? Mathf.Clamp01(deltaTime * 1.5f)
                : 1f;
            _groundLight = Color.Lerp(_groundLight, _groundLightTarget, lerp);
            _groundDark = Color.Lerp(_groundDark, _groundDarkTarget, lerp);

            _groundRepaintTimer -= deltaTime;
            if (_groundRepaintTimer > 0f && deltaTime > 0f)
            {
                return;
            }

            _groundRepaintTimer = 0.12f;
            RepaintGround(false);
        }

        private void RepaintGround(bool snap)
        {
            if (_groundTexture == null)
            {
                return;
            }

            if (snap)
            {
                _groundLight = _groundLightTarget;
                _groundDark = _groundDarkTarget;
            }

            int width = _groundTexture.width;
            int height = _groundTexture.height;
            int cell = Mathf.Max(2, width / 8);

            var pixels = new Color32[width * height];
            Color32 light = _groundLight;
            Color32 dark = _groundDark;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool even = ((x / cell) + (y / cell)) % 2 == 0;
                    pixels[y * width + x] = even ? light : dark;
                }
            }

            _groundTexture.SetPixels32(pixels);
            _groundTexture.Apply(false, false);

            if (_ground != null && _ground.material != null)
            {
                // The tint must stay white: the checker already carries the
                // season, a tinted copy would double-multiply the color.
                _ground.material.color = Color.white;
            }
        }

        private static float ColorDistance(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
        }

        private static Texture2D CreateGroundTexture(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Ground Checker (Seasonal)",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };
            return texture;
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
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.3f, 1.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(13f, 18f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.035f);
            main.startColor = new Color(0.76f, 0.85f, 0.96f, 0.5f);
            main.maxParticles = 2600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 1f;

            var emission = system.emission;
            emission.rateOverTime = 0f;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            // A box emits along its local +Z. Rotating the shape 90 degrees
            // around X makes the drops spawn downwards instead of sideways,
            // which is what "rain falling from the sky" looks like.
            shape.rotation = new Vector3(90f, 0f, 0f);
            shape.scale = new Vector3(90f, 90f, 1f);
            shape.position = new Vector3(0f, 26f, 0f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.045f;
            renderer.lengthScale = 0.6f;
            renderer.cameraVelocityScale = 0f;
            renderer.sharedMaterial = CreateParticleMaterial("Rain Material", CreateRainStreak());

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
            main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 11f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.15f);
            main.startColor = new Color(0.98f, 0.99f, 1f, 0.9f);
            main.maxParticles = 3200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.06f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotation3D = false;

            var emission = system.emission;
            emission.rateOverTime = 0f;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.rotation = new Vector3(90f, 0f, 0f);
            shape.scale = new Vector3(70f, 70f, 1f);
            // Low enough that a flake reaches the ground inside its lifetime
            // even at the slow, gentle fall speed.
            shape.position = new Vector3(0f, 14f, 0f);

            // Slow swirl turns straight falling flakes into a gentle drift.
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = new ParticleSystem.MinMaxCurve(0.55f);
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.35f;
            noise.damping = true;
            noise.octaveCount = 2;

            // Fade in and out so a snowfall never pops on or off.
            var colorOverLifetime = system.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(CreateSnowFade());

            var sizeOverLifetime = system.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(
                1f,
                new AnimationCurve(
                    new Keyframe(0f, 0.55f),
                    new Keyframe(0.15f, 1f),
                    new Keyframe(0.85f, 1f),
                    new Keyframe(1f, 0.4f)));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = CreateParticleMaterial("Snow Material", CreateSoftDot());

            system.Play();
            return system;
        }

        private static Gradient CreateSnowFade()
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.08f),
                    new GradientAlphaKey(1f, 0.8f),
                    new GradientAlphaKey(0f, 1f)
                });
            return gradient;
        }

        /// <summary>
        /// Soft round sprite for snow flakes: a plain quad looks like falling
        /// paper squares, a radial alpha gradient looks like snow.
        /// </summary>
        private static Texture2D CreateSoftDot()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Soft Snow Dot",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color32[size * size];
            float center = (size - 1) * 0.5f;
            float radius = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Mathf.Sqrt(
                        (x - center) * (x - center) + (y - center) * (y - center)) / radius;
                    // Smooth radial falloff: a hard edge would read as falling
                    // paper squares instead of soft flakes.
                    float alpha = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(distance));
                    alpha *= alpha;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        /// <summary>
        /// A single drop sprite: a vertical streak that fades at both ends and
        /// at the sides. Stretch rendering stretches it along the velocity, so
        /// a soft sprite turns into a rain line instead of a white stick.
        /// </summary>
        private static Texture2D CreateRainStreak()
        {
            const int width = 16;
            const int height = 64;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Rain Streak",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                float vertical = Mathf.SmoothStep(0f, 1f, Mathf.Min(v, 1f - v) * 4f);
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    float horizontal = Mathf.SmoothStep(1f, 0f, Mathf.Abs(u - 0.5f) * 2f);
                    float alpha = Mathf.Clamp01(vertical * horizontal);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private static Material CreateParticleMaterial(string name, Texture texture)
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

            if (texture != null)
            {
                material.mainTexture = texture;
            }

            // The default mode of Particles/Standard Unlit is opaque, which
            // turned every snow flake into a hard white square and every drop
            // into a solid stick. Alpha blending is what makes them read as
            // water and snow.
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.SetInt("_Mode", 2);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = (int)RenderQueue.Transparent;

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
            snowEmission.rateOverTime = _snowAmount * 900f;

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

        /// <summary>
        /// Describes the event that starts on the given day. The start is the
        /// hour of that day, not an absolute clock value. Exposed for the
        /// batchmode smoke test and the calendar panel.
        /// </summary>
        public bool TryGetScheduledEvent(
            int year,
            int month,
            int day,
            out FarmWeather weather,
            out float startHour,
            out float durationHours)
        {
            int daysPerMonth = Mathf.Max(1, _clock != null ? _clock.DaysPerMonth : 30);
            int dayIndex = ((year - 1) * 12 + (month - 1)) * daysPerMonth + (day - 1);
            bool found = TryGetEvent(dayIndex, daysPerMonth, out weather, out float absoluteStart, out durationHours);
            startHour = found ? absoluteStart - dayIndex * 24f : 0f;
            return found;
        }

        /// <summary>
        /// Weather at the given moment. Every third day a season-appropriate
        /// event starts (rain, snow, fog or a cloudy spell), lasts a fixed
        /// number of game hours and then the sky clears again. Because the
        /// whole schedule is hashed from the date it needs no save state.
        /// </summary>
        public FarmWeather ForecastAt(int year, int month, int day, float hour)
        {
            int daysPerMonth = Mathf.Max(1, _clock != null ? _clock.DaysPerMonth : 30);
            return ResolveWeather(year, month, day, hour, daysPerMonth, out _);
        }

        private FarmWeather ResolveWeather(
            int year,
            int month,
            int day,
            float hour,
            out float hoursLeft)
        {
            return ResolveWeather(year, month, day, hour, Mathf.Max(1, _clock.DaysPerMonth), out hoursLeft);
        }

        private static FarmWeather ResolveWeather(
            int year,
            int month,
            int day,
            float hour,
            int daysPerMonth,
            out float hoursLeft)
        {
            int dayIndex = ((year - 1) * 12 + (month - 1)) * daysPerMonth + (day - 1);
            float absoluteHour = dayIndex * 24f + Mathf.Clamp(hour, 0f, 23.9999f);

            // Events may run past midnight (a long snowfall starts late and
            // ends two days later), so the previous two days are checked too.
            for (int back = 0; back <= 2; back++)
            {
                if (!TryGetEvent(dayIndex - back, daysPerMonth, out FarmWeather weather, out float start, out float duration))
                {
                    continue;
                }

                if (absoluteHour >= start && absoluteHour < start + duration)
                {
                    hoursLeft = start + duration - absoluteHour;
                    return weather;
                }
            }

            hoursLeft = 0f;
            return CalmWeather(dayIndex, month);
        }

        /// <summary>
        /// Builds the weather event that starts on the given day, or returns
        /// false when that day is not an event day. The start is an absolute
        /// game hour (day index * 24 + hour of day) between 5:00 and 18:00 so
        /// the event is visible during daylight.
        /// </summary>
        private static bool TryGetEvent(
            int dayIndex,
            int daysPerMonth,
            out FarmWeather weather,
            out float startHour,
            out float durationHours)
        {
            weather = FarmWeather.Clear;
            startHour = 0f;
            durationHours = 0f;

            if (dayIndex < 0 || dayIndex % EventPeriodDays != 0)
            {
                return false;
            }

            int yearLength = 12 * daysPerMonth;
            int month = (dayIndex % yearLength) / daysPerMonth + 1;
            int roll = Mathf.Abs(Hash(dayIndex * 977 + 613)) % 100;
            float variation = (Mathf.Abs(Hash(dayIndex * 3121 + 17)) % 1000) / 1000f;

            bool winter = month == 12 || month <= 2;
            if (winter)
            {
                if (roll < 58)
                {
                    weather = FarmWeather.Snow;
                    durationHours = 20f + variation * 22f;
                }
                else if (roll < 82)
                {
                    weather = FarmWeather.Fog;
                    durationHours = 8f + variation * 8f;
                }
                else
                {
                    weather = FarmWeather.Cloudy;
                    durationHours = 10f + variation * 10f;
                }
            }
            else if (month <= 5)
            {
                if (roll < 46)
                {
                    weather = FarmWeather.Rain;
                    durationHours = 10f + variation * 12f;
                }
                else if (roll < 68)
                {
                    weather = FarmWeather.Fog;
                    durationHours = 6f + variation * 8f;
                }
                else
                {
                    weather = FarmWeather.Cloudy;
                    durationHours = 8f + variation * 10f;
                }
            }
            else if (month <= 8)
            {
                if (roll < 40)
                {
                    weather = FarmWeather.Rain;
                    durationHours = 5f + variation * 7f;
                }
                else if (roll < 58)
                {
                    weather = FarmWeather.Fog;
                    durationHours = 4f + variation * 5f;
                }
                else
                {
                    weather = FarmWeather.Cloudy;
                    durationHours = 6f + variation * 8f;
                }
            }
            else
            {
                if (roll < 54)
                {
                    weather = FarmWeather.Rain;
                    durationHours = 14f + variation * 14f;
                }
                else if (roll < 80)
                {
                    weather = FarmWeather.Fog;
                    durationHours = 10f + variation * 10f;
                }
                else
                {
                    weather = FarmWeather.Cloudy;
                    durationHours = 10f + variation * 10f;
                }
            }

            startHour = dayIndex * 24f + 5f + variation * 13f;
            return true;
        }

        /// <summary>Sky on days without a weather event: mostly clear.</summary>
        private static FarmWeather CalmWeather(int dayIndex, int month)
        {
            int roll = Mathf.Abs(Hash(dayIndex * 577 + 91)) % 100;
            bool winter = month == 12 || month <= 2;
            if (winter)
            {
                return roll < 46 ? FarmWeather.Cloudy : FarmWeather.Clear;
            }

            return roll < 26 ? FarmWeather.Cloudy : FarmWeather.Clear;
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
