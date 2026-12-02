using System.Collections.Generic;
using Monk.World;
using NUnit.Framework;

namespace Monk.Tests
{
    public class PoolLayoutTests
    {
        [Test]
        public void EverywhereWalkableIsReachableFromTheArrival()
        {
            PoolLayout.Generate(20261201);
            int n = (int)(PoolLayout.Size / 2f);
            var ok = new bool[n * n];
            int free = 0;
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++) { ok[z * n + x] = PoolLayout.Walkable(x * 2f + 1f, z * 2f + 1f); if (ok[z * n + x]) free++; }
            var (sx, sz) = PoolLayout.CellCentre(PoolLayout.SpawnX, PoolLayout.SpawnZ);
            int start = (int)(sz / 2f) * n + (int)(sx / 2f);
            Assert.IsTrue(ok[start]);
            var seen = new bool[n * n];
            var q = new Queue<int>();
            q.Enqueue(start); seen[start] = true;
            int reached = 0;
            while (q.Count > 0)
            {
                int c = q.Dequeue(); reached++;
                int cx = c % n, cz = c / n;
                int[] dx = { 1, -1, 0, 0 }, dz = { 0, 0, 1, -1 };
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + dx[d], nz = cz + dz[d];
                    if (nx < 0 || nz < 0 || nx >= n || nz >= n) continue;
                    int k = nz * n + nx;
                    if (seen[k] || !ok[k]) continue;
                    seen[k] = true; q.Enqueue(k);
                }
            }
            Assert.Greater(reached / (float)free, 0.98f);
            Assert.Greater(PoolLayout.AmmoSpots.Count, 100);
            Assert.GreaterOrEqual(PoolLayout.Monsters.Count, 8);
        }
    }
}
