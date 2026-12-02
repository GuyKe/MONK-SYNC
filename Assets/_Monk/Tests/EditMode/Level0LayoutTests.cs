using Monk.World;
using NUnit.Framework;

namespace Monk.Tests
{
    public class Level0LayoutTests
    {
        [Test]
        public void EveryRoomIsReachableAndTheShopFits()
        {
            for (int seed = 1; seed <= 8; seed++)
            {
                Level0Layout.Generate(seed);
                Assert.Greater(Level0Layout.Rooms.Count, 300, "seed " + seed);
                Assert.Greater(Level0Layout.ReachableFraction(), 0.98f, "seed " + seed);
                Assert.AreEqual(3, Level0Layout.ShopDoors.Count);
                Assert.GreaterOrEqual(Level0Layout.Shop.W, 16f);
                Assert.GreaterOrEqual(Level0Layout.Monsters.Count, 8, "seed " + seed);
                Assert.GreaterOrEqual(Level0Layout.Portals.Count, 5);
            }
        }

        [Test]
        public void YouStartInsideTheShop()
        {
            Level0Layout.Generate(20261201);
            var s = Level0Layout.Spawns[0];
            var sh = Level0Layout.Shop;
            Assert.IsTrue(s.x > sh.x0 && s.x < sh.x1 && s.z > sh.z0 && s.z < sh.z1);
            Assert.IsTrue(Level0Layout.Ok(s.x, s.z));
            foreach (var m in Level0Layout.Monsters)
                Assert.IsFalse(m.x > sh.x0 && m.x < sh.x1 && m.z > sh.z0 && m.z < sh.z1, "no monster starts in the shop");
        }
    }
}
