using System;
using System.Collections.Generic;

namespace Monk.World
{
    public struct Pt
    {
        public float x, z;
        public Pt(float x, float z) { this.x = x; this.z = z; }
        public static Pt operator +(Pt a, Pt b) => new Pt(a.x + b.x, a.z + b.z);
        public static Pt operator -(Pt a, Pt b) => new Pt(a.x - b.x, a.z - b.z);
        public static Pt operator *(Pt a, float s) => new Pt(a.x * s, a.z * s);
        public float Length => (float)Math.Sqrt(x * x + z * z);
        public static float Distance(Pt a, Pt b) => (a - b).Length;
    }

    public struct HousePlot
    {
        public Pt pos;
        public float yaw;       // degrees; the front (door side) of the house is local +Z
        public float baseY;     // ground height the house is levelled to
        public bool fenced;
        public int variant;

        /// <summary>Local (x right, z toward the front) to world, ignoring height.</summary>
        public Pt ToWorld(float lx, float lz)
        {
            double a = yaw * Math.PI / 180.0;
            float s = (float)Math.Sin(a), c = (float)Math.Cos(a);
            return new Pt(pos.x + lx * c + lz * s, pos.z - lx * s + lz * c);
        }
    }

    public sealed class PathLine
    {
        public readonly List<Pt> points = new List<Pt>();
        public float width = 2.2f;
    }

    public struct FenceSeg { public Pt a, b; public FenceSeg(Pt a, Pt b) { this.a = a; this.b = b; } }

    /// <summary>
    /// The liminal suburb as data: rolling pastel hills, a big central hill with a water tower, cream houses dotted
    /// over the slopes, dirt paths, picket fences, and a levelled pad for the spawn hub. Everything comes from a seed.
    /// World units are metres; the world spans -Half..Half on x and z.
    /// </summary>
    public static class SuburbLayout
    {
        public const float Half = 180f;
        public const float HubBaseY = 0f;
        public const float HubW = 40f, HubD = 24f;

        public static int Seed { get; private set; }
        public static Pt HubOrigin { get; private set; }     // south-west corner of the hub footprint
        public static Pt TowerPos { get; private set; }
        public static float TowerBaseY { get; private set; }

        public static readonly List<HousePlot> Houses = new List<HousePlot>();
        public static readonly List<PathLine> Paths = new List<PathLine>();
        public static readonly List<FenceSeg> Fences = new List<FenceSeg>();
        public static readonly List<Pt> Lamps = new List<Pt>();

        private struct Hill { public float x, z, radius, height; }
        private struct Pad { public float x, z, ax, az, inner, outer, y; public bool round; }

        private static readonly List<Hill> Hills = new List<Hill>();
        private static readonly List<Pad> Pads = new List<Pad>();
        private static float _ox, _oz;   // noise offsets

        // ------------------------------------------------------------------ height

