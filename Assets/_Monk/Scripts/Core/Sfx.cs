using System;
using System.Collections.Generic;
using UnityEngine;

namespace Monk.Core
{
    /// <summary>Every sound is synthesised, so the project needs no audio files.</summary>
    public static class Sfx
    {
        private const int Rate = 22050;
        private const float Tau = Mathf.PI * 2f;
        private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();

        private static AudioClip Make(string name, float seconds, Func<int, float, float> f, bool loop = false)
        {
            if (Cache.TryGetValue(name, out var c) && c != null) return c;
            int n = Mathf.RoundToInt(seconds * Rate);
            var d = new float[n];
            float peak = 1e-4f;
            for (int i = 0; i < n; i++) { d[i] = f(i, i / (float)Rate); peak = Mathf.Max(peak, Mathf.Abs(d[i])); }
            for (int i = 0; i < n; i++) d[i] *= 0.9f / peak;
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(d, 0);
            return Cache[name] = clip;
        }

        private static float S(float f, float t, float p = 0f) => Mathf.Sin(Tau * f * t + p);
        private static System.Random Rng(int seed) => new System.Random(seed);
        private static float Nz(System.Random r) => (float)r.NextDouble() * 2f - 1f;

        public static AudioClip Click() { var r = Rng(1); return Make("click", 0.06f, (i, t) => (Nz(r) * 0.5f + S(1800, t)) * Mathf.Exp(-t * 90f)); }
        public static AudioClip Coin() => Make("coin", 0.3f, (i, t) => (S(1320, t) + 0.6f * S(1980, t)) * Mathf.Exp(-t * 9f));
        public static AudioClip Pickup() => Make("pickup", 0.25f, (i, t) => S(520 + 900 * t, t) * Mathf.Exp(-t * 10f));
        public static AudioClip Deny() => Make("deny", 0.25f, (i, t) => (S(150, t) + 0.5f * S(158, t)) * Mathf.Exp(-t * 6f));

