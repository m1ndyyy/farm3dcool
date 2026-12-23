using Farm3D.Vehicles;
using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Mixes the whole game sound in one place: engine, header, grain stream,
    /// rain, wind and the interface taps. All clips come from AudioLibrary, so
    /// no external file is needed.
    /// </summary>
    /// <remarks>
    /// The system reads the active machine and the weather from the session
    /// context on every frame instead of being driven from the vehicle code:
    /// one listener for the whole farm keeps the mixing simple and there is
    /// nothing to unregister when a machine is bought or sold.
    /// </remarks>
    public sealed class AudioSystem : MonoBehaviour
    {
        private const string MuteKey = "Farm3D.Muted";
        private const string VolumeKey = "Farm3D.Volume";

        private const float EngineIdleVolume = 0.09f;
        private const float EngineMaxVolume = 0.22f;
        private const float EngineIdlePitch = 0.72f;
        private const float EngineMaxPitch = 1.35f;
        private const float WorkVolume = 0.3f;
        private const float FieldWorkVolume = 0.22f;
        private const float PourVolume = 0.34f;
        private const float RainMaxVolume = 0.24f;
        private const float WindMaxVolume = 0.12f;
        private const float MusicVolume = 0.14f;
        private const float ImpactVolume = 0.5f;

        private AudioSource _engine;
        private AudioSource _work;
        private AudioSource _fieldWork;
        private AudioSource _pour;
        private AudioSource _weather;
        private AudioSource _music;
        private AudioSource _effects;

        private AudioClip _engineLight;
        private AudioClip _engineHeavy;
        private AudioClip _v12;
        private int _gear;
        private static readonly float[] ShiftSpeeds = { 0f, 9f, 17f, 26f, 33f, 38f };
        public bool UsingV12 => _v12 != null && _engine.clip == _v12;
        private AudioClip _harvest;
        private AudioClip _fieldWorkClip;
        private AudioClip _pourClip;
        private AudioClip _serviceClip;
        private AudioClip _impact;
        private AudioClip _click;
        private AudioClip _confirm;
        private AudioClip _tankWarning;
        private AudioClip _error;
        private AudioClip _sale;
        private AudioClip _rain;
        private AudioClip _wind;
        private AudioClip _musicClip;

        private bool _muted;
        private float _volume = 0.8f;
        private float _engineTarget;
        private float _workTarget;
        private float _fieldWorkTarget;
        private float _pourTarget;
        private float _weatherTarget;
        private AudioClip _weatherClip;
        private AudioClip _engineClip;
        private bool _heavyEngine;
        private float _enginePitch = 1f;
        private float _lastClickTime = -1f;

        /// <summary>True while every channel is silenced.</summary>
        public bool Muted => _muted;

        /// <summary>Master volume, 0..1.</summary>
        public float MasterVolume => _volume;

        /// <summary>True while a machine engine is audible.</summary>
        public bool EngineAudible => _engine != null && _engine.isPlaying && _engine.volume > 0.01f;

        /// <summary>Number of clips generated at startup; used by the smoke test.</summary>
        public int ClipCount { get; private set; }

        /// <summary>
        /// Level of the last tenth of the engine loop compared with its middle.
        /// A loop that fades out before the seam reports a value near zero; a
        /// healthy seamless loop stays close to one. Used by the smoke test.
        /// </summary>
        public float EngineTailRatio { get; private set; } = 1f;

        /// <summary>
        /// Quietest short window of the engine loop compared with its average.
        /// A loop with a silent gap or a fade-out reports a low value; a
        /// continuous periodic engine stays well above one third.
        /// </summary>
        public float EngineMinRatio { get; private set; } = 1f;

        /// <summary>True when the background music clip was generated.</summary>
        public bool HasMusic => _musicClip != null;

        /// <summary>True while the music source is actually audible.</summary>
        public bool MusicAudible =>
            _music != null && _music.isPlaying && _music.volume > 0.001f;

        /// <summary>Name of the last one-shot played, for the smoke test.</summary>
        public string LastOneShot { get; private set; } = "";

        /// <summary>Total number of one-shots played since startup.</summary>
        public int OneShotCount { get; private set; }

        public static AudioSystem Create(Transform parent)
        {
            var go = new GameObject("Audio");
            go.transform.SetParent(parent, false);

            var system = go.AddComponent<AudioSystem>();
            system.Initialize();
            return system;
        }

        private void Initialize()
        {
            _muted = PlayerPrefs.GetInt(MuteKey, 0) == 1;
            _volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 0.8f));

            BuildClip(AudioLibrary.Sound.EngineLight, out _engineLight);
            BuildClip(AudioLibrary.Sound.EngineHeavy, out _engineHeavy);
            _v12 = Resources.Load<AudioClip>("LambaV12");
            if (_v12 != null) ClipCount++;
            BuildClip(AudioLibrary.Sound.Harvest, out _harvest);
            BuildClip(AudioLibrary.Sound.FieldWork, out _fieldWorkClip);
            BuildClip(AudioLibrary.Sound.Pour, out _pourClip);
            BuildClip(AudioLibrary.Sound.Service, out _serviceClip);
            BuildClip(AudioLibrary.Sound.Impact, out _impact);
            BuildClip(AudioLibrary.Sound.Click, out _click);
            BuildClip(AudioLibrary.Sound.Confirm, out _confirm);
            BuildClip(AudioLibrary.Sound.TankWarning, out _tankWarning);
            BuildClip(AudioLibrary.Sound.Error, out _error);
            BuildClip(AudioLibrary.Sound.Sale, out _sale);
            BuildClip(AudioLibrary.Sound.Rain, out _rain);
            BuildClip(AudioLibrary.Sound.Wind, out _wind);
            BuildClip(AudioLibrary.Sound.Music, out _musicClip);

            _engine = CreateSource("Engine", true);
            _work = CreateSource("Work", true);
            _fieldWork = CreateSource("Field Work", true);
            _pour = CreateSource("Pour", true);
            _weather = CreateSource("Weather", true);
            _music = CreateSource("Music", true);
            _effects = CreateSource("Effects", false);

            EngineTailRatio = LoopTailRatio(_engineLight);
            EngineMinRatio = LoopMinRatio(_engineLight);
            ApplyVolume();
        }

        private void BuildClip(AudioLibrary.Sound sound, out AudioClip clip)
        {
            clip = null;

            if (!Application.isPlaying && !Application.isBatchMode)
            {
                return;
            }

            try
            {
                clip = AudioLibrary.Create(sound);
                if (clip != null)
                {
                    ClipCount++;
                }
            }
            catch (System.Exception exception)
            {
                // A missing sound must never break the session.
                Debug.LogWarning("Farm3D: sound " + sound + " failed: " + exception.Message);
            }
        }

        /// <summary>
        /// Compares the loudness of the loop tail with its middle. This is a
        /// cheap guard against a crossfade that accidentally fades the clip to
        /// silence before the seam, which is audible as a periodic dropout.
        /// </summary>
        private static float LoopTailRatio(AudioClip clip)
        {
            if (clip == null || clip.samples < 1024)
            {
                return 0f;
            }

            var data = new float[clip.samples];
            if (!clip.GetData(data, 0))
            {
                return 0f;
            }

            int window = Mathf.Clamp(clip.samples / 10, 256, clip.samples / 2);
            float tail = Rms(data, clip.samples - window, window);
            float middle = Rms(data, clip.samples / 2 - window / 2, window);
            return middle > 0.0001f ? tail / middle : 0f;
        }

        /// <summary>
        /// Scans the whole engine loop for its quietest short window. The old
        /// fading loop dipped to almost zero once per cycle; the periodic loop
        /// only follows the intended slow wobble.
        /// </summary>
        private static float LoopMinRatio(AudioClip clip)
        {
            if (clip == null || clip.samples < 4096)
            {
                return 0f;
            }

            var data = new float[clip.samples];
            if (!clip.GetData(data, 0))
            {
                return 0f;
            }

            float average = Rms(data, 0, clip.samples);
            if (average < 0.0001f)
            {
                return 0f;
            }

            int window = Mathf.Clamp(clip.samples / 20, 1024, clip.samples / 4);
            int hop = Mathf.Max(1, window / 2);
            float quietest = float.MaxValue;
            for (int start = 0; start + window <= clip.samples; start += hop)
            {
                quietest = Mathf.Min(quietest, Rms(data, start, window));
            }

            return quietest < float.MaxValue ? quietest / average : 0f;
        }

        private static float Rms(float[] data, int start, int count)
        {
            start = Mathf.Clamp(start, 0, data.Length);
            count = Mathf.Clamp(count, 0, data.Length - start);
            if (count <= 0)
            {
                return 0f;
            }

            double sum = 0.0;
            for (int i = 0; i < count; i++)
            {
                float sample = data[start + i];
                sum += sample * sample;
            }

            return Mathf.Sqrt((float)(sum / count));
        }

        private AudioSource CreateSource(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);

            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.volume = 0f;
            source.spatialBlend = 0f;
            source.bypassEffects = false;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            return source;
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>
        /// Advances the mix. Split out of Update so the batchmode smoke test can
        /// step it without frames.
        /// </summary>
        public void Tick(float deltaTime)
        {
            float step = Mathf.Clamp(deltaTime, 0f, 0.25f);
            GameContext context = Game.Context;

            UpdateEngine(context, step);
            UpdateWork(context, step);
            UpdateWeather(context, step);
            UpdateMusic(step);
        }

        private void UpdateEngine(GameContext context, float step)
        {
            VehicleController active = context != null && context.Vehicles != null
                ? context.Vehicles.ActiveVehicle
                : null;

            float targetVolume;
            float targetPitch;
            bool heavy = false;

            if (active == null)
            {
                // Walking: a faint idle keeps the farm from feeling silent.
                targetVolume = 0f;
                targetPitch = 1f;
            }
            else
            {
                heavy = active.GetComponent<CombineHarvester>() != null;
                float speedRatio = Mathf.Clamp01(
                    Mathf.Abs(active.SpeedMps) / Mathf.Max(0.5f, active.MaxSpeedMps));

                targetVolume = Mathf.Lerp(EngineIdleVolume, EngineMaxVolume, speedRatio);
                targetPitch = Mathf.Lerp(EngineIdlePitch, EngineMaxPitch, speedRatio);
            }

            bool supercar = active != null && active.MachineId == MachineCatalog.Lamba && _v12 != null;
            if (supercar)
            {
                float speed = Mathf.Abs(active.SpeedMps);
                // Hysteresis prevents repeated shifts when cruising at a threshold.
                while (_gear < ShiftSpeeds.Length - 2 && speed >= ShiftSpeeds[_gear + 1]) _gear++;
                while (_gear > 0 && speed < ShiftSpeeds[_gear] - 1.4f) _gear--;
                float rpm = Mathf.InverseLerp(ShiftSpeeds[_gear], ShiftSpeeds[_gear + 1], speed);
                float pitch = Mathf.Lerp(_gear == 0 ? .54f : 1.24f, 1.93f + .08f * _gear, rpm);
                targetPitch = Mathf.MoveTowards(_enginePitch, pitch, step * 4.5f);
                targetVolume = .15f + .16f * Mathf.InverseLerp(.54f, 2.25f, targetPitch);
            }
            else _gear = 0;

            AudioClip wanted = supercar ? _v12 : heavy ? _engineHeavy : _engineLight;
            if (active == null && _engineClip != null) wanted = _engineClip;
            if (wanted == null)
            {
                wanted = _engineLight;
            }

            _engineTarget = targetVolume;
            _enginePitch = targetPitch;

            if (_engine != null && wanted != null && _engineClip != wanted)
            {
                _engine.clip = wanted;
                _engineClip = wanted;

                // Assigning a clip can stop an already playing source, so the
                // new engine sound is always started explicitly.
                if (!_muted && targetVolume > 0.001f)
                {
                    _engine.Play();
                }
            }

            EaseLoop(_engine, _engineTarget, step, targetPitch);
        }

        private void UpdateWork(GameContext context, float step)
        {
            bool harvesting = false;
            bool fieldWork = false;
            bool pouring = false;

            VehicleController active = context != null && context.Vehicles != null
                ? context.Vehicles.ActiveVehicle
                : null;

            if (active != null)
            {
                CombineHarvester harvester = active.GetComponent<CombineHarvester>();
                if (harvester == null)
                {
                    harvester = active.Worker as CombineHarvester;
                }

                if (harvester != null)
                {
                    harvesting = harvester.IsWorking;
                    GrainAuger auger = harvester.Auger;
                    pouring = auger != null && auger.Streaming;
                }
                else if (active.Worker != null)
                {
                    // Plough, seeder and spreader share one soil-work loop.
                    fieldWork = active.Worker.IsWorking;
                }
            }

            _workTarget = harvesting ? WorkVolume : 0f;
            _fieldWorkTarget = fieldWork ? FieldWorkVolume : 0f;
            _pourTarget = pouring ? PourVolume : 0f;

            if (_work != null && _harvest != null && _work.clip != _harvest)
            {
                _work.clip = _harvest;
            }

            if (_fieldWork != null && _fieldWorkClip != null
                && _fieldWork.clip != _fieldWorkClip)
            {
                _fieldWork.clip = _fieldWorkClip;
            }

            if (_pour != null && _pourClip != null && _pour.clip != _pourClip)
            {
                _pour.clip = _pourClip;
            }

            EaseLoop(_work, _workTarget, step, 1f);
            EaseLoop(_fieldWork, _fieldWorkTarget, step, 1f);
            EaseLoop(_pour, _pourTarget, step, 1f);
        }

        private void UpdateWeather(GameContext context, float step)
        {
            FarmWeather weather = context != null && context.Environment != null
                ? context.Environment.CurrentWeather
                : FarmWeather.Clear;

            AudioClip clip = weather == FarmWeather.Rain || weather == FarmWeather.Snow
                ? _rain
                : _wind;
            float volume = clip == _rain
                ? (weather == FarmWeather.Snow ? RainMaxVolume * 0.45f : RainMaxVolume)
                : WindMaxVolume;

            _weatherTarget = volume;
            _weatherClip = clip;

            if (_weather != null && clip != null && _weather.clip != clip)
            {
                _weather.clip = clip;
                if (!_muted && volume > 0.001f && !_weather.isPlaying)
                {
                    _weather.Play();
                }
            }

            EaseLoop(_weather, _weatherTarget, step, 1f);
        }

        private void UpdateMusic(float step)
        {
            if (_music == null)
            {
                return;
            }

            if (_musicClip != null && _music.clip != _musicClip)
            {
                _music.clip = _musicClip;
                if (!_muted)
                {
                    _music.Play();
                }
            }

            EaseLoop(_music, _musicClip != null ? MusicVolume : 0f, step, 1f);
        }

        /// <summary>
        /// Moves a looping source towards its target volume and starts or stops
        /// it once the target has fully faded out.
        /// </summary>
        private void EaseLoop(AudioSource source, float target, float step, float pitch)
        {
            if (source == null)
            {
                return;
            }

            float current = source.volume;
            // Master volume applies to every channel, not just one-shots.
            // Ease the effective volume directly so repeated frames do not
            // multiply the master scale a second time.
            float effective = _muted ? 0f : target * _volume;
            float next = Mathf.MoveTowards(current, effective, step * 2.2f);
            source.volume = next;

            if (!Mathf.Approximately(source.pitch, pitch))
            {
                source.pitch = pitch;
            }

            if (next > 0.002f)
            {
                if (!source.isPlaying)
                {
                    source.Play();
                }
            }
            else if (source.isPlaying)
            {
                source.Stop();
            }
        }

        public void PlayClick()
        {
            // A tab button opens a panel through both its own click sound and
            // Panel.Show, so identical taps in one instant collapse to one.
            float now = Time.unscaledTime;
            if (now - _lastClickTime < 0.05f)
            {
                return;
            }

            _lastClickTime = now;
            PlayOneShot(_click, "Click", 0.35f);
        }

        public void PlayConfirm()
        {
            PlayOneShot(_confirm, "Confirm", 0.5f);
        }

        public void PlayTankWarning() => PlayOneShot(_tankWarning, "TankWarning", .75f);

        public void PlayError()
        {
            PlayOneShot(_error, "Error", 0.5f);
        }

        public void PlaySale()
        {
            PlayOneShot(_sale, "Sale", 0.55f);
        }

        /// <summary>Wrench clicks and an air release after a successful service.</summary>
        public void PlayService()
        {
            PlayOneShot(_serviceClip, "Service", 0.55f);
        }

        /// <summary>
        /// Machine bump. The strength in percent of hull damage maps to both
        /// volume and pitch, so a light scrape stays soft.
        /// </summary>
        public void PlayImpact(float wearPercent)
        {
            float strength = Mathf.Clamp01(wearPercent / 15f);
            if (strength < 0.05f)
            {
                return;
            }

            PlayOneShot(_impact, "Impact", Mathf.Lerp(0.18f, ImpactVolume, strength));

            if (_effects != null)
            {
                _effects.pitch = Mathf.Lerp(1.15f, 0.8f, strength);
            }
        }

        private void PlayOneShot(AudioClip clip, string name, float volume)
        {
            LastOneShot = name;
            OneShotCount++;

            if (clip == null || _muted)
            {
                return;
            }

            _effects.PlayOneShot(clip, volume * Mathf.Clamp01(_volume));
        }

        public void SetMuted(bool muted)
        {
            _muted = muted;
            PlayerPrefs.SetInt(MuteKey, muted ? 1 : 0);
            PlayerPrefs.Save();

            if (muted)
            {
                SilenceAll();
            }
            else
            {
                ResumeAll();
            }
        }

        public void ToggleMuted()
        {
            SetMuted(!_muted);
        }

        public void SetMasterVolume(float volume)
        {
            _volume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(VolumeKey, _volume);
            PlayerPrefs.Save();
            ApplyVolume();
        }

        private void ApplyVolume()
        {
            if (_effects != null)
            {
                _effects.volume = _muted ? 0f : _volume;
            }
        }

        private void SilenceAll()
        {
            if (_engine != null)
            {
                _engine.Stop();
            }

            if (_work != null)
            {
                _work.Stop();
            }

            if (_fieldWork != null)
            {
                _fieldWork.Stop();
            }

            if (_pour != null)
            {
                _pour.Stop();
            }

            if (_weather != null)
            {
                _weather.Stop();
            }

            if (_music != null)
            {
                _music.Stop();
            }

            ApplyVolume();
        }

        private void ResumeAll()
        {
            ApplyVolume();

            if (_engine != null && _engineClip != null && !_engine.isPlaying
                && _engineTarget > 0.002f)
            {
                _engine.Play();
            }

            if (_fieldWork != null && _fieldWorkClip != null && !_fieldWork.isPlaying
                && _fieldWorkTarget > 0.002f)
            {
                _fieldWork.Play();
            }

            if (_weather != null && _weatherClip != null && !_weather.isPlaying
                && _weatherTarget > 0.002f)
            {
                _weather.Play();
            }

            if (_music != null && _musicClip != null && !_music.isPlaying
                && MusicVolume > 0.002f)
            {
                _music.Play();
            }
        }

        private void OnDestroy()
        {
            RuntimeUtility.Destroy(_engineLight);
            RuntimeUtility.Destroy(_engineHeavy);
            RuntimeUtility.Destroy(_harvest);
            RuntimeUtility.Destroy(_fieldWorkClip);
            RuntimeUtility.Destroy(_pourClip);
            RuntimeUtility.Destroy(_serviceClip);
            RuntimeUtility.Destroy(_impact);
            RuntimeUtility.Destroy(_click);
            RuntimeUtility.Destroy(_confirm);
            RuntimeUtility.Destroy(_tankWarning);
            RuntimeUtility.Destroy(_error);
            RuntimeUtility.Destroy(_sale);
            RuntimeUtility.Destroy(_rain);
            RuntimeUtility.Destroy(_wind);
            RuntimeUtility.Destroy(_musicClip);
        }
    }
}
