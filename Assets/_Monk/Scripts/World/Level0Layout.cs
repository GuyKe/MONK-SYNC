using System;
using System.Collections.Generic;

namespace Monk.World
{
    /// <summary>
    /// Level 0 as data: a vast yellow-wallpapered maze of rooms of all shapes, split up by recursive partitioning. Rooms
    /// join through gaps of many widths (every room is reachable), some hold pillars or free-standing partitions, and
    /// pairs of far-apart doorways are secretly linked so that walking in a straight line puts you somewhere else.
    /// Coordinates are local metres, 0..Size.
    /// </summary>
    public static class Level0Layout
    {
        public const float Size = 480f;
        public const float Height = 3.0f;
        public const float Thick = 0.25f;
        public const int ChunkSize = 48;

        public struct Rect { public float x0, z0, x1, z1; public float W => x1 - x0; public float H => z1 - z0; }
        public struct Wall { public float x0, z0, x1, z1; public bool AlongX => z0 == z1; }
        public struct Opening { public float x, z, width; public bool alongX; }
        public struct Portal { public float ax, az, bx, bz; public bool alongX; public float halfWidth; }
        public struct Spot { public float x, z, yaw; public int kind; }

        public static readonly List<Rect> Rooms = new List<Rect>();
        public static readonly List<Wall> Walls = new List<Wall>();
        public static readonly List<Opening> Openings = new List<Opening>();
        public static readonly List<Opening> Seams = new List<Opening>();     // the way out: wall you can walk through
        public static readonly List<Spot> Pillars = new List<Spot>();
        public static readonly List<Portal> Portals = new List<Portal>();
        public static readonly List<Spot> Items = new List<Spot>();          // kind 0 water, 1 food
        public static readonly List<Spot> Spawns = new List<Spot>();
        public static readonly List<Spot> Monsters = new List<Spot>();         // kind 0 = Bacteria, 1 = Crawler
        public static Rect Shop;                                                // the gun shop, a sealed room with three glass doors
        public static readonly List<Opening> ShopDoors = new List<Opening>();
        public static byte[] Blocked;                                         // 1 m cells, 1 = wall or pillar
        public const int Grid = (int)Size;

        private struct Pair { public float lo, hi; }

