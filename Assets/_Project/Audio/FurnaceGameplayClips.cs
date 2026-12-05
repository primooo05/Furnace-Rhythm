using System;
using UnityEngine;

namespace FurnaceRhythm.Audio
{
    /// <summary>
    /// Placeholder gameplay sounds built in code, because the project has no audio files yet. Every cue is
    /// short and its transient is front-loaded, so it lands on the beat and never smears into the next one.
    /// Assign recorded clips on <see cref="FurnaceGameplayAudio"/> to replace any of them.
    /// </summary>
    public static class FurnaceGameplayClips
    {
        private const int _sampleRate = 32000;

        /// <summary>Creates a soft wooden tick played as the marker nears the target band.</summary>
        /// <returns>A new mono clip.</returns>
        public static AudioClip CreateApproachTick()
        {
            return Render("Gameplay Approach Tick", 0.07f, (t, random) =>
                Mathf.Sin(t * 2f * Mathf.PI * 1650f) * Mathf.Exp(-t * 75f) * 0.3f + Noise(random) * Mathf.Exp(-t * 300f) * 0.12f);
        }

        /// <summary>Creates the bright, bell-like Perfect accent.</summary>
        /// <returns>A new mono clip.</returns>
        public static AudioClip CreatePerfectChime()
        {
            return Render("Gameplay Perfect", 0.6f, (t, random) =>
                (Mathf.Sin(t * 2f * Mathf.PI * 1568f) * Mathf.Exp(-t * 6f) * 0.4f +
                 Mathf.Sin(t * 2f * Mathf.PI * 2349f) * Mathf.Exp(-t * 8f) * 0.28f +
                 Mathf.Sin(t * 2f * Mathf.PI * 3951f) * Mathf.Exp(-t * 14f) * 0.16f +
                 Noise(random) * Mathf.Exp(-t * 400f) * 0.3f) * 0.6f);
        }

        /// <summary>Creates the warmer, shorter Good accent.</summary>
        /// <returns>A new mono clip.</returns>
        public static AudioClip CreateGoodChime()
        {
            return Render("Gameplay Good", 0.35f, (t, random) =>
                (Mathf.Sin(t * 2f * Mathf.PI * 1046f) * Mathf.Exp(-t * 11f) * 0.4f +
                 Mathf.Sin(t * 2f * Mathf.PI * 1568f) * Mathf.Exp(-t * 15f) * 0.18f +
                 Noise(random) * Mathf.Exp(-t * 350f) * 0.2f) * 0.55f);
        }

        /// <summary>Creates a dull, falling thud for a Miss.</summary>
        /// <returns>A new mono clip.</returns>
        public static AudioClip CreateMissThud()
        {
            float lowPass = 0f;
            return Render("Gameplay Miss", 0.28f, (t, random) =>
            {
                lowPass += (Noise(random) - lowPass) * 0.08f;
                float body = Mathf.Sin(t * 2f * Mathf.PI * Mathf.Lerp(190f, 95f, Mathf.Clamp01(t * 4f))) * Mathf.Exp(-t * 16f);
                return (body * 0.7f + lowPass * Mathf.Exp(-t * 25f) * 1.2f) * 0.55f;
            });
        }

        /// <summary>Creates a bellows puff and flare for a Heat hit.</summary>
        /// <returns>A new mono clip.</returns>
        public static AudioClip CreateHeatFlare()
        {
            float lowPass = 0f;
            return Render("Gameplay Heat", 0.45f, (t, random) =>
            {
                lowPass += (Noise(random) - lowPass) * Mathf.Lerp(0.25f, 0.05f, Mathf.Clamp01(t / 0.4f));
                float envelope = Mathf.Clamp01(t / 0.015f) * Mathf.Exp(-t * 7f);
                return lowPass * envelope * 1.5f;
            });
        }

