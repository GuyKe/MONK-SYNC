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
        public float sink;           // metres the whole house has sunk into its pad (a deliberate 'bug')
        public float tiltX, tiltZ;   // degrees
        public bool floating;        // hangs upside down in the sky instead

        /// <summary>Local (x right, z toward the front) to world, ignoring height.</summary>
        public Pt ToWorld(float lx, float lz)
        {
            double a = yaw * Math.PI / 180.0;
            float s = (float)Math.Sin(a), c = (float)Math.Cos(a);
            return new Pt(pos.x + lx * c + lz * s, pos.z - lx * s + lz * c);
        }
    }

    public struct WaterTowerPlot { public Pt pos; public float baseY; public float scale; public float sink, tiltX, tiltZ; public bool floating; }

    public struct SpawnSpot { public Pt pos; public float yaw; public float lift; }

    public sealed class PathLine
    {
        public readonly List<Pt> points = new List<Pt>();
        public float width = 2.2f;
    }

    public struct FenceSeg { public Pt a, b; public FenceSeg(Pt a, Pt b) { this.a = a; this.b = b; } }

    /// <summary>
    /// The liminal suburb as data: rolling pastel hills, a water tower on top of every big hill, cream houses dotted
    /// over the slopes, dirt paths, picket fences, and spawn spots along the entrance path. Everything comes from a seed.
    /// World units are metres; the world spans -Half..Half on x and z.
    /// </summary>
    public static class SuburbLayout
    {
        public const float Half = 300f;
        public const int HouseCount = 40;

        public static int Seed { get; private set; }
        /// <summary>The house you start in. Nothing hostile can enter it, and its roof hides a way out.</summary>
        public static int SafeHouse { get; private set; }

        public static readonly List<HousePlot> Houses = new List<HousePlot>();
        public static readonly List<WaterTowerPlot> Towers = new List<WaterTowerPlot>();
        public static readonly List<SpawnSpot> Spawns = new List<SpawnSpot>();
        public static readonly List<PathLine> Paths = new List<PathLine>();
        public static readonly List<FenceSeg> Fences = new List<FenceSeg>();
        public static readonly List<Pt> Lamps = new List<Pt>();

        private struct Hill { public float x, z, radius, height; }
        private struct Pad { public float x, z, inner, outer, y; }

        private static readonly List<Hill> Hills = new List<Hill>();
        private static readonly List<Pad> Pads = new List<Pad>();
        private static readonly List<Pt> RoadPoints = new List<Pt>();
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
            // a bowl of hills around the edge keeps everyone in
            float r = (float)Math.Sqrt(x * x + z * z);
            const float bowl = Half - 70f;
            if (r > bowl) { float e = Math.Min((r - bowl) / 65f, 1.25f); h += e * e * 75f; }
            return h;
        }

        public static float HeightAt(float x, float z)
        {
            float h = RawHeight(x, z);
            foreach (var p in Pads)
            {
                float dx = x - p.x, dz = z - p.z;
                float d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d >= p.outer) continue;
                float w = 1f - Smooth(p.inner, p.outer, d);
                h += (p.y - h) * w;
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

        private static float SlopeRaw(float x, float z, float r)
        {
            float a = RawHeight(x + r, z), b = RawHeight(x - r, z), c = RawHeight(x, z + r), d = RawHeight(x, z - r);
            return (float)Math.Sqrt((a - b) * (a - b) + (c - d) * (c - d)) / (2f * r);
        }

        // -------------------------------------------------------------- generation

        public static void Generate(int seed = 20261201)
        {
            Seed = seed;
            var rng = new Random(seed);
            Houses.Clear(); Towers.Clear(); Spawns.Clear(); Paths.Clear(); Fences.Clear(); Lamps.Clear();
            Hills.Clear(); Pads.Clear(); RoadPoints.Clear();
            _ox = (float)(rng.NextDouble() * 6.0);
            _oz = (float)(rng.NextDouble() * 6.0);

            // The big hill in the middle, and many smaller ones scattered about.
            Hills.Add(new Hill { x = 0f, z = 0f, radius = 66f, height = 28f });
            int guard = 0;
            while (Hills.Count < 13 && guard++ < 1500)
            {
                double ang = rng.NextDouble() * Math.PI * 2.0;
                float rad = 100f + (float)rng.NextDouble() * (Half - 140f);
                var p = new Pt((float)Math.Cos(ang) * rad, (float)Math.Sin(ang) * rad);
                bool close = false;
                foreach (var h in Hills) if (Pt.Distance(new Pt(h.x, h.z), p) < 78f) close = true;
                if (close) continue;
                Hills.Add(new Hill { x = p.x, z = p.z, radius = 34f + (float)rng.NextDouble() * 18f, height = 9f + (float)rng.NextDouble() * 14f });
            }

            // A water tower on top of the big hill and on the tallest of the others.
            var order = new List<int>();
            for (int i = 1; i < Hills.Count; i++) if (Hills[i].height >= 12f) order.Add(i);
            order.Sort((a, b) => Hills[b].height.CompareTo(Hills[a].height));
            var towerHills = new List<int> { 0 };
            for (int i = 0; i < order.Count && towerHills.Count < 6; i++) towerHills.Add(order[i]);
            foreach (int hi in towerHills)
            {
                var hill = Hills[hi];
                float by = RawHeight(hill.x, hill.z);
                Towers.Add(new WaterTowerPlot { pos = new Pt(hill.x, hill.z), baseY = by, scale = hi == 0 ? 1.15f : 0.85f + (float)rng.NextDouble() * 0.3f });
                Pads.Add(new Pad { x = hill.x, z = hill.z, inner = 6f, outer = 15f, y = by });
            }

            BuildRoads(rng, towerHills);

            // Houses on the slopes and in the flats, never too close to each other, a road or a tower.
            int attempts = 0;
            while (Houses.Count < HouseCount && attempts++ < 20000)
            {
                double ang = rng.NextDouble() * Math.PI * 2.0;
                float rad = 34f + (float)rng.NextDouble() * (Half - 80f);
                var p = new Pt((float)Math.Cos(ang) * rad, (float)Math.Sin(ang) * rad);
                bool tooClose = false;
                foreach (var t in Towers) if (Pt.Distance(t.pos, p) < 44f) tooClose = true;
                foreach (var h in Houses) if (Pt.Distance(h.pos, p) < 34f) tooClose = true;
                if (tooClose) continue;
                float road = float.MaxValue;
                foreach (var rp in RoadPoints) road = Math.Min(road, Pt.Distance(rp, p));
                if (road < 15f || road > 85f) continue;
                if (SlopeRaw(p.x, p.z, 11f) > 0.3f) continue;

                float by = (float)Math.Round(RawHeight(p.x, p.z) * 2f) / 2f;
                // The front faces downhill if there is a slope, otherwise toward the nearest road.
                float gx = RawHeight(p.x + 3f, p.z) - RawHeight(p.x - 3f, p.z);
                float gz = RawHeight(p.x, p.z + 3f) - RawHeight(p.x, p.z - 3f);
                float fx, fz;
                if (Math.Abs(gx) + Math.Abs(gz) > 0.5f) { fx = -gx; fz = -gz; }
                else
                {
                    var near = Nearest(p);
                    fx = near.x - p.x; fz = near.z - p.z;
                }
                float yaw = (float)(Math.Atan2(fx, fz) * 180.0 / Math.PI) + (float)(rng.NextDouble() * 40.0 - 20.0);

                Houses.Add(new HousePlot { pos = p, yaw = yaw, baseY = by, fenced = rng.NextDouble() < 0.7, variant = rng.Next(3) });
                Pads.Add(new Pad { x = p.x, z = p.z, inner = 12f, outer = 24f, y = by });
            }

            ChooseSafeHouse();
            AssignGlitches(rng);
            BuildSpurs(rng);
            BuildFences();
        }

        /// <summary>
        /// On purpose, the world is slightly broken: a few houses and towers have sunk into the ground and tilted, and one
        /// of each hangs upside down in the sky. It is all visual; the hills and paths are still fine to walk on.
        /// </summary>
        private static void ChooseSafeHouse()
        {
            var anchor = Paths[0].points[Math.Min(8, Paths[0].points.Count - 1)];
            float best = float.MaxValue;
            for (int i = 0; i < Houses.Count; i++)
            {
                float d = Pt.Distance(Houses[i].pos, anchor);
                if (d < best) { best = d; SafeHouse = i; }
            }
            var h = Houses[SafeHouse];
            h.fenced = false;
            Houses[SafeHouse] = h;
            Spawns.Clear();
            // In the living room, facing the front of the house.
            Spawns.Add(new SpawnSpot { pos = h.ToWorld(0.3f, 0.8f), yaw = h.yaw, lift = 0.25f });
        }

        private static void AssignGlitches(Random rng)
        {
            var picked = new List<int>();
            int guardN = 0;
            while (picked.Count < 6 && guardN++ < 200)
            {
                int i = rng.Next(Houses.Count);
                if (i != SafeHouse && !picked.Contains(i)) picked.Add(i);
            }
            for (int k = 0; k < picked.Count; k++)
            {
                var h = Houses[picked[k]];
                if (k < 4)
                {
                    h.sink = 2.4f + (float)rng.NextDouble() * 2.2f;
                    h.tiltX = (float)(rng.NextDouble() * 16 - 8);
                    h.tiltZ = (float)(rng.NextDouble() * 16 - 8);
                }
                else if (k == 4) h.floating = true;
                else { h.sink = 1.2f; h.tiltX = 24f; h.tiltZ = -9f; }   // keeling over
                Houses[picked[k]] = h;
            }
            for (int i = 2; i < Towers.Count; i++)
            {
                var t = Towers[i];
                if (i == 3) t.floating = true;
                else if (i % 2 == 0)
                {
                    t.sink = 6f + (float)rng.NextDouble() * 5f;
                    t.tiltX = (float)(rng.NextDouble() * 20 - 10);
                    t.tiltZ = (float)(rng.NextDouble() * 20 - 10);
                }
                Towers[i] = t;
            }
        }

        private static Pt Nearest(Pt p)
        {
            Pt best = RoadPoints[0]; float bestD = float.MaxValue;
            foreach (var rp in RoadPoints)
            {
                float d = Pt.Distance(rp, p);
                if (d < bestD) { bestD = d; best = rp; }
            }
            return best;
        }

        // -------------------------------------------------------------------- roads

        private static PathLine Spiral(double startAng, float startR, float endR, double sweep, int n, float width)
        {
            var line = new PathLine { width = width };
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                double ang = startAng - t * sweep;
                float r = startR + (endR - startR) * t;
                line.points.Add(new Pt((float)Math.Cos(ang) * r, (float)Math.Sin(ang) * r));
            }
            return line;
        }

        private static PathLine Connector(Random rng, Pt a, Pt b, float width, float wobble)
        {
            var line = new PathLine { width = width };
            var d = b - a;
            float len = Math.Max(0.001f, d.Length);
            var perp = new Pt(-d.z / len, d.x / len);
            float phase = (float)(rng.NextDouble() * 6.0);
            int n = Math.Max(6, (int)(len / 5f));
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                float w = (float)Math.Sin(t * 5.5 + phase) * wobble * (float)Math.Sin(t * Math.PI);
                var p = a + d * t + perp * w;
                line.points.Add(p);
            }
            return line;
        }

        private static void BuildRoads(Random rng, List<int> towerHills)
        {
            // Main road: in from the edge of the world, then spiralling up the big hill to its water tower.
            double startAng = rng.NextDouble() * Math.PI * 2.0;
            var edge = new Pt((float)Math.Cos(startAng) * (Half - 90f), (float)Math.Sin(startAng) * (Half - 90f));
            var hillFoot = new Pt((float)Math.Cos(startAng) * 62f, (float)Math.Sin(startAng) * 62f);

            var main = Connector(rng, edge, hillFoot, 2.6f, 12f);
            var spiral = Spiral(startAng, 62f, 6f, 4.1, 46, 2.6f);
            for (int i = 1; i < spiral.points.Count; i++) main.points.Add(spiral.points[i]);
            Paths.Add(main);
            int lead = main.points.Count - spiral.points.Count + 1;
            RoadPoints.AddRange(main.points);

            // Street lamps along the road in.
            for (int i = 3; i < lead - 1; i += 4)
            {
                var a = main.points[i]; var b = main.points[i + 1];
                var dir = b - a; float len = Math.Max(0.001f, dir.Length);
                Lamps.Add(new Pt(a.x - dir.z / len * 2.8f, a.z + dir.x / len * 2.8f));
            }

            // Each other tower gets its own path up its hill, joined to the road.
            for (int t = 1; t < towerHills.Count; t++)
            {
                var hill = Hills[towerHills[t]];
                var centre = new Pt(hill.x, hill.z);
                double ang = Math.Atan2(-hill.z, -hill.x);              // the side facing the middle of the world
                float footR = hill.radius * 0.85f;
                var foot = new Pt(centre.x + (float)Math.Cos(ang) * footR, centre.z + (float)Math.Sin(ang) * footR);

                Pt join = main.points[0]; float bestD = float.MaxValue;
                for (int i = 0; i < lead; i++)
                {
                    float d = Pt.Distance(main.points[i], foot);
                    if (d < bestD) { bestD = d; join = main.points[i]; }
                }
                var link = Connector(rng, join, foot, 2.2f, 8f);
                Paths.Add(link);
                RoadPoints.AddRange(link.points);

                var up = Spiral(ang, footR, 5f, 5.2, 34, 2.2f);
                for (int i = 0; i < up.points.Count; i++) up.points[i] = new Pt(up.points[i].x + centre.x, up.points[i].z + centre.z);
                Paths.Add(up);
                RoadPoints.AddRange(up.points);
            }
        }

        private static void BuildSpurs(Random rng)
        {
            foreach (var h in Houses)
            {
                var door = h.ToWorld(-6f, 7.5f);
                var target = Nearest(door);
                var mid = new Pt((door.x + target.x) * 0.5f + (float)(rng.NextDouble() * 10 - 5), (door.z + target.z) * 0.5f + (float)(rng.NextDouble() * 10 - 5));
                var spur = new PathLine { width = 1.6f };
                const int n = 10;
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n, u = 1f - t;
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