        private static List<Rect> Split(Rect r, Random rng)
        {
            const float min = 13f;
            bool canX = r.W >= 2 * min, canZ = r.H >= 2 * min;
            if ((!canX && !canZ) || (r.W < 34f && r.H < 34f && rng.NextDouble() < 0.55))
            {
                Rooms.Add(r);
                return new List<Rect> { r };
            }
            bool splitX = canX && (!canZ || r.W > r.H * (0.8 + 0.4 * rng.NextDouble()));
            Rect a = r, b = r;
            float pos;
            if (splitX) { pos = r.x0 + min + (float)rng.NextDouble() * (r.W - 2 * min); a.x1 = pos; b.x0 = pos; }
            else { pos = r.z0 + min + (float)rng.NextDouble() * (r.H - 2 * min); a.z1 = pos; b.z0 = pos; }
            var la = Split(a, rng);
            var lb = Split(b, rng);

            // Rooms on either side that touch along the new wall, and how far they overlap.
            var pairs = new List<Pair>();
            foreach (var p in la)
                foreach (var q in lb)
                {
                    float lo, hi;
                    if (splitX) { if (p.x1 != pos || q.x0 != pos) continue; lo = Math.Max(p.z0, q.z0); hi = Math.Min(p.z1, q.z1); }
                    else { if (p.z1 != pos || q.z0 != pos) continue; lo = Math.Max(p.x0, q.x0); hi = Math.Min(p.x1, q.x1); }
                    if (hi - lo >= 4.5f) pairs.Add(new Pair { lo = lo, hi = hi });
                }
            for (int i = pairs.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var t = pairs[i]; pairs[i] = pairs[j]; pairs[j] = t; }
            float[] widths = { 3f, 3f, 4f, 6f, 10f, 16f };
            var cuts = new List<(float c, float w)>();
            for (int i = 0; i < pairs.Count && cuts.Count < 3; i++)
            {
                if (i > 0 && rng.NextDouble() < 0.45) continue;
                float w = Math.Min(widths[rng.Next(widths.Length)], pairs[i].hi - pairs[i].lo - 1.2f);
                if (w < 2.5f) w = Math.Min(2.5f, pairs[i].hi - pairs[i].lo - 0.6f);
                float c = pairs[i].lo + w * 0.5f + 0.6f + (float)rng.NextDouble() * Math.Max(0f, pairs[i].hi - pairs[i].lo - w - 1.2f);
                bool clash = false;
                foreach (var o in cuts) if (Math.Abs(o.c - c) < (o.w + w) * 0.5f + 1f) clash = true;
                if (!clash) cuts.Add((c, w));
            }
            cuts.Sort((p, q) => p.c.CompareTo(q.c));
            float start = splitX ? r.z0 : r.x0, end = splitX ? r.z1 : r.x1, cur = start;
            foreach (var cut in cuts)
            {
                AddWall(splitX, pos, cur, cut.c - cut.w * 0.5f);
                cur = cut.c + cut.w * 0.5f;
                Openings.Add(splitX ? new Opening { x = pos, z = cut.c, width = cut.w, alongX = false } : new Opening { x = cut.c, z = pos, width = cut.w, alongX = true });
            }
            AddWall(splitX, pos, cur, end);

            var all = new List<Rect>(la);
            all.AddRange(lb);
            return all;
        }

        private static void AddWall(bool runsAlongZ, float fixedC, float from, float to)
        {
            if (to - from < 0.05f) return;
            Walls.Add(runsAlongZ ? new Wall { x0 = fixedC, x1 = fixedC, z0 = from, z1 = to } : new Wall { z0 = fixedC, z1 = fixedC, x0 = from, x1 = to });
        }

        private static void Mark(float cx0, float cz0, float cx1, float cz1)
        {
            int x0 = Math.Max(0, (int)Math.Floor(cx0)), x1 = Math.Min(Grid - 1, (int)Math.Floor(cx1));
            int z0 = Math.Max(0, (int)Math.Floor(cz0)), z1 = Math.Min(Grid - 1, (int)Math.Floor(cz1));
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) Blocked[z * Grid + x] = 1;
        }

        public static bool IsFree(float x, float z)
        {
            int ix = (int)x, iz = (int)z;
            return ix >= 0 && iz >= 0 && ix < Grid && iz < Grid && Blocked[iz * Grid + ix] == 0;
        }

