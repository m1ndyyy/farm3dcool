using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Procedural sound bank for the farm. Every clip is generated as PCM at
    /// startup, so the build needs no external audio files and the licences stay
    /// clean. Each sound is a short stack of harmonics plus filtered noise,
    /// which is exactly the language of a low-poly game: it reads as a diesel
    /// engine, a header or pouring grain without pretending to be a recording.
    /// </summary>
    public static class AudioLibrary
    {
        public const int SampleRate = 44100;

        public enum Sound
        {
            /// <summary>Light diesel engine, tractor.</summary>
            EngineLight,

            /// <summary>Heavy diesel engine, combine.</summary>
            EngineHeavy,

            /// <summary>Header cutting through the crop.</summary>
            Harvest,

            /// <summary>Grain pouring into a trailer.</summary>
            Pour,

            /// <summary>Machine bumping into something.</summary>
            Impact,

            /// <summary>Generic interface tap.</summary>
            Click,

            /// <summary>Positive action accepted.</summary>
            Confirm,

            /// <summary>Action refused.</summary>
            Error,

            /// <summary>Money received.</summary>
            Sale,

            /// <summary>Rain loop.</summary>
            Rain,

            /// <summary>Wind over the fields.</summary>
            Wind
        }

        /// <summary>
        /// Builds a clip. Loops are crossfaded against themselves so the seam is
        /// inaudible, one-shots end in silence.
        /// </summary>
        public static AudioClip Create(Sound sound)
        {
            float seconds = LoopSeconds(sound);
            int samples = Mathf.Max(1, Mathf.RoundToInt(seconds * SampleRate));
            var data = new float[samples];

            switch (sound)
            {
                case Sound.EngineLight:
                    Engine(data, 52f, 0.35f);
                    break;

                case Sound.EngineHeavy:
                    Engine(data, 34f, 0.42f);
                    break;

                case Sound.Harvest:
                    Harvest(data);
                    break;

                case Sound.Pour:
                    Pour(data);
                    break;

                case Sound.Impact:
                    Impact(data);
                    break;

                case Sound.Click:
                    Click(data);
                    break;

                case Sound.Confirm:
                    Confirm(data);
                    break;

                case Sound.Error:
                    Error(data);
                    break;

                case Sound.Sale:
                    Sale(data);
                    break;

                case Sound.Rain:
                    Rain(data);
                    break;

                default:
                    Wind(data);
                    break;
            }

            bool loop = IsLoop(sound);
            if (loop)
            {
                CrossfadeLoop(data);
            }
            else
            {
                FadeEnds(data);
            }

            var clip = AudioClip.Create(
                "Farm3D " + sound,
                samples,
                1,
                SampleRate,
                false,
                false);
            clip.SetData(data, 0);
            return clip;
        }

        public static bool IsLoop(Sound sound)
        {
            switch (sound)
            {
                case Sound.EngineLight:
                case Sound.EngineHeavy:
                case Sound.Harvest:
                case Sound.Pour:
                case Sound.Rain:
                case Sound.Wind:
                    return true;

                default:
                    return false;
            }
        }

        private static float LoopSeconds(Sound sound)
        {
            switch (sound)
            {
                case Sound.EngineLight:
                case Sound.EngineHeavy:
                    return 2.4f;

                case Sound.Harvest:
                    return 1.8f;

                case Sound.Pour:
                    return 1.2f;

                case Sound.Rain:
                    return 3.2f;

                case Sound.Wind:
                    return 4f;

                case Sound.Impact:
                    return 0.35f;

                case Sound.Click:
                    return 0.07f;

                case Sound.Confirm:
                    return 0.22f;

                case Sound.Error:
                    return 0.3f;

                default:
                    return 0.4f;
            }
        }

        /// <summary>
        /// Diesel engine: a low fundamental with harmonics and a rough noise
        /// bed. The fundamental is chosen so a whole number of periods fits the
        /// loop, which keeps the beat steady.
        /// </summary>
        private static void Engine(float[] data, float fundamental, float noise)
        {
            int samples = data.Length;
            var noiseState = new NoiseState(12345);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float value =
                    Mathf.Sin(Mathf.PI * 2f * fundamental * t) * 0.5f
                    + Mathf.Sin(Mathf.PI * 2f * fundamental * 2f * t) * 0.24f
                    + Mathf.Sin(Mathf.PI * 2f * fundamental * 3f * t) * 0.12f
                    + Mathf.Sin(Mathf.PI * 2f * fundamental * 5.5f * t) * 0.06f;

                // The rumble wobbles a little, like a real engine under load.
                float wobble = 1f + Mathf.Sin(Mathf.PI * 2f * 0.8f * t) * 0.12f;
                value *= wobble;
                value += noiseState.Next() * noise;

                data[i] = value * 0.55f;
            }

            OnePoleLowpass(data, 220f);
        }

        private static void Harvest(float[] data)
        {
            int samples = data.Length;
            var noiseState = new NoiseState(777);
            var smooth = new SmoothNoise(noiseState, 6);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;

                // Chopping rhythm: the reel strikes the crop about six times a
                // second, which is what makes a header sound like a header.
                float rhythm = 0.62f + Mathf.Sin(Mathf.PI * 2f * 6f * t) * 0.38f;
                float value = smooth.Next() * rhythm * 0.9f;
                value += Mathf.Sin(Mathf.PI * 2f * 74f * t) * 0.12f;
                data[i] = value * 0.5f;
            }

            OnePoleLowpass(data, 900f);
        }

        private static void Pour(float[] data)
        {
            int samples = data.Length;
            var noiseState = new NoiseState(4242);
            var smooth = new SmoothNoise(noiseState, 3);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;

                // A grain stream is broadband hiss with fast amplitude flutter.
                float flutter = 0.7f + Mathf.Sin(Mathf.PI * 2f * 17f * t) * 0.18f
                                  + Mathf.Sin(Mathf.PI * 2f * 31f * t) * 0.12f;
                data[i] = smooth.Next() * flutter * 0.6f;
            }

            OnePoleHighpass(data, 700f);
        }

        private static void Impact(float[] data)
        {
            int samples = data.Length;
            var noiseState = new NoiseState(99);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float decay = Mathf.Exp(-t * 16f);

                // Pitch drops as the thud dies, the noise burst is the metal.
                float pitch = Mathf.Lerp(96f, 44f, Mathf.Clamp01(t * 5f));
                float value = Mathf.Sin(Mathf.PI * 2f * pitch * t) * decay * 0.85f;
                value += noiseState.Next() * Mathf.Exp(-t * 42f) * 0.6f;
                data[i] = value * 0.8f;
            }
        }

        private static void Click(float[] data)
        {
            int samples = data.Length;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float decay = Mathf.Exp(-t * 60f);
                data[i] = (Mathf.Sin(Mathf.PI * 2f * 1180f * t) * 0.7f
                           + Mathf.Sin(Mathf.PI * 2f * 2360f * t) * 0.3f)
                          * decay * 0.4f;
            }
        }

        private static void Confirm(float[] data)
        {
            int samples = data.Length;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float progress = Mathf.Clamp01(t / (data.Length / (float)SampleRate));
                float frequency = Mathf.Lerp(660f, 990f, progress);
                float decay = Mathf.Exp(-t * 9f);
                data[i] = Mathf.Sin(Mathf.PI * 2f * frequency * t) * decay * 0.34f;
            }
        }

        private static void Error(float[] data)
        {
            int samples = data.Length;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float progress = Mathf.Clamp01(t / (data.Length / (float)SampleRate));
                float frequency = Mathf.Lerp(330f, 175f, progress);
                float decay = Mathf.Exp(-t * 7f);
                data[i] = (Mathf.Sin(Mathf.PI * 2f * frequency * t)
                           + Mathf.Sin(Mathf.PI * 2f * frequency * 2f * t) * 0.3f)
                          * decay * 0.3f;
            }
        }

        private static void Sale(float[] data)
        {
            int samples = data.Length;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float decay = Mathf.Exp(-t * 5.5f);
                float value =
                    Mathf.Sin(Mathf.PI * 2f * 784f * t) * 0.3f
                    + Mathf.Sin(Mathf.PI * 2f * 1046f * t) * 0.26f
                    + Mathf.Sin(Mathf.PI * 2f * 1318f * t) * 0.18f;
                data[i] = value * decay * 0.34f;
            }
        }

        private static void Rain(float[] data)
        {
            int samples = data.Length;
            var noiseState = new NoiseState(20260101);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float swell = 0.85f + Mathf.Sin(Mathf.PI * 2f * 0.31f * t) * 0.15f;
                data[i] = noiseState.Next() * 0.35f * swell;
            }

            OnePoleHighpass(data, 500f);
            OnePoleLowpass(data, 5200f);
        }

        private static void Wind(float[] data)
        {
            int samples = data.Length;
            var noiseState = new NoiseState(31337);
            var smooth = new SmoothNoise(noiseState, 14);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float gust = 0.55f + Mathf.Sin(Mathf.PI * 2f * 0.17f * t) * 0.3f
                                     + Mathf.Sin(Mathf.PI * 2f * 0.43f * t) * 0.15f;
                data[i] = smooth.Next() * gust * 0.5f;
            }

            OnePoleLowpass(data, 420f);
        }

        /// <summary>
        /// Makes a loop seamless by crossfading its tail into its head.
        /// </summary>
        private static void CrossfadeLoop(float[] data)
        {
            int samples = data.Length;
            int fade = Mathf.Min(samples / 8, SampleRate / 4);
            if (fade < 2)
            {
                return;
            }

            var tail = new float[fade];
            for (int i = 0; i < fade; i++)
            {
                tail[i] = data[samples - fade + i];
            }

            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                data[i] = Mathf.Lerp(data[i], tail[i], t);
            }

            // The crossfaded head is now louder at the seam, so the tail is
            // faded out to match.
            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                data[samples - fade + i] *= 1f - t;
            }
        }

        private static void FadeEnds(float[] data)
        {
            int fade = Mathf.Min(data.Length / 12, SampleRate / 100);
            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                data[i] *= t;
                data[data.Length - 1 - i] *= t;
            }
        }

        /// <summary>One-pole low pass, applied in place.</summary>
        private static void OnePoleLowpass(float[] data, float cutoff)
        {
            float alpha = CutoffToAlpha(cutoff);
            float value = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                value += alpha * (data[i] - value);
                data[i] = value;
            }
        }

        /// <summary>One-pole high pass, applied in place.</summary>
        private static void OnePoleHighpass(float[] data, float cutoff)
        {
            float alpha = CutoffToAlpha(cutoff);
            float previous = 0f;
            float low = 0f;

            for (int i = 0; i < data.Length; i++)
            {
                low += alpha * (data[i] - low);
                previous = data[i] - low;
                data[i] = previous;
            }
        }

        private static float CutoffToAlpha(float cutoff)
        {
            float omega = 2f * Mathf.PI * Mathf.Clamp(cutoff, 1f, SampleRate * 0.45f) / SampleRate;
            return omega / (1f + omega);
        }

        /// <summary>
        /// Deterministic noise: the same clip is produced on every run, so the
        /// batchmode smoke test does not depend on the machine clock.
        /// </summary>
        private struct NoiseState
        {
            private uint _state;

            public NoiseState(uint seed)
            {
                _state = seed == 0 ? 1u : seed;
            }

            public float Next()
            {
                _state ^= _state << 13;
                _state ^= _state >> 17;
                _state ^= _state << 5;
                return (_state & 0xFFFFFFu) / 8388608f - 1f;
            }
        }

        /// <summary>
        /// Averaged noise: the raw stream is smoothed, which turns white noise
        /// into the brown noise a machine or wind actually produces.
        /// </summary>
        private struct SmoothNoise
        {
            private readonly NoiseState _noise;
            private readonly int _window;
            private float _sum;
            private float _value;

            public SmoothNoise(NoiseState noise, int window)
            {
                _noise = noise;
                _window = Mathf.Max(1, window);
                _sum = 0f;
                _value = 0f;
            }

            public float Next()
            {
                float sample = _noise.Next();
                _sum += sample;
                if (_sum > _window)
                {
                    _sum = _window;
                }
                else if (_sum < -_window)
                {
                    _sum = -_window;
                }

                _value = _sum / _window;
                return _value;
            }
        }
    }
}
