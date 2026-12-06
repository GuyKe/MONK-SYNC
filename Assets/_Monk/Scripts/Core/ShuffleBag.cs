using System;
using System.Collections.Generic;

namespace Monk.Core
{
    /// <summary>
    /// A random order that never repeats until everything has been used, then reshuffles and goes again (and never starts
    /// a new cycle with the item that just played).
    /// </summary>
    public sealed class ShuffleBag
    {
        private readonly int _count;
        private readonly Random _rng;
        private readonly List<int> _bag = new List<int>();
        private int _last = -1;

        public ShuffleBag(int count, int seed) { _count = count; _rng = new Random(seed); }

        /// <summary>How many are left in this cycle (including the next one).</summary>
        public int Remaining => _bag.Count;

        public int Next()
        {
            if (_count <= 0) return -1;
            if (_bag.Count == 0)
            {
                for (int i = 0; i < _count; i++) _bag.Add(i);
                for (int i = _bag.Count - 1; i > 0; i--) { int j = _rng.Next(i + 1); int t = _bag[i]; _bag[i] = _bag[j]; _bag[j] = t; }
                // the next one drawn is the last element: keep it from repeating the one that just played
                if (_count > 1 && _bag[_bag.Count - 1] == _last) { int t = _bag[_bag.Count - 1]; _bag[_bag.Count - 1] = _bag[0]; _bag[0] = t; }
            }
            int n = _bag[_bag.Count - 1];
            _bag.RemoveAt(_bag.Count - 1);
            _last = n;
            return n;
        }
    }
}