        public static void Generate(int seed)
        {
            var rng = new Random(seed * 13 + 0);
            Rooms.Clear(); Walls.Clear(); Openings.Clear(); Seams.Clear(); Pillars.Clear(); Portals.Clear();
            Items.Clear(); Spawns.Clear(); Monsters.Clear(); ShopDoors.Clear();

            // Outer walls.
            AddWall(true, 0f, 0f, Size); AddWall(true, Size, 0f, Size); AddWall(false, 0f, 0f, Size); AddWall(false, Size, 0f, Size);
            Split(new Rect { x0 = 0, z0 = 0, x1 = Size, z1 = Size }, rng);

            // The gun shop goes in a big room near the middle: a sealed box with three glass doors.
            int shopRoom = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < Rooms.Count; i++)
            {
                var r = Rooms[i];
                if (r.W < 24f || r.H < 20f) continue;
                float dx = (r.x0 + r.x1) * 0.5f - Size * 0.5f, dz = (r.z0 + r.z1) * 0.5f - Size * 0.5f;
                if (dx * dx + dz * dz < bestD) { bestD = dx * dx + dz * dz; shopRoom = i; }
            }
            if (shopRoom < 0) throw new InvalidOperationException("no room big enough for the gun shop");
            {
                var r = Rooms[shopRoom];
                float cx = (r.x0 + r.x1) * 0.5f, cz = (r.z0 + r.z1) * 0.5f;
                Shop = new Rect { x0 = cx - 8f, x1 = cx + 8f, z0 = cz - 5.5f, z1 = cz + 5.5f };
                const float dw = 2.8f;
                // south wall, west wall and east wall each have a glass door in the middle; the north wall is solid.
                AddWall(false, Shop.z0, Shop.x0, cx - dw * 0.5f); AddWall(false, Shop.z0, cx + dw * 0.5f, Shop.x1);
                AddWall(true, Shop.x0, Shop.z0, cz - dw * 0.5f); AddWall(true, Shop.x0, cz + dw * 0.5f, Shop.z1);
                AddWall(true, Shop.x1, Shop.z0, cz - dw * 0.5f); AddWall(true, Shop.x1, cz + dw * 0.5f, Shop.z1);
                AddWall(false, Shop.z1, Shop.x0, Shop.x1);
                ShopDoors.Add(new Opening { x = cx, z = Shop.z0, width = dw, alongX = true });
                ShopDoors.Add(new Opening { x = Shop.x0, z = cz, width = dw, alongX = false });
                ShopDoors.Add(new Opening { x = Shop.x1, z = cz, width = dw, alongX = false });
            }

            // Pillars and free-standing partitions inside the bigger rooms (not the shop's).
            for (int ri = 0; ri < Rooms.Count; ri++)
            {
                var r = Rooms[ri];
                if (ri == shopRoom || r.W < 22f || r.H < 22f) continue;
                double roll = rng.NextDouble();
                if (roll < 0.35)
                {
                    for (float px = r.x0 + 6f; px < r.x1 - 5f; px += 7f)
                        for (float pz = r.z0 + 6f; pz < r.z1 - 5f; pz += 7f)
                            Pillars.Add(new Spot { x = px, z = pz });
                }
                else if (roll < 0.7)
                {
                    bool along = rng.Next(2) == 0;
                    float len = 5f + (float)rng.NextDouble() * 5f;
                    if (along)
                    {
                        float z = r.z0 + 5f + (float)rng.NextDouble() * (r.H - 10f), x = r.x0 + 5f + (float)rng.NextDouble() * Math.Max(0.1f, r.W - 10f - len);
                        Walls.Add(new Wall { x0 = x, x1 = x + len, z0 = z, z1 = z });
                    }
                    else
                    {
                        float x = r.x0 + 5f + (float)rng.NextDouble() * (r.W - 10f), z = r.z0 + 5f + (float)rng.NextDouble() * Math.Max(0.1f, r.H - 10f - len);
                        Walls.Add(new Wall { x0 = x, x1 = x, z0 = z, z1 = z + len });
                    }
                }
            }

            // Walkability grid.
            Blocked = new byte[Grid * Grid];
            foreach (var w in Walls) Mark(w.x0 - Thick * 0.5f - 0.35f, w.z0 - Thick * 0.5f - 0.35f, w.x1 + Thick * 0.5f + 0.35f, w.z1 + Thick * 0.5f + 0.35f);
            foreach (var p in Pillars) Mark(p.x - 0.8f, p.z - 0.8f, p.x + 0.8f, p.z + 0.8f);

