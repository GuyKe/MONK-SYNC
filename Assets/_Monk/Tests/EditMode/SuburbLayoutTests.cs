using Monk.World;
using NUnit.Framework;

namespace Monk.Tests
{
    public class SuburbLayoutTests
    {
        [SetUp]
        public void Generate() => SuburbLayout.Generate(20261201);

        [Test]
        public void HasAVillageOfSpacedOutHouses()
        {
            Assert.AreEqual(SuburbLayout.HouseCount, SuburbLayout.Houses.Count);
            for (int i = 0; i < SuburbLayout.Houses.Count; i++)
                for (int j = i + 1; j < SuburbLayout.Houses.Count; j++)
                    Assert.GreaterOrEqual(Pt.Distance(SuburbLayout.Houses[i].pos, SuburbLayout.Houses[j].pos), 33f);
        }

        [Test]
        public void HousesStandOnLevelGround()
        {
            foreach (var h in SuburbLayout.Houses)
            {
                float lo = float.MaxValue, hi = float.MinValue;
                for (float a = 0f; a < 6.3f; a += 0.7f)
                {
                    float y = SuburbLayout.HeightAt(h.pos.x + (float)System.Math.Cos(a) * 9f, h.pos.z + (float)System.Math.Sin(a) * 9f);
                    lo = System.Math.Min(lo, y); hi = System.Math.Max(hi, y);
                }
                Assert.Less(hi - lo, 0.2f, "house pad should be flat");
                Assert.AreEqual(h.baseY, SuburbLayout.HeightAt(h.pos.x, h.pos.z), 0.01f);
            }
        }

        [Test]
        public void SeveralWaterTowersStandOnLevelHilltops()
        {
            Assert.GreaterOrEqual(SuburbLayout.Towers.Count, 3);
            foreach (var t in SuburbLayout.Towers)
                Assert.AreEqual(t.baseY, SuburbLayout.HeightAt(t.pos.x, t.pos.z), 0.01f);
            Assert.Greater(SuburbLayout.Towers[0].baseY, 15f);
        }

        [Test]
        public void YouStartInsideTheSafeHouse()
        {
            Assert.AreEqual(1, SuburbLayout.Spawns.Count);
            var h = SuburbLayout.Houses[SuburbLayout.SafeHouse];
            Assert.Less(Pt.Distance(SuburbLayout.Spawns[0].pos, h.pos), 5f);
            Assert.AreEqual(0f, h.sink);
            Assert.IsFalse(h.floating);
        }

        [Test]
        public void EveryHouseHasASpurAndTheWorldIsRingedByHills()
        {
            Assert.GreaterOrEqual(SuburbLayout.Paths.Count, 1 + SuburbLayout.Houses.Count);
            Assert.Greater(SuburbLayout.HeightAt(SuburbLayout.Half - 5f, 0f), 35f);
            Assert.Greater(SuburbLayout.HeightAt(0f, -(SuburbLayout.Half - 5f)), 35f);
            Assert.Greater(SuburbLayout.HeightAt(-(SuburbLayout.Half - 5f), 0f), 35f);
        }

        [Test]
        public void ManySeedsAllGenerateAFullVillage()
        {
            for (int seed = 1; seed <= 25; seed++)
            {
                SuburbLayout.Generate(seed);
                Assert.AreEqual(SuburbLayout.HouseCount, SuburbLayout.Houses.Count, "seed " + seed);
                Assert.GreaterOrEqual(SuburbLayout.Towers.Count, 3, "seed " + seed);
            }
        }
    }
}