        private static float Smooth(float e0, float e1, float v)
        {
            float t = Math.Max(0f, Math.Min(1f, (v - e0) / (e1 - e0)));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Terrain before any building pads are levelled.</summary>
        public static float RawHeight(float x, float z)
        {
            float h = 0f;
            foreach (var hill in Hills)
            {
                float dx = x - hill.x, dz = z - hill.z;
                float d2 = (dx * dx + dz * dz) / (hill.radius * hill.radius);
                h += hill.height * (float)Math.Exp(-d2 * 1.7f);
            }
            // gentle rolling
            h += 1.6f * (float)(Math.Sin(x * 0.031 + _ox) * Math.Cos(z * 0.027 + _oz));
            h += 0.8f * (float)(Math.Sin(x * 0.073 + _oz) * Math.Sin(z * 0.061 + _ox));
            // a bowl of hills around the edge keeps everyone inside
            float r = (float)Math.Sqrt(x * x + z * z);
            if (r > 115f) { float e = Math.Min((r - 115f) / 65f, 1.25f); h += e * e * 75f; }
            return h;
        }

        public static float HeightAt(float x, float z)
        {
            float h = RawHeight(x, z);
            foreach (var p in Pads)
            {
                float dx = x - p.x, dz = z - p.z;
                float d = p.round ? (float)Math.Sqrt(dx * dx + dz * dz) / p.ax : Math.Max(Math.Abs(dx) / p.ax, Math.Abs(dz) / p.az);
                float w = 1f - Smooth(p.inner, p.outer, d);
                if (w > 0f) h += (p.y - h) * w;
            }
            return h;
        }

        /// <summary>Ground slope (rise over run) at a point.</summary>
        public static float SlopeAt(float x, float z)
        {
            const float e = 1.5f;
            float dx = (HeightAt(x + e, z) - HeightAt(x - e, z)) / (2f * e);
            float dz = (HeightAt(x, z + e) - HeightAt(x, z - e)) / (2f * e);
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        // -------------------------------------------------------------- generation

        public static void Generate(int seed = 20261201)
        {
            Seed = seed;
            var rng = new Random(seed);
            Houses.Clear(); Paths.Clear(); Fences.Clear(); Lamps.Clear(); Hills.Clear(); Pads.Clear();
            _ox = (float)(rng.NextDouble() * 6.0);
            _oz = (float)(rng.NextDouble() * 6.0);

            // The spawn hub sits near the north edge, its door facing south toward the village.
            HubOrigin = new Pt(-20f + Round(rng.NextDouble() * 10 - 5), 108f);
            var hubCentre = new Pt(HubOrigin.x + HubW * 0.5f, HubOrigin.z + HubD * 0.5f);
            var apron = new Pt(HubOrigin.x + 34f, HubOrigin.z - 4f);

            // The big hill with the water tower, and a few smaller ones.
            Hills.Add(new Hill { x = 0f, z = 0f, radius = 62f, height = 27f });
            int small = 0, guard = 0;
            while (small < 6 && guard++ < 200)
            {
                double ang = rng.NextDouble() * Math.PI * 2.0;
                float rad = 75f + (float)rng.NextDouble() * 50f;
                var p = new Pt((float)Math.Cos(ang) * rad, (float)Math.Sin(ang) * rad);
                if (Pt.Distance(p, hubCentre) < 70f) continue;
                bool close = false;
                foreach (var h in Hills) if (Pt.Distance(new Pt(h.x, h.z), p) < 55f) close = true;
                if (close) continue;
                Hills.Add(new Hill { x = p.x, z = p.z, radius = 32f + (float)rng.NextDouble() * 16f, height = 9f + (float)rng.NextDouble() * 12f });
                small++;
            }

            // Level pads: the tower, the hub and its apron.
            TowerPos = new Pt(0f, 0f);
            TowerBaseY = RawHeight(0f, 0f);
            Pads.Add(new Pad { x = 0f, z = 0f, ax = 1f, az = 1f, inner = 6f, outer = 15f, y = TowerBaseY, round = true });
            Pads.Add(new Pad { x = hubCentre.x, z = hubCentre.z, ax = 26f, az = 20f, inner = 1f, outer = 1.9f, y = HubBaseY });
            Pads.Add(new Pad { x = apron.x, z = apron.z - 6f, ax = 14f, az = 14f, inner = 1f, outer = 2.2f, y = HubBaseY });

            // Houses on the slopes and in the flats, never too close to each other or the hub.
            int attempts = 0;
            while (Houses.Count < 12 && attempts++ < 4000)
            {
                double ang = rng.NextDouble() * Math.PI * 2.0;
                float rad = 34f + (float)rng.NextDouble() * 92f;
                var p = new Pt((float)Math.Cos(ang) * rad, (float)Math.Sin(ang) * rad);
                if (Pt.Distance(p, hubCentre) < 72f) continue;
                if (Pt.Distance(p, apron) < 46f) continue;
                bool close = false;
                foreach (var h in Houses) if (Pt.Distance(h.pos, p) < 34f) close = true;
                if (close) continue;
                if (SlopeRaw(p.x, p.z, 11f) > 0.3f) continue;

                float by = (float)Math.Round(RawHeight(p.x, p.z) * 2f) / 2f;
                // The front faces downhill if there is a slope, otherwise toward the middle of the world.
                float gx = RawHeight(p.x + 3f, p.z) - RawHeight(p.x - 3f, p.z);
                float gz = RawHeight(p.x, p.z + 3f) - RawHeight(p.x, p.z - 3f);
                float fx, fz;
                if (Math.Abs(gx) + Math.Abs(gz) > 0.5f) { fx = -gx; fz = -gz; } else { fx = -p.x; fz = -p.z; }
                float yaw = (float)(Math.Atan2(fx, fz) * 180.0 / Math.PI) + (float)(rng.NextDouble() * 40.0 - 20.0);

                var plot = new HousePlot { pos = p, yaw = yaw, baseY = by, fenced = rng.NextDouble() < 0.7, variant = rng.Next(3) };
                Houses.Add(plot);
                Pads.Add(new Pad { x = p.x, z = p.z, ax = 1f, az = 1f, inner = 12f, outer = 24f, y = by, round = true });
            }

            BuildPaths(rng, apron);
            BuildFences();
        }

        private static float Round(double v) => (float)Math.Round(v);

        private static float SlopeRaw(float x, float z, float r)
        {
            float a = RawHeight(x + r, z), b = RawHeight(x - r, z), c = RawHeight(x, z + r), d = RawHeight(x, z - r);
            return (float)Math.Sqrt((a - b) * (a - b) + (c - d) * (c - d)) / (2f * r);
        }

        // -------------------------------------------------------------------- paths

        private static void BuildPaths(Random rng, Pt apron)
        {
            // Main path: from the airlock apron down the valley, then spiralling up the big hill to the water tower.
            var main = new PathLine { width = 2.6f };
            var from = apron;
            double startAng = Math.Atan2(apron.z, apron.x);
            const float startR = 56f;
            var spiralStart = new Pt((float)Math.Cos(startAng) * startR, (float)Math.Sin(startAng) * startR);

            const int lead = 22;
            for (int i = 0; i <= lead; i++)
            {
                float t = i / (float)lead;
                float wob = (float)Math.Sin(t * 5.5 + _ox) * 9f * (float)Math.Sin(t * Math.PI);
                var p = new Pt(from.x + (spiralStart.x - from.x) * t + wob, from.z + (spiralStart.z - from.z) * t);
                main.points.Add(p);
            }
            const int turns = 46;
            for (int i = 1; i <= turns; i++)
            {
                float t = i / (float)turns;
                double ang = startAng - t * 4.1;   // about 235 degrees round the hill
                float r = startR + (6f - startR) * t;
                main.points.Add(new Pt((float)Math.Cos(ang) * r, (float)Math.Sin(ang) * r));
            }
            Paths.Add(main);

            // Street lamps along the lower part of the path.
            for (int i = 2; i < lead; i += 3)
            {
                var a = main.points[i]; var b = main.points[i + 1];
                var dir = b - a; float len = Math.Max(0.001f, dir.Length);
                Lamps.Add(new Pt(a.x - dir.z / len * 2.6f, a.z + dir.x / len * 2.6f));
            }

            // A short spur from each house door to the nearest point on the main path.
            foreach (var h in Houses)
            {
                var door = h.ToWorld(-6f, 7.5f);
                int best = 0; float bestD = float.MaxValue;
                for (int i = 0; i < main.points.Count; i++)
                {
                    float d = Pt.Distance(door, main.points[i]);
                    if (d < bestD) { bestD = d; best = i; }
                }
                var spur = new PathLine { width = 1.6f };
                var target = main.points[best];
                var mid = new Pt((door.x + target.x) * 0.5f + (float)(rng.NextDouble() * 10 - 5), (door.z + target.z) * 0.5f + (float)(rng.NextDouble() * 10 - 5));
                const int n = 10;
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n;
                    float u = 1f - t;
                    spur.points.Add(new Pt(u * u * door.x + 2 * u * t * mid.x + t * t * target.x, u * u * door.z + 2 * u * t * mid.z + t * t * target.z));
                }
                Paths.Add(spur);
            }
        }

        // -------------------------------------------------------------------- fences

        private static void BuildFences()
        {
            foreach (var h in Houses)
            {
                if (!h.fenced) continue;
                // A picket fence across the front yard with a gap where the path comes in, and two sides back to the house.
                const float front = 12f, left = -13f, right = 11f, back = 3f, door = -6f, gap = 1.6f;
                Fences.Add(new FenceSeg(h.ToWorld(left, front), h.ToWorld(door - gap, front)));
                Fences.Add(new FenceSeg(h.ToWorld(door + gap, front), h.ToWorld(right, front)));
                Fences.Add(new FenceSeg(h.ToWorld(left, front), h.ToWorld(left, back)));
                Fences.Add(new FenceSeg(h.ToWorld(right, front), h.ToWorld(right, back)));
            }
        }
    }
}
