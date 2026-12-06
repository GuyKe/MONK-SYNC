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

        private static MonsterAI NewMonster(Transform parent, NavGrid nav, Vector3 pos)
        {
            var go = new GameObject("Stalker");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, nav.origin.y, pos.z);
            var ai = go.AddComponent<MonsterAI>();
            ai.nav = nav;
            _allMonsters.Add(ai);
            return ai;
        }

        private static GameObject NewLoot(Transform parent, LootKind kind, Vector3 pos)
        {
            var root = new GameObject("Loot " + kind);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var sph = Shapes.Sphere(8, 6); var box = Shapes.Box(); var cone = Shapes.Cone(5);
            switch (kind)
            {
                case LootKind.Gold: Shape(root.transform, "Bar", box, A.Gold, pos, new Vector3(0.3f, 0.12f, 0.16f)); break;
                case LootKind.Relic: Shape(root.transform, "Relic", sph, A.Relic, pos, new Vector3(0.2f, 0.3f, 0.2f)); break;
                case LootKind.Diamond:
                    Shape(root.transform, "Diamond", cone, A.Diamond, pos + Vector3.up * 0.08f, new Vector3(0.2f, 0.16f, 0.2f));
                    Shape(root.transform, "Diamond", cone, A.Diamond, pos - Vector3.up * 0.08f, new Vector3(0.2f, 0.16f, 0.2f), new Vector3(180f, 0f, 0f));
                    break;
                case LootKind.Keycard: Shape(root.transform, "Card", box, A.Keycard, pos, new Vector3(0.22f, 0.03f, 0.15f)); break;
                default: Shape(root.transform, "Scrap", box, A.Rust, pos, new Vector3(0.22f, 0.16f, 0.18f), new Vector3(20f, 30f, 10f)); break;
            }
            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(0.45f, 0.45f, 0.45f);
            root.AddComponent<LootItem>().kind = kind;
            return root;
        }
    }
}
