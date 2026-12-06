using Monk.Core;
using Monk.Game;
using Monk.Monsters;
using Monk.World;
using UnityEngine;

namespace Monk.EditorTools
{
    public static partial class MapBuilder
    {
        private static readonly System.Collections.Generic.List<MonsterAI> _allMonsters = new System.Collections.Generic.List<MonsterAI>();

        private static MonsterAI NewMonster(Transform parent, NavGrid nav, Vector3 pos, Vector3[] waypoints = null)
        {
            var go = new GameObject("Stalker");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, nav.origin.y, pos.z);
            var ai = go.AddComponent<MonsterAI>();
            ai.nav = nav;
            ai.waypoints = waypoints;
            _allMonsters.Add(ai);
            return ai;
        }

        /// <summary>A navigation grid for a flat hall (all free except the listed blocked rectangles, in world x/z).</summary>
        private static NavGrid MakeHallNav(Transform parent, string name, Vector3 origin, int w, int h, float cell, System.Collections.Generic.List<Rect> blocked)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var nav = go.AddComponent<NavGrid>();
            nav.width = w; nav.height = h; nav.cellSize = cell; nav.origin = origin;
            nav.blocked = new byte[w * h];
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    var p = new Vector2(origin.x + (x + 0.5f) * cell, origin.z + (z + 0.5f) * cell);
                    foreach (var r in blocked) if (r.Contains(p)) nav.blocked[z * w + x] = 1;
                }
            return nav;
        }
    }
}
