using System.Collections.Generic;
using UnityEngine;

namespace Monk.World
{
    /// <summary>
    /// Open ceiling grates into the vent maze. A tall monster cannot fit in the ducts, but it can reach its claws up through a
    /// grate to snag you if you hover over one while it stands below.
    /// </summary>
    public class VentGrate : MonoBehaviour
    {
        private void OnEnable() => VentSystem.Grates.Add(this);
        private void OnDisable() => VentSystem.Grates.Remove(this);
    }

    public static class VentSystem
    {
        public static readonly List<VentGrate> Grates = new List<VentGrate>();

        public static bool ClawReach(Vector3 monster, Vector3 head)
        {
            foreach (var g in Grates)
            {
                Vector3 p = g.transform.position;
                if (Vector2.Distance(new Vector2(monster.x, monster.z), new Vector2(p.x, p.z)) < 2.2f &&
                    Vector2.Distance(new Vector2(head.x, head.z), new Vector2(p.x, p.z)) < 1.5f &&
                    head.y > p.y - 0.4f && head.y < p.y + 2.2f && monster.y < p.y - 2f)
                    return true;
            }
            return false;
        }
    }
}
