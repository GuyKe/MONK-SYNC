using System;
using System.Collections.Generic;

namespace Monk.World
{
    public enum Cell : byte { Solid = 0, Open = 1, Window = 2, Vent = 3 }

    /// <summary>
    /// A cell grid for a zone: the Research Base (rooms and corridors from recursive partitioning, with window cells to smash
    /// through and vents for tight escapes) or the Deep Mines (random-walk tunnels and caverns). Pure data, so it is testable.
    /// </summary>
    public sealed class GridMap
    {
        public int W, H;
        public Cell[] Cells;
        public readonly List<(int x0, int z0, int x1, int z1)> Rooms = new List<(int, int, int, int)>();   // inclusive
        public (int x, int z) Intake, Exit, Vault;      // base: where the chute lands, the main exit, the keycard room
        public bool[] Reachable;

        public Cell Get(int x, int z) => x < 0 || z < 0 || x >= W || z >= H ? Cell.Solid : Cells[z * W + x];
        public bool IsOpen(int x, int z) => Get(x, z) == Cell.Open;
        public bool IsGeometryOpen(int x, int z) => Get(x, z) != Cell.Solid;
        private void Set(int x, int z, Cell c) { if (x > 0 && z > 0 && x < W - 1 && z < H - 1) Cells[z * W + x] = c; }

        public byte[] NavBlocked()
        {
            var b = new byte[W * H];
            for (int i = 0; i < b.Length; i++) b[i] = Cells[i] == Cell.Open ? (byte)0 : (byte)1;
            return b;
        }

        // ---------------------------------------------------------------- research base

        public static GridMap Facility(int seed, int w, int h)
        {
            var rng = new Random(seed * 31 + 7);
            var g = new GridMap { W = w, H = h, Cells = new Cell[w * h] };
            var leaves = new List<(int x0, int z0, int x1, int z1)>();
            var links = new List<((int, int), (int, int))>();
            Split(g, rng, 1, 1, w - 2, h - 2, leaves, links);
            foreach (var l in leaves) g.Rooms.Add(l);
            foreach (var (a, b) in links) Corridor(g, a, b, rng);

            // Special rooms: the intake (chute landing) near the middle, the exit in a corner, the keycard vault in the far corner.
            g.Intake = Nearest(g, w / 2, h / 2);
            g.Exit = Nearest(g, 4, 4);
            g.Vault = Nearest(g, w - 5, h - 5);

            // Windows and vents: bore short tunnels through the walls between rooms. A thin wall (1-2 cells) becomes a glass
            // window you smash through; a thicker one (3-5 cells) becomes a low vent duct.
            foreach (var r in g.Rooms)
                for (int side = 0; side < 4; side++)
                {
                    if (rng.NextDouble() > 0.6) continue;
                    int dx = side == 0 ? 1 : side == 1 ? -1 : 0, dz = side == 2 ? 1 : side == 3 ? -1 : 0;
                    int px = dx != 0 ? 0 : -dz, pz = dx != 0 ? 0 : 0;
                    int sx, sz;
                    if (dx != 0) { sx = dx > 0 ? r.x1 : r.x0; sz = r.z0 + 1 + rng.Next(Math.Max(1, r.z1 - r.z0 - 1)); }
                    else { sz = dz > 0 ? r.z1 : r.z0; sx = r.x0 + 1 + rng.Next(Math.Max(1, r.x1 - r.x0 - 1)); }
                    int k = 0;
                    while (k < 6 && g.Get(sx + dx * (k + 1), sz + dz * (k + 1)) == Cell.Solid) k++;
                    if (k < 1 || k > 5 || !g.IsOpen(sx + dx * (k + 1), sz + dz * (k + 1))) continue;
                    bool thin = true;
                    for (int i = 1; i <= k; i++)
                    {
                        int tx = sx + dx * i, tz = sz + dz * i;
                        int ax = dx != 0 ? 0 : 1, az = dx != 0 ? 1 : 0;
                        if (g.Get(tx + ax, tz + az) != Cell.Solid || g.Get(tx - ax, tz - az) != Cell.Solid) thin = false;
                        if (tx <= 1 || tz <= 1 || tx >= g.W - 2 || tz >= g.H - 2) thin = false;
                    }
                    if (!thin) continue;
                    for (int i = 1; i <= k; i++) g.Cells[(sz + dz * i) * w + (sx + dx * i)] = k <= 2 ? Cell.Window : Cell.Vent;
                }
            g.ComputeReach(g.Intake.x, g.Intake.z);
            return g;
        }

        private static void Split(GridMap g, Random rng, int x0, int z0, int x1, int z1, List<(int, int, int, int)> leaves, List<((int, int), (int, int))> links)
        {
            int w = x1 - x0 + 1, h = z1 - z0 + 1;
            const int min = 8;
            if ((w < min * 2 && h < min * 2) || (w < 20 && h < 20 && rng.NextDouble() < 0.35))
            {
                int rw = Math.Max(5, w - 2 - rng.Next(3)), rh = Math.Max(5, h - 2 - rng.Next(3));
                int rx = x0 + 1 + rng.Next(Math.Max(1, w - rw - 1)), rz = z0 + 1 + rng.Next(Math.Max(1, h - rh - 1));
                for (int z = rz; z < rz + rh; z++) for (int x = rx; x < rx + rw; x++) g.Cells[z * g.W + x] = Cell.Open;
                leaves.Add((rx, rz, rx + rw - 1, rz + rh - 1));
                return;
            }
            bool splitX = w >= min * 2 && (h < min * 2 || w > h);
            int la = leaves.Count;
            if (splitX)
            {
                int cut = x0 + min + rng.Next(w - 2 * min + 1);
                Split(g, rng, x0, z0, cut - 1, z1, leaves, links);
                int mid = leaves.Count;
                Split(g, rng, cut, z0, x1, z1, leaves, links);
                links.Add((Center(leaves[la + rng.Next(mid - la)]), Center(leaves[mid + rng.Next(leaves.Count - mid)])));
            }
            else
            {
                int cut = z0 + min + rng.Next(h - 2 * min + 1);
                Split(g, rng, x0, z0, x1, cut - 1, leaves, links);
                int mid = leaves.Count;
                Split(g, rng, x0, cut, x1, z1, leaves, links);
                links.Add((Center(leaves[la + rng.Next(mid - la)]), Center(leaves[mid + rng.Next(leaves.Count - mid)])));
            }
        }

