using System.Collections.Generic;
using UnityEngine;

namespace Monk.Monsters
{
    /// <summary>A walkability grid for one flat zone (base, mines) and a breadth-first path finder for the monsters and bots.</summary>
    public class NavGrid : MonoBehaviour
    {
        public byte[] blocked;
        public int width, height;
        public float cellSize = 4f;
        public Vector3 origin;           // world position of the grid's (0,0) corner; origin.y is the floor level

        private int[] _dist, _stamp;
        private int _id;
        private readonly Queue<int> _q = new Queue<int>();
        private static readonly int[] Dx = { 1, -1, 0, 0, 1, 1, -1, -1 }, Dz = { 0, 0, 1, -1, 1, -1, 1, -1 };

        private void Awake() { _dist = new int[width * height]; _stamp = new int[width * height]; }

        public bool Cell(Vector3 w, out int x, out int z)
        {
            x = Mathf.FloorToInt((w.x - origin.x) / cellSize);
            z = Mathf.FloorToInt((w.z - origin.z) / cellSize);
            return x >= 0 && z >= 0 && x < width && z < height;
        }

        public Vector3 Centre(int x, int z) => new Vector3(origin.x + (x + 0.5f) * cellSize, origin.y, origin.z + (z + 0.5f) * cellSize);
        public bool Free(int x, int z) => x >= 0 && z >= 0 && x < width && z < height && blocked[z * width + x] == 0;
        public bool Contains(Vector3 w) => Cell(w, out _, out _);

        public bool RandomFree(out Vector3 p)
        {
            for (int i = 0; i < 400; i++)
            {
                int x = Random.Range(0, width), z = Random.Range(0, height);
                if (Free(x, z)) { p = Centre(x, z); return true; }
            }
            p = origin; return false;
        }

        public bool RandomFar(Vector3 from, float minDistance, out Vector3 p)
        {
            for (int i = 0; i < 600; i++)
            {
                int x = Random.Range(0, width), z = Random.Range(0, height);
                if (!Free(x, z)) continue;
                var c = Centre(x, z);
                if (Vector2.Distance(new Vector2(c.x, c.z), new Vector2(from.x, from.z)) >= minDistance) { p = c; return true; }
            }
            p = from; return false;
        }

        public bool RandomNear(Vector3 from, float radius, out Vector3 p)
        {
            for (int i = 0; i < 30; i++)
            {
                Vector2 o = Random.insideUnitCircle * radius;
                if (Cell(from + new Vector3(o.x, 0f, o.y), out int x, out int z) && Free(x, z)) { p = Centre(x, z); return true; }
            }
            p = from; return false;
        }

        /// <summary>The next cell centre on a shortest path from 'from' to 'to' (false if there is none within maxCells).</summary>
        public bool NextStep(Vector3 from, Vector3 to, int maxCells, out Vector3 next)
        {
            next = from;
            if (!Cell(from, out int fx, out int fz) || !Cell(to, out int tx, out int tz)) return false;
            if (!Free(tx, tz)) return false;
            if (fx == tx && fz == tz) { next = to; return true; }
            int fi = fz * width + fx, ti = tz * width + tx;
            _id++;
            _q.Clear(); _q.Enqueue(ti); _stamp[ti] = _id; _dist[ti] = 0;
            int expanded = 0; bool found = false;
            while (_q.Count > 0 && expanded < maxCells && !found)
            {
                int c = _q.Dequeue(); expanded++;
                int cx = c % width, cz = c / width;
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + Dx[d], nz = cz + Dz[d];
                    if (!Free(nx, nz)) continue;
                    int n = nz * width + nx;
                    if (_stamp[n] == _id) continue;
                    _stamp[n] = _id; _dist[n] = _dist[c] + 1;
                    if (n == fi) { found = true; break; }
                    _q.Enqueue(n);
                }
            }
            if (!found) return false;
            int best = -1, bestD = int.MaxValue;
            for (int d = 0; d < 4; d++)
            {
                int nx = fx + Dx[d], nz = fz + Dz[d];
                if (!Free(nx, nz)) continue;
                int n = nz * width + nx;
                if (_stamp[n] == _id && _dist[n] < bestD) { bestD = _dist[n]; best = n; }
            }
            if (best < 0) return false;
            next = Centre(best % width, best / width);
            return true;
        }
    }
}
