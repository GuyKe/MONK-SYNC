using System.Collections.Generic;
using UnityEngine;

namespace Monk.World
{
    /// <summary>A 1 m walkability grid of Level 0 and a small breadth-first path finder for the Bacteria.</summary>
    public class Level0Nav : MonoBehaviour
    {
        public static Level0Nav Instance { get; private set; }
        /// <summary>The grid the monsters use right now (Level 0 or the Poolrooms).</summary>
        public static Level0Nav Active { get; set; }

        public byte[] blocked;
        public int size;
        public Vector3 origin;
        public float cellSize = 1f;

        private int[] _dist, _stamp;
        private int _stampId;
        private readonly Queue<int> _queue = new Queue<int>();
        private static readonly int[] Dx = { 1, -1, 0, 0 }, Dz = { 0, 0, 1, -1 };

        private void Awake()
        {
            Instance = this;
            if (Active == null) Active = this;
            _dist = new int[size * size];
            _stamp = new int[size * size];
        }

        private void OnDestroy() { if (Instance == this) Instance = null; if (Active == this) Active = null; }

        public bool Cell(Vector3 world, out int x, out int z)
        {
            x = Mathf.FloorToInt((world.x - origin.x) / cellSize);
            z = Mathf.FloorToInt((world.z - origin.z) / cellSize);
            return x >= 0 && z >= 0 && x < size && z < size;
        }

        public Vector3 Centre(int x, int z) => new Vector3(origin.x + (x + 0.5f) * cellSize, origin.y, origin.z + (z + 0.5f) * cellSize);

        public bool IsFree(int x, int z) => x >= 0 && z >= 0 && x < size && z < size && blocked[z * size + x] == 0;

        public bool RandomNear(Vector3 from, float radius, out Vector3 point)
        {
            for (int i = 0; i < 20; i++)
            {
                Vector2 o = Random.insideUnitCircle * radius;
                if (Cell(from + new Vector3(o.x, 0f, o.y), out int x, out int z) && IsFree(x, z)) { point = Centre(x, z); return true; }
            }
            point = from;
            return false;
        }

        /// <summary>A random free cell at least minDistance (m) from a point.</summary>
        public bool RandomFar(Vector3 from, float minDistance, out Vector3 point)
        {
            for (int i = 0; i < 400; i++)
            {
                int x = Random.Range(0, size), z = Random.Range(0, size);
                if (!IsFree(x, z)) continue;
                var c = Centre(x, z);
                if (Vector2.Distance(new Vector2(c.x, c.z), new Vector2(from.x, from.z)) >= minDistance) { point = c; return true; }
            }
            point = from;
            return false;
        }

        /// <summary>The next cell centre on a shortest path from 'from' toward 'to' (false if there is none within maxCells).</summary>
        public bool NextStep(Vector3 from, Vector3 to, int maxCells, out Vector3 next)
        {
            next = from;
            if (!Cell(from, out int fx, out int fz) || !Cell(to, out int tx, out int tz)) return false;
            if (!IsFree(tx, tz)) return false;
            if (fx == tx && fz == tz) { next = to; return true; }
            int from_i = fz * size + fx;
            int to_i = tz * size + tx;
            _stampId++;
            _queue.Clear();
            _queue.Enqueue(to_i);
            _stamp[to_i] = _stampId;
            _dist[to_i] = 0;
            int expanded = 0;
            bool found = false;
            while (_queue.Count > 0 && expanded < maxCells)
            {
                int c = _queue.Dequeue();
                expanded++;
                int cx = c % size, cz = c / size;
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + Dx[d], nz = cz + Dz[d];
                    if (!IsFree(nx, nz)) continue;
                    int n = nz * size + nx;
                    if (_stamp[n] == _stampId) continue;
                    _stamp[n] = _stampId;
                    _dist[n] = _dist[c] + 1;
                    if (n == from_i) { found = true; break; }
                    _queue.Enqueue(n);
                }
                if (found) break;
            }
            if (!found) return false;
            int best = -1, bestD = int.MaxValue;
            for (int d = 0; d < 4; d++)
            {
                int nx = fx + Dx[d], nz = fz + Dz[d];
                if (!IsFree(nx, nz)) continue;
                int n = nz * size + nx;
                if (_stamp[n] == _stampId && _dist[n] < bestD) { bestD = _dist[n]; best = n; }
            }
            if (best < 0) return false;
            next = Centre(best % size, best / size);
            return true;
        }
    }
}
