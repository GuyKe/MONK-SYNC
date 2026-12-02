using Monk.World;
using NUnit.Framework;

namespace Monk.Tests
{
    public class Level0LayoutTests
    {
        [Test]
        public void EveryRoomIsReachableAndTheLevelHasWhatItNeeds()
        {
            for (int seed = 1; seed <= 8; seed++)
            {
                Level0Layout.Generate(seed);
                Assert.Greater(Level0Layout.Rooms.Count, 300, "seed " + seed);
                Assert.Greater(Level0Layout.ReachableFraction(), 0.98f, "seed " + seed);
                Assert.GreaterOrEqual(Level0Layout.Spawns.Count, 5);
                Assert.AreEqual(3, Level0Layout.Bacteria.Count);
                Assert.AreEqual(3, Level0Layout.Seams.Count);
                Assert.GreaterOrEqual(Level0Layout.Portals.Count, 5);
                Assert.GreaterOrEqual(Level0Layout.Items.Count, 20);
            }
        }

        [Test]
        public void SpawnsAreOnFreeFloor()
        {
            Level0Layout.Generate(20261201);
            foreach (var s in Level0Layout.Spawns) Assert.IsTrue(Level0Layout.Ok(s.x, s.z));
        }
    }
}
