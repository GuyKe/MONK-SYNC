using System.Collections.Generic;
using UnityEngine;

namespace Monk.Gameplay
{
    /// <summary>Something the gun can hit. The monsters have no colliders, so the gun tests the ray against a few spheres on them.</summary>
    public interface IShootable
    {
        bool Alive { get; }
        float HitRadius { get; }
        int HitPoints { get; }
        Vector3 HitPoint(int i);
        void Hit(int damage);
    }

    public static class Shootables
    {
        public static readonly List<IShootable> All = new List<IShootable>();
    }
}