        public static AudioClip Footstep() { var r = Rng(2); float lp = 0f; return Make("step", 0.28f, (i, t) => { lp += (Nz(r) - lp) * 0.08f; return (lp * 3f + S(60, t) * 0.6f) * Mathf.Exp(-t * 16f); }); }
        public static AudioClip Clicking() { var r = Rng(3); return Make("clicking", 0.7f, (i, t) => { float g = (t % 0.18f) < 0.02f ? 1f : 0f; return (Nz(r) * 0.4f + S(900 + 400 * Mathf.Sin(t * 7f), t)) * g * Mathf.Exp(-(t % 0.18f) * 60f); }); }
        public static AudioClip Growl() { var r = Rng(4); return Make("growl", 1.2f, (i, t) => (S(70 + 15 * Mathf.Sin(t * 9f), t) + 0.4f * Nz(r) * (0.5f + 0.5f * Mathf.Sin(t * 40f))) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.2f))); }
        public static AudioClip Roar() { var r = Rng(5); return Make("roar", 1.6f, (i, t) => (S(110 - 30 * t, t) + 0.7f * Nz(r) * (0.6f + 0.4f * S(30, t))) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.6f))); }
        public static AudioClip Sonar() => Make("sonar", 1.4f, (i, t) => S(420 - 260 * t, t) * Mathf.Exp(-t * 2.6f));
        public static AudioClip Lunge() { var r = Rng(6); float lp = 0f; return Make("lunge", 0.5f, (i, t) => { lp += (Nz(r) - lp) * 0.25f; return lp * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.5f)); }); }
        public static AudioClip Glass() { var r = Rng(7); return Make("glass", 0.9f, (i, t) => { float n = Nz(r); return (n * Mathf.Exp(-t * 7f) + 0.5f * S(3200 + 800 * n, t) * Mathf.Exp(-t * 18f)); }); }
        public static AudioClip Splash() { var r = Rng(8); float lp = 0f; return Make("splash", 0.6f, (i, t) => { float n = Nz(r); float hp = n - lp; lp += (n - lp) * 0.2f; return hp * Mathf.Exp(-t * 7f); }); }
        public static AudioClip Thud() { var r = Rng(9); float lp = 0f; return Make("thud", 0.3f, (i, t) => { lp += (Nz(r) - lp) * 0.05f; return (S(55, t) + lp * 2f) * Mathf.Exp(-t * 14f); }); }
        public static AudioClip Slam() { var r = Rng(10); float lp = 0f; return Make("slam", 1.2f, (i, t) => { lp += (Nz(r) - lp) * 0.04f; return (S(42, t) * 1.2f + lp * 3f) * Mathf.Exp(-t * 4f); }); }
        public static AudioClip SlapConcrete() { var r = Rng(21); float lp = 0f; return Make("slap_conc", 0.16f, (i, t) => { lp += (Nz(r) - lp) * 0.2f; return (lp + S(110, t)) * Mathf.Exp(-t * 28f); }); }
        public static AudioClip SlapMetal() { var r = Rng(22); return Make("slap_metal", 0.4f, (i, t) => (S(520, t) + 0.6f * S(790, t) + 0.3f * S(1330, t) + 0.2f * Nz(r)) * Mathf.Exp(-t * 14f)); }
        public static AudioClip SlapGrate() { var r = Rng(23); return Make("slap_grate", 0.3f, (i, t) => (S(240, t) * 0.6f + Nz(r) * Mathf.Sin(t * 120f)) * Mathf.Exp(-t * 18f)); }
        public static AudioClip SlapWood() { var r = Rng(24); float lp = 0f; return Make("slap_wood", 0.2f, (i, t) => { lp += (Nz(r) - lp) * 0.12f; return (lp * 2f + S(180, t)) * Mathf.Exp(-t * 22f); }); }
        public static AudioClip SlapGlass() { var r = Rng(25); return Make("slap_glass", 0.3f, (i, t) => (S(2400, t) + 0.5f * S(3100, t) + 0.1f * Nz(r)) * Mathf.Exp(-t * 26f)); }
        public static AudioClip SlapSlime() { var r = Rng(26); float lp = 0f; return Make("slap_slime", 0.3f, (i, t) => { lp += (Nz(r) - lp) * 0.07f; return (lp * 3f + S(90 + 60 * Mathf.Sin(t * 30f), t) * 0.7f) * Mathf.Exp(-t * 11f); }); }
        public static AudioClip Spark() { var r = Rng(27); return Make("spark", 0.25f, (i, t) => Nz(r) * (Mathf.Sin(t * 400f) > 0 ? 1f : 0.2f) * Mathf.Exp(-t * 14f)); }
        public static AudioClip Groan() { var r = Rng(31); float lp = 0f; return Make("groan", 2.4f, (i, t) => { lp += (Nz(r) - lp) * 0.02f; return (S(55 + 20 * Mathf.Sin(t * 1.3f), t) * 0.7f + lp * 3f + 0.25f * S(310 - 60 * t, t)) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 2.4f)); }); }
        public static AudioClip Heartbeat() => Make("heartbeat", 0.9f, (i, t) => (S(48, t) * Mathf.Exp(-((t - 0.05f) * (t - 0.05f)) * 900f) + 0.7f * S(40, t) * Mathf.Exp(-((t - 0.32f) * (t - 0.32f)) * 900f)));
        public static AudioClip Hiss() { var r = Rng(32); float lp = 0f; return Make("hiss", 1.6f, (i, t) => { float n = Nz(r); float hp = n - lp; lp += (n - lp) * 0.3f; return hp * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.6f)); }); }
        public static AudioClip Clank2() { var r = Rng(33); return Make("clank2", 1.2f, (i, t) => (S(180, t) + 0.5f * S(473, t) + 0.3f * S(911, t) + 0.1f * Nz(r)) * Mathf.Exp(-t * 5f)); }
        public static AudioClip Crackle() { var r = Rng(41); float lp = 0f; return Make("crackle", 3f, (i, t) => { lp += (Nz(r) - lp) * 0.3f; float pop = r.NextDouble() < 0.0015 ? 1f : 0f; return lp * 0.25f + pop * Nz(r); }); }
        public static AudioClip Crunch() { var r = Rng(51); float lp = 0f; return Make("crunch", 0.9f, (i, t) => { lp += (Nz(r) - lp) * 0.15f; float snap = t < 0.5f ? Mathf.Exp(-(t % 0.11f) * 60f) : 0f; return lp * 2f * Mathf.Exp(-t * 5f) + Nz(r) * snap * 0.7f + S(45, t) * Mathf.Exp(-t * 7f); }); }
        public static AudioClip Alarm() => Make("alarm", 0.4f, (i, t) => (S(t % 0.2f < 0.1f ? 620 : 480, t) > 0 ? 0.5f : -0.5f) * Mathf.Exp(-t * 3f));
        public static AudioClip Squeak() => Make("squeak", 0.3f, (i, t) => (S(760 + 900 * Mathf.Min(t, 0.12f) / 0.12f - 500 * Mathf.Max(0f, t - 0.12f), t) + 0.4f * S(1520 + 1800 * Mathf.Min(t, 0.12f), t)) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.3f)));
        /// <summary>A cheesy mid-90s polyphonic ringtone: square-wave notes.</summary>
        public static AudioClip Ringtone() => Make("ringtone", 1.9f, (i, t) =>
        {
            float[] notes = { 659, 587, 370, 415, 554, 494, 294, 330, 494, 440, 277, 330, 440 };
            float[] len = { 0.12f, 0.12f, 0.2f, 0.2f, 0.12f, 0.12f, 0.2f, 0.2f, 0.12f, 0.12f, 0.2f, 0.2f, 0.4f };
            float at = 0f;
            for (int k = 0; k < notes.Length; k++) { if (t < at + len[k]) return (S(notes[k], t) > 0f ? 0.5f : -0.5f) * Mathf.Exp(-(t - at) * 4f); at += len[k]; }
            return 0f;
        });
        /// <summary>A dial-up modem screech.</summary>
        public static AudioClip DialUp() { var r = Rng(61); return Make("dialup", 2.6f, (i, t) =>
        {
            float dtmf = t < 0.7f ? 0.4f * (S(697 + 100 * Mathf.Floor(t * 12f % 4f), t) + S(1209 + 90 * Mathf.Floor(t * 7f % 3f), t)) : 0f;
            float screech = t > 0.8f ? 0.35f * S(1200 + 900 * Mathf.Sin(t * 3f) + 300 * Mathf.Sin(t * 41f), t) + 0.3f * Nz(r) * (0.5f + 0.5f * S(11f, t)) : 0f;
            return (dtmf + screech) * Mathf.Clamp01(Mathf.Min(t / 0.05f, (2.6f - t) / 0.2f));
        }); }
        public static AudioClip Ding() => Make("ding", 1.4f, (i, t) => (S(1175, t) + 0.5f * S(1760, t) + 0.2f * S(2349, t)) * Mathf.Exp(-t * 3.2f));
        public static AudioClip ElevatorRumble() { var r = Rng(62); float lp = 0f; return Make("elevrumble", 4f, (i, t) => { lp += (Nz(r) - lp) * 0.02f; return (lp * 3f + 0.5f * S(48 + 3 * Mathf.Sin(t * 2f), t) + 0.2f * S(96, t)) * Mathf.Clamp01(Mathf.Min(t / 0.4f, (4f - t) / 0.5f)); }); }
        /// <summary>The safe room's tone: a fridge hum, faint lo-fi radio static, the odd tick of a wall clock. Looping.</summary>
        public static AudioClip RoomTone() { var r = Rng(63); float lp = 0f, lp2 = 0f; return Make("roomtone", 4f, (i, t) =>
        {
            lp += (Nz(r) - lp) * 0.04f; lp2 += (Nz(r) - lp2) * 0.5f;
            float hum = 0.45f * S(60, t) + 0.25f * S(120, t) + 0.1f * S(180, t);
            float radio = 0.12f * lp2 * (0.6f + 0.4f * S(0.7f, t)) + 0.05f * lp * 8f * S(0.3f, t);
            float tick = (t % 1f) < 0.012f ? 0.5f * Nz(r) : 0f;
            return hum + radio + tick;
        }, true); }
        /// <summary>The wall-clock tick.</summary>
        public static AudioClip Tick() { var r = Rng(64); return Make("tick", 0.05f, (i, t) => (Nz(r) * 0.6f + S(2400, t)) * Mathf.Exp(-t * 120f)); }
        public static AudioClip Clank() { var r = Rng(65); return Make("clank", 0.35f, (i, t) => (S(310, t) + 0.5f * S(587, t) + 0.3f * S(1130, t) + 0.15f * Nz(r)) * Mathf.Exp(-t * 11f)); }
        public static AudioClip Beep() => Make("beep", 0.12f, (i, t) => S(880, t) * Mathf.Exp(-t * 20f));
        public static AudioClip Whoosh() { var r = Rng(11); float lp = 0f; return Make("whoosh", 0.5f, (i, t) => { lp += (Nz(r) - lp) * 0.1f; return lp * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.5f)); }); }

        /// <summary>Wind in the redwood canopy, looping.</summary>
        public static AudioClip Wind() { var r = Rng(12); float lp = 0f; return Make("wind", 4f, (i, t) => { lp += (Nz(r) - lp) * 0.02f; return lp * (0.6f + 0.4f * S(0.5f, t)); }); }
        /// <summary>Concrete-facility room tone: a low hum and the odd tick, looping.</summary>
        public static AudioClip Hum() => Make("hum", 1f, (i, t) => 0.5f * S(50, t) + 0.3f * S(100, t, 0.4f) + 0.1f * S(150, t));
        public static AudioClip Drip() => Make("drip", 0.35f, (i, t) => S(1400 - 700 * t, t) * Mathf.Exp(-t * 22f));
        public static AudioClip CaveRumble() { var r = Rng(13); float lp = 0f; return Make("cave", 4f, (i, t) => { lp += (Nz(r) - lp) * 0.012f; return lp * 4f + 0.2f * S(37, t); }); }
    }
}
