using System.Collections.Generic;
using Monk.Core;
using NUnit.Framework;

namespace Monk.Tests
{
    public class ShuffleBagTests
    {
        [Test]
        public void EveryClipPlaysOncePerCycleAndNeverTwiceInARow()
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                var bag = new ShuffleBag(11, seed);
                int last = -1;
                for (int cycle = 0; cycle < 4; cycle++)
                {
                    var seen = new HashSet<int>();
                    for (int i = 0; i < 11; i++)
                    {
                        int n = bag.Next();
                        Assert.IsTrue(seen.Add(n), "repeated within a cycle");
                        Assert.AreNotEqual(last, n, "same clip twice in a row");
                        last = n;
                    }
                    Assert.AreEqual(11, seen.Count);
                }
            }
        }
    }
}
