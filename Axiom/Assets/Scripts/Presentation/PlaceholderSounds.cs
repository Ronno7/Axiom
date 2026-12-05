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
        private static AudioClip impact, build, ribbonDerez, sightClose, lockWarning, missileInbound, gunShot, shotHit,
            targetKill, empCharge;

        /// <summary>One shot of the gun: a soft falling chirp, 50 ms, quiet enough for eight a second.</summary>
        public static AudioClip GunShot => gunShot != null ? gunShot : gunShot = MakeChirp("Gun shot (placeholder)", 0.05f, 1500f, 650f, 0.25f);

        /// <summary>A shot landing on a target: a bright metallic tick, 45 ms.</summary>
        public static AudioClip ShotHit => shotHit != null ? shotHit : shotHit = MakeChirp("Shot hit (placeholder)", 0.045f, 3400f, 2800f, 0.5f);

        /// <summary>A target derezzed by your fire: a low thump under a falling crystalline zing, 0.55 s.</summary>
        public static AudioClip TargetKill => targetKill != null ? targetKill : targetKill = MakeTargetKill();

        /// <summary>The EMP drawing in its charge: a whine rising over 0.45 s into the blast.</summary>
        private static AudioClip surgeRise, surgeWind;
        /// <summary>A ribbon surge taking hold: a gritty rush rising.</summary>
        public static AudioClip SurgeRise => surgeRise != null ? surgeRise : surgeRise = MakeChirp("Surge rise (placeholder)", 0.55f, 260f, 1250f, 0.9f);
        /// <summary>The wind of a surge, a seamless loop the surge's level turns up.</summary>
        public static AudioClip SurgeWind => surgeWind != null ? surgeWind : surgeWind = MakeWind(2f);
        public static AudioClip EmpCharge => empCharge != null ? empCharge : empCharge = MakeChirp("EMP charge (placeholder)", 0.45f, 220f, 1760f, 0f);

        /// <summary>A tone gliding from <paramref name="from"/> to <paramref name="to"/> Hz with <paramref name="noise"/> of
        /// grit, fading out; short ones are clicks, long ones whines.</summary>
        private static AudioClip MakeChirp(string name, float seconds, float from, float to, float noise)
        {
            var samples = new float[(int)(Rate * seconds)];
            var random = new System.Random(name.Length);
            float phase = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)Rate, share = t / seconds;
                phase += 2f * Mathf.PI * Mathf.Lerp(from, to, share) / Rate;
                float body = Mathf.Sin(phase) + 0.3f * Mathf.Sin(2f * phase);
                float grit = ((float)random.NextDouble() * 2f - 1f) * noise;
                float envelope = Mathf.Clamp01(t / 0.003f) * (seconds > 0.2f ? Mathf.SmoothStep(0f, 1f, share) * Mathf.Clamp01((seconds - t) / 0.03f)
                    : Mathf.Exp(-share * 4f));
                samples[i] = 0.4f * (body + grit) * envelope;
            }
            return Clip(name, samples);
        }

        /// <summary>Rushing air: noise through two low-pass stages, its end blended into its start so it loops.</summary>
        private static AudioClip MakeWind(float seconds)
        {
            int n = (int)(Rate * seconds), blend = Rate / 10;
            var raw = new float[n + blend];
            var random = new System.Random(7);
            float low = 0f, lower = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float white = (float)random.NextDouble() * 2f - 1f;
                low += 0.09f * (white - low);
                lower += 0.02f * (white - lower);
                raw[i] = 1.6f * low + 2.2f * lower;
            }
            var samples = new float[n];
            for (int i = 0; i < n; i++)
            {
                float into = i < blend ? i / (float)blend : 1f; // the tail past the end fades in under the start
                samples[i] = 0.5f * (i < blend ? raw[i] * into + raw[n + i] * (1f - into) : raw[i]);
            }
            return Clip("Surge wind (placeholder)", samples);
        }

        private static AudioClip MakeTargetKill()
        {
            const float Seconds = 0.55f;
            var samples = new float[(int)(Rate * Seconds)];
            var random = new System.Random(41);
            float zing = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)Rate;
                float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(140f, 55f, Mathf.Clamp01(t / 0.25f)) * t) * Mathf.Exp(-t * 9f);
                zing += 2f * Mathf.PI * Mathf.Lerp(2600f, 900f, Mathf.Clamp01(t / 0.4f)) / Rate;
                float fall = Mathf.Sin(zing) * Mathf.Exp(-t * 7f);
                float burst = ((float)random.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 28f);
                samples[i] = Mathf.Clamp01(t / 0.003f) * (0.55f * thump + 0.25f * fall + 0.3f * burst);
            }
            return Clip("Target kill (placeholder)", samples);
        }

        /// <summary>A low thump under a short burst of noise, about 0.45 s.</summary>
        public static AudioClip ShipImpact => impact != null ? impact : impact = MakeImpact();

        /// <summary>A soft tone rising over the rebuild (0.75 s to 2.5 s after the crash).</summary>
        public static AudioClip ShipBuild => build != null ? build : build = MakeBuild(1.75f);

        /// <summary>A bright zing into a falling crystalline shimmer, about 0.7 s: a jet derezzed on a ribbon.</summary>
        public static AudioClip RibbonDerez => ribbonDerez != null ? ribbonDerez : ribbonDerez = MakeRibbonDerez();
        /// <summary>The gun sight closing on a target: a short, dry two-tone click, 60 ms.</summary>
        public static AudioClip SightClose => sightClose != null ? sightClose : sightClose = MakeSightClose();

        /// <summary>A Program building its lock on the ship: a soft two-tone warble, low then high, 0.2 s.</summary>
        public static AudioClip LockWarning => lockWarning != null ? lockWarning : lockWarning = MakeWarning(0.2f, 1046.5f, 1396.9f);

        /// <summary>A Program's missile homing on the ship: one hard, bright beep, 80 ms, repeated fast.</summary>
        public static AudioClip MissileInbound => missileInbound != null ? missileInbound : missileInbound = MakeWarning(0.08f, 1975.5f, 1975.5f);

        /// <summary>A beep that holds <paramref name="first"/> for its first half and <paramref name="second"/> for the
        /// rest, square-ish (odd harmonics) for an alarm's edge, with short fades so it never clicks.</summary>
        private static AudioClip MakeWarning(float seconds, float first, float second)
        {
            var samples = new float[(int)(Rate * seconds)];
            float phase = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)Rate;
                phase += 2f * Mathf.PI * (t < seconds * 0.5f ? first : second) / Rate;
                float tone = Mathf.Sin(phase) + Mathf.Sin(3f * phase) / 3f + Mathf.Sin(5f * phase) / 5f;
                float edge = Mathf.Clamp01(t / 0.005f) * Mathf.Clamp01((seconds - t) / 0.01f);
                samples[i] = 0.35f * tone * edge;
            }
            return Clip("Missile warning (placeholder)", samples);
        }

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
