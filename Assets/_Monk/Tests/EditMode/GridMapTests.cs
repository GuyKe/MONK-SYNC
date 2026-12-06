using Monk.World;
using NUnit.Framework;

namespace Monk.Tests
{
    public class GridMapTests
    {
        [Test]
        public void TheResearchBaseIsConnectedAndHasItsSpecialRoomsAndWindows()
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                var g = GridMap.Facility(seed, 40, 40);
                Assert.Greater(g.Rooms.Count, 8, "seed " + seed);
                Assert.AreEqual(1f, g.ReachableFraction(), 0.001f, "seed " + seed);
                Assert.IsTrue(g.IsOpen(g.Intake.x, g.Intake.z));
                Assert.IsTrue(g.IsOpen(g.Exit.x, g.Exit.z));
                Assert.IsTrue(g.IsOpen(g.Vault.x, g.Vault.z));
                int windows = 0, vents = 0;
                foreach (var c in g.Cells) { if (c == Cell.Window) windows++; if (c == Cell.Vent) vents++; }
                Assert.Greater(windows + vents, 0, "seed " + seed + " should have something to smash or crawl through");
            }
        }

        [Test]
        public void TheMinesAreOneConnectedSetOfTunnels()
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                var g = GridMap.Caves(seed, 60, 60, 30, 30);
                Assert.AreEqual(1f, g.ReachableFraction(), 0.001f, "seed " + seed);
                Assert.IsTrue(g.IsOpen(30, 30) && g.IsOpen(31, 31));
            }
        }
    }
}