            // Which cells can be reached from the middle?
            var reach = new bool[Grid * Grid];
            var start = FindFree(Size * 0.5f, Size * 0.5f);
            var queue = new Queue<int>();
            queue.Enqueue(start); reach[start] = true;
            while (queue.Count > 0)
            {
                int c = queue.Dequeue(), cx = c % Grid, cz = c / Grid;
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + (d == 0 ? 1 : d == 1 ? -1 : 0), nz = cz + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (nx < 0 || nz < 0 || nx >= Grid || nz >= Grid) continue;
                    int n = nz * Grid + nx;
                    if (reach[n] || Blocked[n] != 0) continue;
                    reach[n] = true; queue.Enqueue(n);
                }
            }
            Reachable = reach;

            var order = new List<Rect>(Rooms);
            for (int i = order.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var t = order[i]; order[i] = order[j]; order[j] = t; }

            // You start in the shop, a few metres in from the south door, facing the counter.
            Spawns.Add(new Spot { x = (Shop.x0 + Shop.x1) * 0.5f, z = Shop.z0 + 2.5f, yaw = 0f });

            // Scarce supplies, mostly water.
            foreach (var r in order)
            {
                if (Items.Count >= 40) break;
                float x = r.x0 + 1.6f, z = r.z0 + 1.6f;
                if (Ok(x, z)) Items.Add(new Spot { x = x, z = z, kind = rng.NextDouble() < 0.7 ? 0 : 1 });
            }

            // Monsters wait in the rooms around the shop: Bacteria and Crawlers.
            float sx = (Shop.x0 + Shop.x1) * 0.5f, sz = (Shop.z0 + Shop.z1) * 0.5f;
            foreach (var r in order)
            {
                if (Monsters.Count >= 10) break;
                float x = (r.x0 + r.x1) * 0.5f, z = (r.z0 + r.z1) * 0.5f;
                float dx = x - sx, dz = z - sz, dd = dx * dx + dz * dz;
                if (Ok(x, z) && dd > 28f * 28f && dd < 110f * 110f) Monsters.Add(new Spot { x = x, z = z, kind = Monsters.Count % 5 == 4 || Monsters.Count % 5 == 2 ? 1 : 0 });
            }

            // Secret links between far-apart doorways of the same kind: the topology of the level is not what it seems.
            var cand = new List<Opening>();
            foreach (var o in Openings) if (o.width >= 3f && Ok(o.x, o.z)) cand.Add(o);
            for (int i = cand.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var t = cand[i]; cand[i] = cand[j]; cand[j] = t; }
            var used = new bool[cand.Count];
            for (int i = 0; i < cand.Count && Portals.Count < 14; i++)
            {
                if (used[i]) continue;
                for (int j = i + 1; j < cand.Count; j++)
                {
                    if (used[j] || cand[j].alongX != cand[i].alongX) continue;
                    float dx = cand[j].x - cand[i].x, dz = cand[j].z - cand[i].z;
                    if (dx * dx + dz * dz < 80f * 80f) continue;
                    used[i] = used[j] = true;
                    Portals.Add(new Portal { ax = cand[i].x, az = cand[i].z, bx = cand[j].x, bz = cand[j].z, alongX = cand[i].alongX, halfWidth = Math.Min(cand[i].width, cand[j].width) * 0.5f - 0.2f });
                    break;
                }
            }
        }

        public static bool[] Reachable;

        public static bool Ok(float x, float z)
        {
            int ix = (int)x, iz = (int)z;
            return ix >= 0 && iz >= 0 && ix < Grid && iz < Grid && Blocked[iz * Grid + ix] == 0 && Reachable[iz * Grid + ix];
        }

        private static int FindFree(float x, float z)
        {
            for (int r = 0; r < 60; r++)
                for (int dz = -r; dz <= r; dz++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int ix = (int)x + dx, iz = (int)z + dz;
                        if (ix >= 0 && iz >= 0 && ix < Grid && iz < Grid && Blocked[iz * Grid + ix] == 0) return iz * Grid + ix;
                    }
            return 0;
        }

        public static float ReachableFraction()
        {
            int free = 0, reach = 0;
            for (int i = 0; i < Blocked.Length; i++) { if (Blocked[i] == 0) { free++; if (Reachable[i]) reach++; } }
            return free == 0 ? 0f : reach / (float)free;
        }
    }
}
