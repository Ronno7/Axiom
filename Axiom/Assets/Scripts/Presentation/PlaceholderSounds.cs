using UnityEngine;

namespace GeometricFlight.Presentation
{
    /// <summary>
    /// Placeholder sounds generated in code until real sound design replaces them: the ship's
    /// impact when it is destroyed, the rising tone of its rebuild, and the glassy sting of a jet derezzed on a ribbon.
    /// Each clip is made once, on first use.
    /// </summary>
    public static class PlaceholderSounds
    {
        private const int Rate = 24000;
        private static AudioClip impact, build, ribbonDerez, sightClose;

        /// <summary>A low thump under a short burst of noise, about 0.45 s.</summary>
        public static AudioClip ShipImpact => impact != null ? impact : impact = MakeImpact();

        /// <summary>A soft tone rising over the rebuild (0.75 s to 2.5 s after the crash).</summary>
        public static AudioClip ShipBuild => build != null ? build : build = MakeBuild(1.75f);

        /// <summary>A bright zing into a falling crystalline shimmer, about 0.7 s: a jet derezzed on a ribbon.</summary>
        public static AudioClip RibbonDerez => ribbonDerez != null ? ribbonDerez : ribbonDerez = MakeRibbonDerez();
        /// <summary>The gun sight closing on a target: a short, dry two-tone click, 60 ms.</summary>
        public static AudioClip SightClose => sightClose != null ? sightClose : sightClose = MakeSightClose();

        private static AudioClip MakeSightClose()
        {
            var samples = new float[(int)(Rate * 0.06f)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)Rate;
                float high = Mathf.Sin(2f * Mathf.PI * 2400f * t) * Mathf.Exp(-t * 160f);
                float low = Mathf.Sin(2f * Mathf.PI * 1200f * t) * Mathf.Exp(-Mathf.Max(0f, t - 0.018f) * 120f) * (t > 0.018f ? 1f : 0f);
                samples[i] = 0.45f * high + 0.35f * low;
            }
            return Clip("Sight close (placeholder)", samples);
        }

        private static AudioClip MakeRibbonDerez()
        {
            const float Seconds = 0.7f;
            var samples = new float[(int)(Rate * Seconds)];
            var random = new System.Random(23);
            float zing = 0f;
            float[] partials = { 1318.5f, 1975.5f, 2637f, 3951f };
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)Rate;
                zing += 2f * Mathf.PI * Mathf.Lerp(900f, 2200f, Mathf.Clamp01(t / 0.06f)) / Rate;
                float rise = Mathf.Sin(zing) * Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 40f);
                float shimmer = 0f;
                for (int k = 0; k < partials.Length; k++)
                    shimmer += Mathf.Sin(2f * Mathf.PI * partials[k] * (1f - 0.08f * t) * t) * Mathf.Exp(-t * (5f + k * 2.5f)) / (k + 1f);
                float sparkle = ((float)random.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 14f) * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 31f * t));
                float onset = Mathf.Clamp01((t - 0.03f) / 0.01f);
                samples[i] = 0.35f * rise + onset * (0.34f * shimmer + 0.12f * sparkle);
            }
            return Clip("Ribbon derez (placeholder)", samples);
        }

        private static AudioClip MakeImpact()
        {
            var samples = new float[(int)(Rate * 0.45f)];
            var random = new System.Random(11);
            float phase = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)Rate;
                phase += 2f * Mathf.PI * Mathf.Lerp(70f, 38f, t / 0.45f) / Rate;
                float thump = Mathf.Sin(phase) * Mathf.Exp(-t * 9f);
                float noise = ((float)random.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 28f);
                float crack = Mathf.Sin(2f * Mathf.PI * 1900f * t) * Mathf.Exp(-t * 90f);
                samples[i] = 0.62f * thump + 0.32f * noise + 0.18f * crack;
            }
            return Clip("Ship impact (placeholder)", samples);
        }

        private static AudioClip MakeBuild(float seconds)
        {
            var samples = new float[(int)(Rate * seconds)];
            float a = 0f, b = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)Rate, u = t / seconds;
                float pitch = Mathf.Lerp(196f, 392f, u * u);
                a += 2f * Mathf.PI * pitch / Rate;
                b += 2f * Mathf.PI * pitch * 1.5f / Rate;
                float envelope = Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((seconds - t) / 0.12f);
                float shimmer = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 9f * t);
                samples[i] = envelope * shimmer * (0.32f * Mathf.Sin(a) + 0.12f * Mathf.Sin(b));
            }
            return Clip("Ship rebuild (placeholder)", samples);
        }

        private static AudioClip Clip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