        /// <summary>Creates a heavy anvil strike for a Hammer hit.</summary>
        /// <returns>A new mono clip.</returns>
        public static AudioClip CreateHammerStrike()
        {
            return Render("Gameplay Hammer", 0.7f, (t, random) =>
            {
                float click = Noise(random) * Mathf.Exp(-t * 500f) * 0.7f;
                float body = Mathf.Sin(t * 2f * Mathf.PI * Mathf.Lerp(150f, 80f, Mathf.Clamp01(t * 8f))) * Mathf.Exp(-t * 22f) * 0.6f;
                float ring = Mathf.Sin(t * 2f * Mathf.PI * 880f) * Mathf.Exp(-t * 7f) * 0.25f +
                             Mathf.Sin(t * 2f * Mathf.PI * 2180f) * Mathf.Exp(-t * 11f) * 0.14f +
                             Mathf.Sin(t * 2f * Mathf.PI * 3420f) * Mathf.Exp(-t * 18f) * 0.08f;
                return (click + body + ring) * 0.7f;
            });
        }

        /// <summary>Creates the hiss of hot steel entering water for a Quench hit.</summary>
        /// <returns>A new mono clip.</returns>
        public static AudioClip CreateQuenchHiss()
        {
            float previous = 0f;
            return Render("Gameplay Quench", 0.9f, (t, random) =>
            {
                // A first difference of noise is a cheap high-pass: bright steam without a rumble.
                float noise = Noise(random);
                float high = noise - previous;
                previous = noise;
                float envelope = Mathf.Clamp01(t / 0.02f) * Mathf.Exp(-t * 3.2f);
                float bubble = Mathf.Sin(t * 2f * Mathf.PI * (300f + 80f * Mathf.Sin(t * 40f))) * Mathf.Exp(-t * 12f) * 0.15f;
                return high * envelope * 0.35f + bubble;
            });
        }

        /// <summary>Creates a two-note chime for a finished workpiece.</summary>
        /// <returns>A new mono clip.</returns>
        public static AudioClip CreateWorkpieceComplete()
        {
            return Render("Gameplay Workpiece", 0.7f, (t, random) =>
            {
                float first = Mathf.Sin(t * 2f * Mathf.PI * 784f) * Mathf.Exp(-t * 7f);
                float second = t < 0.11f ? 0f : Mathf.Sin((t - 0.11f) * 2f * Mathf.PI * 1175f) * Mathf.Exp(-(t - 0.11f) * 6f);
                return (first * 0.3f + second * 0.32f) * 0.7f;
            });
        }

        /// <summary>Creates a rising three-strike flourish for a finished shift.</summary>
        /// <returns>A new mono clip.</returns>
        public static AudioClip CreateShiftComplete()
        {
            float[] times = { 0f, 0.16f, 0.32f };
            float[] pitches = { 659f, 880f, 1319f };
            return Render("Gameplay Shift Complete", 1.6f, (t, random) =>
            {
                float sum = 0f;
                for (int i = 0; i < times.Length; i++)
                {
                    float local = t - times[i];
                    if (local < 0f)
                        continue;
                    float decay = i == times.Length - 1 ? 2.6f : 8f;
                    sum += (Mathf.Sin(local * 2f * Mathf.PI * pitches[i]) * 0.3f + Mathf.Sin(local * 2f * Mathf.PI * pitches[i] * 2.01f) * 0.12f) *
                           Mathf.Exp(-local * decay) + Noise(random) * Mathf.Exp(-local * 400f) * 0.15f;
                }

                return sum * 0.6f;
            });
        }

        /// <summary>Creates a tong scrape and clank for a Turn (the workpiece is rotated on the anvil).</summary>
        /// <returns>A new mono clip.</returns>
        public static AudioClip CreateTurnScrape()
        {
            float band = 0f;
            float previous = 0f;
            return Render("Forge Turn", 0.22f, (t, random) =>
            {
                float noise = Noise(random);
                // A crude band-pass: high-pass the noise, then smooth it.
                float high = noise - previous;
                previous = noise;
                band += (high - band) * 0.35f;
                float clank = Mathf.Sin(t * 2f * Mathf.PI * 740f) * Mathf.Exp(-t * 38f) * 0.35f +
                              Mathf.Sin(t * 2f * Mathf.PI * 1110f) * Mathf.Exp(-t * 52f) * 0.2f;
                return (band * Mathf.Exp(-t * 14f) * 0.9f + clank) * 0.7f;
            });
        }

