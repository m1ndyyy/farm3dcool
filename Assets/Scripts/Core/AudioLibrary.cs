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
            TankWarning,

            /// <summary>Action refused.</summary>
            Error,

            /// <summary>Money received.</summary>
            Sale,

            /// <summary>Rain loop.</summary>
            Rain,

            /// <summary>Wind over the fields.</summary>
            Wind,

            /// <summary>Soft acoustic loop under the whole session.</summary>
            Music,

            /// <summary>Plough, seeder or spreader working the soil.</summary>
            FieldWork,

            /// <summary>Refuel and repair at the service station.</summary>
            Service
        }

        /// <summary>
        /// Builds a clip. A loop is generated with one extra crossfade tail;
        /// the tail is mixed into the head and then trimmed away, so the last
        /// sample of the clip flows straight into the first one. No fade-out
        /// is left inside the loop. One-shots end in silence.
        /// </summary>
        public static AudioClip Create(Sound sound)
        {
            float seconds = LoopSeconds(sound);
            int samples = Mathf.Max(1, Mathf.RoundToInt(seconds * SampleRate));
            bool loop = IsLoop(sound);
            // The engine and the music are synthesised as exact periodic
            // signals, so they need no crossfade at the seam. Other loops
            // still use a short equal-power crossfade to close the seam.
            int fade = loop && UsesCrossfade(sound)
                ? Mathf.Clamp(samples / 16, 512, SampleRate / 4)
                : 0;
            var data = new float[samples + fade];

            switch (sound)
            {
                case Sound.EngineLight:
                    Engine(data, 52f, 0.35f, samples);
                    break;

                case Sound.EngineHeavy:
                    Engine(data, 34f, 0.42f, samples);
                    break;

                case Sound.Harvest:
                    Harvest(data, samples);
                    break;

                case Sound.Pour:
                    Pour(data, samples);
                    break;

                case Sound.Impact:
                    Impact(data);
                    break;

                case Sound.Click:
                    Click(data);
                    break;

                case Sound.TankWarning:
                    // Two short dashboard pulses with soft edges.
                    for (int i = 0; i < data.Length; i++)
                    {
                        float t = i / (float)SampleRate;
                        float pulse = t < .2f ? t : t - .2f;
                        float envelope = Mathf.Clamp01(Mathf.Min(pulse / .006f, (.14f - pulse) / .025f));
                        float hz = t < .2f ? 880f : 1100f;
                        data[i] = .42f * envelope * Mathf.Sin(2f * Mathf.PI * hz * pulse);
                    }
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
                    Rain(data, samples);
                    break;

                case Sound.Music:
                    Music(data, samples);
                    break;

                case Sound.FieldWork:
                    FieldWork(data, samples);
                    break;

                case Sound.Service:
                    Service(data);
                    break;

                default:
                    Wind(data, samples);
                    break;
            }

            if (loop)
            {
                CrossfadeLoop(data, samples, fade);
                var trimmed = new float[samples];
                System.Array.Copy(data, trimmed, samples);
                data = trimmed;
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
                case Sound.Music:
                case Sound.FieldWork:
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>
        /// Engines and the music are built from whole-cycle tones and wrapped
        /// note tails, so their last sample already continues into the first
        /// one. Crossfading them would smear that seam instead of helping it.
        /// </summary>
        private static bool UsesCrossfade(Sound sound)
        {
            switch (sound)
            {
                case Sound.EngineLight:
                case Sound.EngineHeavy:
                case Sound.Music:
                    return false;

                default:
                    return true;
            }
        }

        private static float LoopSeconds(Sound sound)
        {
            switch (sound)
            {
                case Sound.EngineLight:
                case Sound.EngineHeavy:
                    return 4f;

                case Sound.Harvest:
                    return 1.8f;

                case Sound.Pour:
                    return 1.2f;

                case Sound.Rain:
                    return 3.2f;

                case Sound.Wind:
                    return 4f;

                case Sound.Music:
                    return 24f;

                case Sound.FieldWork:
                    return 1.7f;

                case Sound.Service:
                    return 0.7f;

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
        /// Diesel engine: a low fundamental with harmonics and a rough rumble.
        /// Every component is a whole number of cycles inside the loop, and the
        /// rumble is a sum of low whole-cycle sines instead of white noise, so
        /// the last sample flows into the first one without any fade or gap.
        /// </summary>
        private static void Engine(float[] data, float baseFundamental, float noise, int loopSamples)
        {
            int samples = data.Length;
            float fundamental = FitLoopFrequency(baseFundamental, loopSamples);
            float wobbleFrequency = FitLoopFrequency(0.8f, loopSamples);
            float[] rumble = BuildPeriodicNoise(loopSamples, 12345, 24f, 210f, 20);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float value =
                    Mathf.Sin(Mathf.PI * 2f * fundamental * t) * 0.5f
                    + Mathf.Sin(Mathf.PI * 2f * fundamental * 2f * t) * 0.24f
                    + Mathf.Sin(Mathf.PI * 2f * fundamental * 3f * t) * 0.12f
                    + Mathf.Sin(Mathf.PI * 2f * fundamental * 5f * t) * 0.06f;

                // The rumble wobbles a little, like a real engine under load.
                float wobble = 1f + Mathf.Sin(Mathf.PI * 2f * wobbleFrequency * t) * 0.12f;
                value *= wobble;
                value += rumble[i] * noise;

                data[i] = value * 0.55f;
            }
        }

        /// <summary>
        /// Builds a deterministic loop-safe noise bed from low whole-cycle
        /// sines. The result has no seam and no filter startup transient, which
        /// is what caused the old engine to drop out once per loop.
        /// </summary>
        private static float[] BuildPeriodicNoise(
            int loopSamples,
            int seed,
            float minHz,
            float maxHz,
            int components)
        {
            int samples = Mathf.Max(1, loopSamples);
            var noise = new float[samples];
            var random = new NoiseState((uint)seed);
            float seconds = samples / (float)SampleRate;

            for (int component = 0; component < components; component++)
            {
                float hz = Mathf.Lerp(minHz, maxHz, random.Next01());
                int harmonic = Mathf.Max(1, Mathf.RoundToInt(hz * seconds));
                float phase = random.Next01() * Mathf.PI * 2f;
                float weight = 1f / Mathf.Sqrt(1f + harmonic * 0.02f);

                for (int i = 0; i < samples; i++)
                {
                    noise[i] += Mathf.Sin(
                        Mathf.PI * 2f * harmonic * i / samples + phase) * weight;
                }
            }

            float peak = 0f;
            for (int i = 0; i < samples; i++)
            {
                peak = Mathf.Max(peak, Mathf.Abs(noise[i]));
            }

            if (peak > 0.0001f)
            {
                float scale = 1f / peak;
                for (int i = 0; i < samples; i++)
                {
                    noise[i] *= scale;
                }
            }

            return noise;
        }

        private static void Harvest(float[] data, int loopSamples)
        {
            int samples = data.Length;
            var noiseState = new NoiseState(777);
            var smooth = new SmoothNoise(noiseState, 6);
            float rhythmFrequency = FitLoopFrequency(6f, loopSamples);
            float toneFrequency = FitLoopFrequency(74f, loopSamples);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;

                // Chopping rhythm: the reel strikes the crop about six times a
                // second, which is what makes a header sound like a header.
                float rhythm = 0.62f + Mathf.Sin(Mathf.PI * 2f * rhythmFrequency * t) * 0.38f;
                float value = smooth.Next() * rhythm * 0.9f;
                value += Mathf.Sin(Mathf.PI * 2f * toneFrequency * t) * 0.12f;
                data[i] = value * 0.5f;
            }

            OnePoleLowpass(data, 900f);
        }

        private static void Pour(float[] data, int loopSamples)
        {
            int samples = data.Length;
            var noiseState = new NoiseState(4242);
            var smooth = new SmoothNoise(noiseState, 3);
            float flutterA = FitLoopFrequency(17f, loopSamples);
            float flutterB = FitLoopFrequency(31f, loopSamples);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;

                // A grain stream is broadband hiss with fast amplitude flutter.
                float flutter = 0.7f + Mathf.Sin(Mathf.PI * 2f * flutterA * t) * 0.18f
                                  + Mathf.Sin(Mathf.PI * 2f * flutterB * t) * 0.12f;
                data[i] = smooth.Next() * flutter * 0.6f;
            }

            OnePoleHighpass(data, 700f);
        }

        /// <summary>
        /// Soil work: a low diesel load, a gritty scrape and a slow surge as
        /// the implement bites into the ground.
        /// </summary>
        private static void FieldWork(float[] data, int loopSamples)
        {
            int samples = data.Length;
            var noiseState = new NoiseState(5150);
            var smooth = new SmoothNoise(noiseState, 9);
            float scrapeFrequency = FitLoopFrequency(9.5f, loopSamples);
            float rumbleFrequency = FitLoopFrequency(58f, loopSamples);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float scrape = 0.55f
                               + Mathf.Sin(Mathf.PI * 2f * scrapeFrequency * t) * 0.25f
                               + Mathf.Sin(Mathf.PI * 2f * scrapeFrequency * 2f * t) * 0.2f;
                float value = smooth.Next() * scrape * 0.55f
                              + Mathf.Sin(Mathf.PI * 2f * rumbleFrequency * t) * 0.08f;
                data[i] = value * 0.55f;
            }

            OnePoleLowpass(data, 1200f);
            OnePoleHighpass(data, 55f);
        }

        /// <summary>
        /// Service station: a short ratchet burst, a metallic settle and an
        /// air release. One-shot, so it is allowed to end in silence.
        /// </summary>
        private static void Service(float[] data)
        {
            int samples = data.Length;
            var noiseState = new NoiseState(6060);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float value = 0f;

                // Four quick wrench clicks spaced like a mechanic's ratchet.
                for (int click = 0; click < 4; click++)
                {
                    float dt = t - click * 0.13f;
                    if (dt < 0f || dt > 0.08f)
                    {
                        continue;
                    }

                    float decay = Mathf.Exp(-dt * 55f);
                    value += Mathf.Sin(Mathf.PI * 2f * (520f + click * 45f) * dt) * decay * 0.34f;
                    value += noiseState.Next() * decay * 0.12f;
                }

                // Air leaving the line after the last click.
                float air = t - 0.52f;
                if (air > 0f)
                {
                    value += noiseState.Next() * Mathf.Exp(-air * 9f) * 0.22f;
                }

                data[i] = value;
            }

            OnePoleLowpass(data, 4200f);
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

        private static void Rain(float[] data, int loopSamples)
        {
            int samples = data.Length;
            var noiseState = new NoiseState(20260101);
            float swellFrequency = FitLoopFrequency(0.31f, loopSamples);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float swell = 0.85f + Mathf.Sin(Mathf.PI * 2f * swellFrequency * t) * 0.15f;
                data[i] = noiseState.Next() * 0.35f * swell;
            }

            OnePoleHighpass(data, 500f);
            OnePoleLowpass(data, 5200f);
        }

        private static void Wind(float[] data, int loopSamples)
        {
            int samples = data.Length;
            var noiseState = new NoiseState(31337);
            var smooth = new SmoothNoise(noiseState, 14);
            float gustA = FitLoopFrequency(0.17f, loopSamples);
            float gustB = FitLoopFrequency(0.43f, loopSamples);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float gust = 0.55f + Mathf.Sin(Mathf.PI * 2f * gustA * t) * 0.3f
                                     + Mathf.Sin(Mathf.PI * 2f * gustB * t) * 0.15f;
                data[i] = smooth.Next() * gust * 0.5f;
            }

            OnePoleLowpass(data, 420f);
        }

        /// <summary>
        /// Gentle farm music: an acoustic-style arpeggio over four chords,
        /// a soft pad and a low bass. Notes are wrapped around the loop, so
        /// the 24-second piece repeats without a click. The mood is deliberately
        /// quiet and slow so it sits under the engine and the weather.
        /// </summary>
        private static void Music(float[] data, int loopSamples)
        {
            int[][] chords =
            {
                new[] { 48, 60, 64, 67, 72 }, // C
                new[] { 45, 57, 60, 64, 69 }, // Am
                new[] { 41, 53, 57, 60, 65 }, // F
                new[] { 43, 55, 59, 62, 67 }  // G
            };
            int[] pattern = { 0, 1, 2, 3, 2, 1, 0, 1, 2, 3, 2, 1, 0, 1, 2, 3 };
            float loopSeconds = loopSamples / (float)SampleRate;
            float chordSeconds = loopSeconds / chords.Length;
            float stepSeconds = chordSeconds / pattern.Length;

            for (int chordIndex = 0; chordIndex < chords.Length; chordIndex++)
            {
                int[] chord = chords[chordIndex];
                float start = chordIndex * chordSeconds;

                // Bass on the root, plus a fifth halfway through the chord.
                AddPluck(data, loopSamples, chord[0] - 12, start, 3.1f, 0.13f);
                AddPluck(data, loopSamples, chord[0] - 5, start + chordSeconds * 0.5f, 2.6f, 0.07f);

                // Soft sustained pad: root, third, fifth and octave.
                for (int note = 1; note < chord.Length; note++)
                {
                    AddPad(data, loopSamples, chord[note], start, chordSeconds, 0.016f);
                }

                // Finger-picked arpeggio with a gentle rise and fall.
                for (int step = 0; step < pattern.Length; step++)
                {
                    int note = chord[1 + pattern[step]];
                    float time = start + step * stepSeconds;
                    float accent = step % 4 == 0 ? 1f : 0.78f;
                    AddPluck(data, loopSamples, note, time, 2.1f, 0.085f * accent);
                }
            }

            Normalize(data, loopSamples, 0.7f);
        }

        private static void AddPluck(
            float[] data,
            int loopSamples,
            int midi,
            float startSeconds,
            float duration,
            float amplitude)
        {
            int start = Mathf.RoundToInt(startSeconds * SampleRate);
            int count = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float frequency = MidiToFrequency(midi);

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float envelope = Mathf.Clamp01(t * 90f) * Mathf.Exp(-t * 3.1f);
                if (envelope < 0.0002f && i > 32)
                {
                    continue;
                }

                float value =
                    Mathf.Sin(Mathf.PI * 2f * frequency * t) * 0.72f
                    + Mathf.Sin(Mathf.PI * 2f * frequency * 2f * t) * 0.2f
                    + Mathf.Sin(Mathf.PI * 2f * frequency * 3f * t) * 0.08f;
                int index = (start + i) % loopSamples;
                data[index] += value * envelope * amplitude;
            }
        }

        private static void AddPad(
            float[] data,
            int loopSamples,
            int midi,
            float startSeconds,
            float duration,
            float amplitude)
        {
            int start = Mathf.RoundToInt(startSeconds * SampleRate);
            int count = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float frequency = MidiToFrequency(midi);

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float progress = i / (float)(count - 1);
                float envelope = Mathf.Sin(progress * Mathf.PI);
                envelope *= envelope;
                float value =
                    Mathf.Sin(Mathf.PI * 2f * frequency * t) * 0.75f
                    + Mathf.Sin(Mathf.PI * 2f * frequency * 2f * t) * 0.15f;
                int index = (start + i) % loopSamples;
                data[index] += value * envelope * amplitude;
            }
        }

        private static float MidiToFrequency(int midi)
        {
            return 440f * Mathf.Pow(2f, (midi - 69) / 12f);
        }

        private static void Normalize(float[] data, int samples, float peak)
        {
            float max = 0f;
            int count = Mathf.Clamp(samples, 0, data.Length);
            for (int i = 0; i < count; i++)
            {
                max = Mathf.Max(max, Mathf.Abs(data[i]));
            }

            if (max < 0.0001f)
            {
                return;
            }

            float scale = peak / max;
            for (int i = 0; i < count; i++)
            {
                data[i] *= scale;
            }
        }

        /// <summary>
        /// Snaps a tone to a whole number of cycles inside the loop. A steady
        /// phase at the seam keeps the crossfade from cancelling the tone.
        /// </summary>
        private static float FitLoopFrequency(float frequency, int loopSamples)
        {
            float safeSamples = Mathf.Max(1, loopSamples);
            float cycles = Mathf.Max(1f, Mathf.Round(frequency * safeSamples / SampleRate));
            return cycles * SampleRate / safeSamples;
        }

        /// <summary>
        /// Makes a loop seamless: the extra tail after the loop end is mixed
        /// into the head, then the tail itself is trimmed away by the caller.
        /// An equal-power curve keeps the loudness steady while the two
        /// uncorrelated noise streams overlap; a linear fade would dip there
        /// and sound like a small dropout on every loop.
        /// </summary>
        private static void CrossfadeLoop(float[] data, int loopSamples, int fade)
        {
            if (fade < 2 || loopSamples <= 0 || loopSamples + fade > data.Length)
            {
                return;
            }

            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                float angle = t * Mathf.PI * 0.5f;
                float tailWeight = Mathf.Cos(angle);
                float headWeight = Mathf.Sin(angle);
                data[i] = data[loopSamples + i] * tailWeight + data[i] * headWeight;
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

            public float Next01()
            {
                _state ^= _state << 13;
                _state ^= _state >> 17;
                _state ^= _state << 5;
                return (_state & 0xFFFFFFu) / 16777215f;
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