        private static (int, int) Center((int x0, int z0, int x1, int z1) r) => ((r.x0 + r.x1) / 2, (r.z0 + r.z1) / 2);

        private static void Corridor(GridMap g, (int x, int z) a, (int x, int z) b, Random rng)
        {
            // two cells wide, an L shape
            bool xFirst = rng.Next(2) == 0;
            (int x, int z) p = a;
            Action<int, int> carve = (x, z) => { g.Set(x, z, Cell.Open); g.Set(x + 1, z, Cell.Open); g.Set(x, z + 1, Cell.Open); };
            if (xFirst) { while (p.x != b.x) { carve(p.x, p.z); p.x += Math.Sign(b.x - p.x); } while (p.z != b.z) { carve(p.x, p.z); p.z += Math.Sign(b.z - p.z); } }
            else { while (p.z != b.z) { carve(p.x, p.z); p.z += Math.Sign(b.z - p.z); } while (p.x != b.x) { carve(p.x, p.z); p.x += Math.Sign(b.x - p.x); } }
            carve(b.x, b.z);
        }

        private static (int, int) Nearest(GridMap g, int x, int z)
        {
            (int, int) best = (0, 0); float bd = float.MaxValue;
            foreach (var r in g.Rooms)
            {
                var c = Center(r);
                float d = (c.Item1 - x) * (c.Item1 - x) + (c.Item2 - z) * (c.Item2 - z);
                if (d < bd) { bd = d; best = c; }
            }
            return best;
        }

        /// <summary>Opens a two-wide corridor from the nearest room to the west edge of the grid at the given row (so the grid can join an outside space).</summary>
        public void ConnectWestEdge(int row, Random rng)
        {
            var near = Nearest(this, 3, row);
            Corridor(this, near, (1, row), rng);
            for (int x = 0; x <= 2; x++) { Cells[row * W + x] = Cell.Open; Cells[(row + 1) * W + x] = Cell.Open; }
            ComputeReach(near.Item1, near.Item2);
        }

        // ---------------------------------------------------------------- deep mines

        public static GridMap Caves(int seed, int w, int h, int entryX, int entryZ)
        {
            var rng = new Random(seed * 17 + 3);
            var g = new GridMap { W = w, H = h, Cells = new Cell[w * h] };
            Blob(g, entryX, entryZ, 6);
            for (int walker = 0; walker < 9; walker++)
            {
                int x = entryX, z = entryZ;
                int dx = rng.Next(2) * 2 - 1, dz = 0;
                if (rng.Next(2) == 0) { dx = 0; dz = rng.Next(2) * 2 - 1; }
                for (int step = 0; step < 260; step++)
                {
                    if (rng.NextDouble() < 0.12) { int t = dx; if (rng.Next(2) == 0) { dx = -dz; dz = t; } else { dx = dz; dz = -t; } }
                    x = Math.Max(3, Math.Min(w - 4, x + dx)); z = Math.Max(3, Math.Min(h - 4, z + dz));
                    for (int oz = 0; oz <= 1; oz++) for (int ox = 0; ox <= 1; ox++) g.Set(x + ox, z + oz, Cell.Open);   // tunnels 2 cells wide
                    if (rng.NextDouble() < 0.02) Blob(g, x, z, 3 + rng.Next(3));                                     // the odd cavern
                }
            }
            g.ComputeReach(entryX, entryZ);
            g.Intake = (entryX, entryZ);
            return g;
        }

        private static void Blob(GridMap g, int cx, int cz, int r)
        {
            for (int z = cz - r; z <= cz + r; z++) for (int x = cx - r; x <= cx + r; x++)
                if ((x - cx) * (x - cx) + (z - cz) * (z - cz) <= r * r) g.Set(x, z, Cell.Open);
        }

        // ---------------------------------------------------------------- queries

        public void ComputeReach(int sx, int sz)
        {
            Reachable = new bool[W * H];
            if (!IsOpen(sx, sz)) return;
            var q = new Queue<int>();
            q.Enqueue(sz * W + sx); Reachable[sz * W + sx] = true;
            while (q.Count > 0)
            {
                int c = q.Dequeue(), cx = c % W, cz = c / W;
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + (d == 0 ? 1 : d == 1 ? -1 : 0), nz = cz + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (!IsOpen(nx, nz) || Reachable[nz * W + nx]) continue;
                    Reachable[nz * W + nx] = true; q.Enqueue(nz * W + nx);
                }
            }
        }

        public float ReachableFraction()
        {
            int open = 0, reach = 0;
            for (int i = 0; i < Cells.Length; i++) if (Cells[i] == Cell.Open) { open++; if (Reachable[i]) reach++; }
            return open == 0 ? 0f : reach / (float)open;
        }
    }
}
