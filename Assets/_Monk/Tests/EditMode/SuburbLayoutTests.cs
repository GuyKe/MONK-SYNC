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
            Assert.AreEqual(12, SuburbLayout.Houses.Count);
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
        public void HubPadAndApronAreFlatAtGroundLevel()
        {
            var o = SuburbLayout.HubOrigin;
            for (float x = 0f; x <= 40f; x += 4f)
                for (float z = -4f; z <= 24f; z += 4f)
                    Assert.AreEqual(SuburbLayout.HubBaseY, SuburbLayout.HeightAt(o.x + x, o.z + z), 0.25f);
            Assert.AreEqual(SuburbLayout.HubBaseY, SuburbLayout.HeightAt(o.x + 34f, o.z - 8f), 0.25f);
        }

        [Test]
        public void BigHillWithTheWaterTowerOnTop()
        {
            Assert.Greater(SuburbLayout.TowerBaseY, 15f);
            Assert.AreEqual(SuburbLayout.TowerBaseY, SuburbLayout.HeightAt(0f, 0f), 0.01f);
        }

        [Test]
        public void MainPathRunsFromTheAirlockToTheTower()
        {
            var o = SuburbLayout.HubOrigin;
            var main = SuburbLayout.Paths[0].points;
            Assert.Less(Pt.Distance(main[0], new Pt(o.x + 34f, o.z - 4f)), 0.01f);
            Assert.Less(Pt.Distance(main[main.Count - 1], new Pt(0f, 0f)), 12f);
            Assert.AreEqual(1 + SuburbLayout.Houses.Count, SuburbLayout.Paths.Count, "a spur to every house");
        }

        [Test]
        public void HillsWallInTheWorld()
        {
            Assert.Greater(SuburbLayout.HeightAt(170f, 0f), 35f);
            Assert.Greater(SuburbLayout.HeightAt(0f, -170f), 35f);
            Assert.Greater(SuburbLayout.HeightAt(-170f, 0f), 35f);
        }

        [Test]
        public void ManySeedsAllGenerateAFullVillage()
        {
            for (int seed = 1; seed <= 25; seed++)
            {
                SuburbLayout.Generate(seed);
                Assert.AreEqual(12, SuburbLayout.Houses.Count, "seed " + seed);
            }
        }
    }
}