        /// <summary>Creates the metronome click; the accented version marks the first beat of a measure.</summary>
        /// <param name="accent">True for the downbeat.</param>
        /// <returns>A new mono clip.</returns>
        public static AudioClip CreateMetronome(bool accent)
        {
            float pitch = accent ? 2100f : 1500f;
            return Render(accent ? "Forge Metronome Accent" : "Forge Metronome", 0.05f, (t, random) =>
                Mathf.Sin(t * 2f * Mathf.PI * pitch) * Mathf.Exp(-t * 110f) * 0.5f + Noise(random) * Mathf.Exp(-t * 500f) * 0.15f);
        }

        /// <summary>Creates a short buzz for a wrong action.</summary>
        /// <returns>A new mono clip.</returns>
        public static AudioClip CreateWrongBuzz()
        {
            return Render("Forge Wrong Action", 0.2f, (t, random) =>
            {
                float square = Mathf.Sign(Mathf.Sin(t * 2f * Mathf.PI * 140f)) * 0.18f + Mathf.Sign(Mathf.Sin(t * 2f * Mathf.PI * 147f)) * 0.12f;
                return square * Mathf.Exp(-t * 14f);
            });
        }

        /// <summary>Creates the rising Forge Fever stinger, or its falling end.</summary>
        /// <param name="rising">True when Fever starts.</param>
        /// <returns>A new mono clip.</returns>
        public static AudioClip CreateFeverStinger(bool rising)
        {
            return Render(rising ? "Forge Fever On" : "Forge Fever Off", rising ? 0.7f : 0.45f, (t, random) =>
            {
                float sweep = rising ? Mathf.Lerp(330f, 990f, Mathf.Clamp01(t * 2.2f)) : Mathf.Lerp(660f, 220f, Mathf.Clamp01(t * 3f));
                float tone = Mathf.Sin(t * 2f * Mathf.PI * sweep) * 0.3f + Mathf.Sin(t * 2f * Mathf.PI * sweep * 1.5f) * 0.12f;
                return (tone * Mathf.Exp(-t * (rising ? 3f : 6f)) + Noise(random) * Mathf.Exp(-t * 30f) * 0.08f) * 0.7f;
            });
        }

        /// <summary>Creates the card reveal shimmer.</summary>
        /// <returns>A new mono clip.</returns>
        public static AudioClip CreateRevealShimmer()
        {
            float[] pitches = { 1318.5f, 1760f, 2217.5f, 2637f };
            return Render("Forge Card Reveal", 1.1f, (t, random) =>
            {
                float sum = 0f;
                for (int i = 0; i < pitches.Length; i++)
                {
                    float local = t - i * 0.06f;
                    if (local >= 0f)
                        sum += Mathf.Sin(local * 2f * Mathf.PI * pitches[i]) * Mathf.Exp(-local * 4f) * 0.16f;
                }

                return sum + Noise(random) * Mathf.Exp(-t * 60f) * 0.05f;
            });
        }

        private static AudioClip Render(string name, float duration, Func<float, System.Random, float> sample)
        {
            int length = Mathf.Max(1, Mathf.RoundToInt(duration * _sampleRate));
            float[] samples = new float[length];
            System.Random random = new System.Random(name.GetHashCode());
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)_sampleRate;
                float edge = Mathf.Clamp01(i / 32f) * Mathf.Clamp01((length - i) / 64f);
                samples[i] = Mathf.Clamp(sample(t, random) * edge, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, length, 1, _sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static float Noise(System.Random random)
        {
            return (float)(random.NextDouble() * 2.0 - 1.0);
        }
    }
}
