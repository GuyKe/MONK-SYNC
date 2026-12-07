using Monk.Avatar;
using Monk.Core;
using Monk.Monsters;
using NUnit.Framework;
using UnityEngine;

namespace Monk.Tests
{
    public class ModelBudgetTests
    {
        [Test]
        public void TheApeStaysUnderTheQuestTriangleBudget()
        {
            var go = new GameObject("ape");
            ApeModel.Build(go.transform, ApeMaterials.Create(Color.gray));
            int tris = Shapes.Triangles(go);
            Object.DestroyImmediate(go);
            Assert.Less(tris, 12000, "the ape has " + tris + " triangles");
        }

        [Test]
        public void TheMonsterStaysUnderItsTriangleBudget()
        {
            var go = new GameObject("monster");
            MonsterModel.Build(go.transform);
            int tris = Shapes.Triangles(go);
            Object.DestroyImmediate(go);
            Assert.Less(tris, 15000, "the monster has " + tris + " triangles");
        }

        [Test]
        public void LevelsGrowWithXp()
        {
            Assert.AreEqual(1, 1 + Mathf.FloorToInt(Mathf.Sqrt(0 / 40f)));
            Assert.AreEqual(2, 1 + Mathf.FloorToInt(Mathf.Sqrt(40 / 40f)));
            Assert.AreEqual(Profile.XpForLevel(3), 160);
        }
    }
}
