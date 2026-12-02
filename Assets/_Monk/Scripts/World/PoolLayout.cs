using System;
using System.Collections.Generic;

namespace Monk.World
{
    public enum PoolRoom { Dry, Pool, Wade }

    public struct PoolItem { public float x, z, y; public int kind; }   // kind: 0 water, 1 apple, 2 bread, 3 tin

    public struct PoolBob { public float x, z; public string name; public int colour; }

    /// <summary>
    /// Level 37, the Poolrooms, as data: a huge grid of marble halls, each a deep pool, a shallow wading pool or a dry
    /// tiled hall. Every wall between two halls has a doorway or a wide arch, so everywhere is reachable along the pool
    /// edges. Local coordinates run 0..Size; the builder places the whole thing far from the village.
    /// </summary>
    public static class PoolLayout
    {
        public const int N = 40;               // halls along each side
        public const float Cell = 24f;
        public const float Size = N * Cell;    // 960 m
        public const float Height = 9f;        // ceiling
        public const float Rim = 3.5f;         // dry walkway around every pool
        public const int ChunkCells = 4;

        public static PoolRoom[,] Rooms = new PoolRoom[N, N];
        // Opening in the wall on the east / north edge of each cell: centre offset along the wall and its width.
        public static float[,] EastC = new float[N, N], EastW = new float[N, N], NorthC = new float[N, N], NorthW = new float[N, N];
        public static readonly List<PoolItem> Items = new List<PoolItem>();
        public static readonly List<PoolBob> Bobs = new List<PoolBob>();
        public static readonly List<(float x, float z, float yaw)> Loungers = new List<(float, float, float)>();
        public static readonly List<(float x, float z)> AmmoSpots = new List<(float, float)>();
        public static readonly List<(float x, float z, int kind)> Monsters = new List<(float, float, int)>();   // kind 0 = Bacteria, 1 = Crawler
        public static int SpawnX, SpawnZ;

        public static float DepthOf(PoolRoom r) => r == PoolRoom.Pool ? 3.2f : r == PoolRoom.Wade ? 0.9f : 0f;
        public static float WaterLevel(PoolRoom r) => r == PoolRoom.Pool ? -0.5f : -0.35f;

        public static (float x, float z) CellCentre(int cx, int cz) => ((cx + 0.5f) * Cell, (cz + 0.5f) * Cell);

