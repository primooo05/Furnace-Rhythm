using System;
using UnityEngine;

namespace FurnaceRhythm.Audio
{
    /// <summary>
    /// Builds small interface sounds and a furnace ambience loop in code. The project has no audio
    /// assets yet; these keep the menus audible and let the volume settings do something real until
    /// recorded clips are assigned.
    /// </summary>
    public static class FurnaceSynthesizedClips
    {
        private const int _sampleRate = 32000;

        /// <summary>Creates a short, bright metallic tick for hover and focus.</summary>
        /// <returns>A new mono clip.</returns>
        public static AudioClip CreateHoverTick()
        {
            return Render("Furnace UI Hover", 0.06f, (t, random) =>
            {
                float envelope = Mathf.Exp(-t * 90f);
                return (Mathf.Sin(t * 2f * Mathf.PI * 2350f) * 0.6f + Noise(random) * 0.25f) * envelope * 0.35f;
            });
        }

        /// <summary>Creates a small anvil "ting" with inharmonic partials for confirmations.</summary>
        /// <returns>A new mono clip.</returns>
        public static AudioClip CreateConfirmTing()
        {
            return Render("Furnace UI Confirm", 0.45f, (t, random) =>
            {
                float strike = Noise(random) * Mathf.Exp(-t * 260f) * 0.5f;
                float ring = Mathf.Sin(t * 2f * Mathf.PI * 1180f) * Mathf.Exp(-t * 9f) * 0.45f +
                             Mathf.Sin(t * 2f * Mathf.PI * 2710f) * Mathf.Exp(-t * 14f) * 0.25f +
                             Mathf.Sin(t * 2f * Mathf.PI * 4330f) * Mathf.Exp(-t * 22f) * 0.15f;
                return (strike + ring) * 0.55f;
            });
        }

        /// <summary>Creates a dull low clunk for closing panels.</summary>
        /// <returns>A new mono clip.</returns>
        public static AudioClip CreateBackClunk()
        {
            float lowPass = 0f;
            return Render("Furnace UI Back", 0.2f, (t, random) =>
            {
                lowPass += (Noise(random) - lowPass) * 0.12f;
                float body = Mathf.Sin(t * 2f * Mathf.PI * Mathf.Lerp(260f, 170f, t * 5f)) * Mathf.Exp(-t * 28f);
                return (body * 0.7f + lowPass * Mathf.Exp(-t * 40f) * 0.9f) * 0.5f;
            });
        }

        /// <summary>Creates a rising furnace whoosh capped by a strike, for starting a shift.</summary>
        /// <returns>A new mono clip.</returns>
        public static AudioClip CreateIgniteWhoosh()
        {
            const float duration = 1.1f;
            float lowPass = 0f;
            return Render("Furnace UI Ignite", duration, (t, random) =>
            {
                float swell = Mathf.SmoothStep(0f, 1f, t / 0.55f) * Mathf.Exp(-Mathf.Max(0f, t - 0.55f) * 6f);
                float cutoff = Mathf.Lerp(0.03f, 0.25f, Mathf.Clamp01(t / 0.55f));
                lowPass += (Noise(random) - lowPass) * cutoff;
                float strikeTime = t - 0.5f;
                float strike = strikeTime < 0f
                    ? 0f
                    : Mathf.Sin(strikeTime * 2f * Mathf.PI * 1180f) * Mathf.Exp(-strikeTime * 7f) * 0.35f +
                      Mathf.Sin(strikeTime * 2f * Mathf.PI * 2710f) * Mathf.Exp(-strikeTime * 12f) * 0.18f;
                return lowPass * swell * 1.6f + strike;
            });
        }

        /// <summary>Creates a seamless low furnace roar with soft crackles.</summary>
        /// <returns>A new looping mono clip.</returns>
        public static AudioClip CreateFurnaceAmbience()
        {
            const float duration = 8f;
            const float crossfade = 1f;
            int length = Mathf.RoundToInt(duration * _sampleRate);
            int fadeLength = Mathf.RoundToInt(crossfade * _sampleRate);
            int total = length + fadeLength;
            float[] raw = new float[total];
            System.Random random = new System.Random(1337);

            float brown = 0f;
            float roar = 0f;
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)_sampleRate;
                brown = Mathf.Clamp(brown + Noise(random) * 0.02f, -1f, 1f) * 0.998f;
                roar += (Noise(random) - roar) * 0.015f;
                float breathe = 0.75f + 0.25f * Mathf.Sin(t * 2f * Mathf.PI * 0.25f);
                float crackle = random.NextDouble() < 0.00035 ? Noise(random) * 0.9f : 0f;
                raw[i] = (brown * 0.9f + roar * 2.2f) * breathe * 0.45f + crackle;
            }

            // Blend the tail into the head so the loop point is inaudible.
            float[] samples = new float[length];
            for (int i = 0; i < length; i++)
            {
                if (i < fadeLength)
                {
                    float blend = i / (float)fadeLength;
                    samples[i] = raw[i] * blend + raw[length + i] * (1f - blend);
                }
                else
                {
                    samples[i] = raw[i];
                }
            }

            AudioClip clip = AudioClip.Create("Furnace Ambience", length, 1, _sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip Render(string name, float duration, Func<float, System.Random, float> sample)
        {
            int length = Mathf.Max(1, Mathf.RoundToInt(duration * _sampleRate));
            float[] samples = new float[length];
            System.Random random = new System.Random(name.GetHashCode());
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)_sampleRate;
                // A short fade at both ends prevents clicks.
                float edge = Mathf.Clamp01(i / 64f) * Mathf.Clamp01((length - i) / 64f);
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