        public static void Generate(int seed)
        {
            var rng = new Random(seed * 7 + 37);
            Items.Clear(); Bobs.Clear(); Loungers.Clear(); AmmoSpots.Clear(); Monsters.Clear();
            for (int z = 0; z < N; z++)
                for (int x = 0; x < N; x++)
                {
                    double r = rng.NextDouble();
                    Rooms[x, z] = r < 0.28 ? PoolRoom.Dry : r < 0.68 ? PoolRoom.Pool : PoolRoom.Wade;
                    bool wide = rng.NextDouble() < 0.4;
                    EastW[x, z] = wide ? 12f : 4f;
                    EastC[x, z] = (float)(rng.NextDouble() * 8 - 4);
                    wide = rng.NextDouble() < 0.4;
                    NorthW[x, z] = wide ? 12f : 4f;
                    NorthC[x, z] = (float)(rng.NextDouble() * 8 - 4);
                }

            // You arrive in a dry hall near the middle.
            SpawnX = N / 2; SpawnZ = N / 2;
            Rooms[SpawnX, SpawnZ] = PoolRoom.Dry;

            for (int z = 0; z < N; z++)
                for (int x = 0; x < N; x++)
                {
                    var (cx, cz) = CellCentre(x, z);
                    var room = Rooms[x, z];
                    if (room == PoolRoom.Dry)
                    {
                        int n = rng.Next(1, 4);
                        for (int i = 0; i < n; i++)
                        {
                            // On top of the benches that stand along the walls (see the builder).
                            float bx = cx + (rng.Next(2) == 0 ? -1 : 1) * (float)(rng.NextDouble() * 6 + 2);
                            Items.Add(new PoolItem { x = bx, z = cz + 9.2f, y = 0.55f, kind = rng.Next(4) });
                        }
                        if (rng.NextDouble() < 0.2) Loungers.Add((cx - 6f, cz - 5f, (float)(rng.Next(4) * 90)));
                    }
                    else if (rng.NextDouble() < 0.12)
                    {
                        // A snack left on the pool edge.
                        Items.Add(new PoolItem { x = cx + (float)(rng.NextDouble() * 14 - 7), z = cz + (rng.Next(2) == 0 ? 1 : -1) * (12f - Rim * 0.5f), y = 0.1f, kind = rng.Next(4) });
                    }
                }

            // Ammunition boxes, for survival.
            for (int z = 0; z < N; z++)
                for (int x = 0; x < N; x++)
                {
                    var (cx, cz) = CellCentre(x, z);
                    if (Rooms[x, z] == PoolRoom.Dry) { if (rng.NextDouble() < 0.5) AmmoSpots.Add((cx + (float)(rng.NextDouble() * 10 - 5), cz - 6.5f)); }
                    else if (rng.NextDouble() < 0.05) AmmoSpots.Add((cx + (float)(rng.NextDouble() * 14 - 7), cz - (12f - Rim * 0.5f)));
                }

            // Monsters, far from where you arrive.
            var (ax, az) = CellCentre(SpawnX, SpawnZ);
            int guard = 0;
            while (Monsters.Count < 12 && guard++ < 2000)
            {
                int mx = rng.Next(N), mz = rng.Next(N);
                var (px, pz) = CellCentre(mx, mz);
                float dx = px - ax, dz = pz - az;
                if (dx * dx + dz * dz < 70f * 70f || Rooms[mx, mz] != PoolRoom.Dry) continue;
                Monsters.Add((px, pz, Monsters.Count % 3 == 2 ? 1 : 0));
            }

            // Three small, friendly Bobs near the middle.
            string[] names = { "Bob", "No I'm Bob", "I'm actually Bob" };
            int[,] spots = { { 3, 1 }, { -2, 3 }, { 1, -3 } };
            for (int i = 0; i < 3; i++)
            {
                var (bx, bz) = CellCentre(SpawnX + spots[i, 0], SpawnZ + spots[i, 1]);
                Rooms[SpawnX + spots[i, 0], SpawnZ + spots[i, 1]] = PoolRoom.Dry;
                Bobs.Add(new PoolBob { x = bx + 3f, z = bz + 3f, name = names[i], colour = i });
            }
        }

        /// <summary>Can something walk here? Not through walls, columns, or into the pools. (Used for the monsters' path finding.)</summary>
        public static bool Walkable(float x, float z)
        {
            if (x < 1f || z < 1f || x > Size - 1f || z > Size - 1f) return false;
            int cx = Math.Min(N - 1, (int)(x / Cell)), cz = Math.Min(N - 1, (int)(z / Cell));
            float lx = x - cx * Cell, lz = z - cz * Cell;
            var room = Rooms[cx, cz];
            if (room != PoolRoom.Dry && lx > Rim && lx < Cell - Rim && lz > Rim && lz < Cell - Rim) return false;
            float half = Cell * 0.5f;
            if (room == PoolRoom.Pool)
            {
                float e = half - Rim * 0.5f;
                if (Math.Abs(Math.Abs(lx - half) - e) < 1.2f && Math.Abs(Math.Abs(lz - half) - e) < 1.2f) return false;
            }
            else if (room == PoolRoom.Dry)
            {
                if (Math.Abs(Math.Abs(lx - half) - 8f) < 1.2f && Math.Abs(Math.Abs(lz - half) - 8f) < 1.2f) return false;
            }
            const float wall = 1.2f;
            // east wall of this hall
            if (Cell - lx < wall && (cx == N - 1 || Math.Abs(z - (cz * Cell + half + EastC[cx, cz])) > EastW[cx, cz] * 0.5f - 0.6f)) return false;
            // west wall = east wall of the hall to the left
            if (lx < wall && (cx == 0 || Math.Abs(z - (cz * Cell + half + EastC[cx - 1, cz])) > EastW[cx - 1, cz] * 0.5f - 0.6f)) return false;
            if (Cell - lz < wall && (cz == N - 1 || Math.Abs(x - (cx * Cell + half + NorthC[cx, cz])) > NorthW[cx, cz] * 0.5f - 0.6f)) return false;
            if (lz < wall && (cz == 0 || Math.Abs(x - (cx * Cell + half + NorthC[cx, cz - 1])) > NorthW[cx, cz - 1] * 0.5f - 0.6f)) return false;
            return true;
        }
    }
}
