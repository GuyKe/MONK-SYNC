using System.Collections.Generic;
using Monk.Core;
using Monk.Game;
using UnityEngine;

namespace Monk.World
{
    public enum LootTier { Scrap, Mid, Rare, Key }


    public static class LootFactory
    {
        public static GameObject Create(LootKind kind, Vector3 pos, Transform parent, int color = 0)
        {
            var root = new GameObject("Loot " + kind);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var sph = Shapes.Sphere(8, 6); var box = Shapes.Box(); var cone = Shapes.Cone(5); var cyl = Shapes.Cylinder(8);
            Material gold = Mats.Lit(new Color(1f, 0.78f, 0.2f), 0.8f, 1f, null, "loot_gold");
            switch (kind)
            {
                case LootKind.Gold: Shapes.Part(root.transform, box, gold, Vector3.zero, new Vector3(0.3f, 0.12f, 0.16f)); break;
                case LootKind.Relic: Shapes.Part(root.transform, sph, Mats.Emissive(new Color(0.75f, 0.4f, 1f), 2.5f), Vector3.zero, new Vector3(0.2f, 0.3f, 0.2f)); break;
                case LootKind.Diamond:
                    Shapes.Part(root.transform, cone, Mats.Emissive(new Color(0.7f, 0.95f, 1f), 2.5f), Vector3.up * 0.08f, new Vector3(0.2f, 0.16f, 0.2f));
                    Shapes.Part(root.transform, cone, Mats.Emissive(new Color(0.7f, 0.95f, 1f), 2.5f), Vector3.down * 0.08f, new Vector3(0.2f, 0.16f, 0.2f), new Vector3(180f, 0f, 0f));
                    break;
                case LootKind.DataDrive:
                    Shapes.Part(root.transform, box, Mats.Lit(new Color(0.1f, 0.12f, 0.15f), 0.4f, 0.3f, null, "loot_drive"), Vector3.zero, new Vector3(0.22f, 0.04f, 0.15f));
                    Shapes.Part(root.transform, box, Mats.Emissive(new Color(0.2f, 0.9f, 1f), 2f), new Vector3(0f, 0.025f, 0f), new Vector3(0.1f, 0.01f, 0.05f));
                    break;
                case LootKind.Canister:
                    Shapes.Part(root.transform, cyl, Mats.Emissive(new Color(0.35f, 1f, 0.35f), 2f), Vector3.zero, new Vector3(0.12f, 0.28f, 0.12f));
                    Shapes.Part(root.transform, cyl, Mats.Lit(new Color(0.2f, 0.2f, 0.22f), 0.5f, 0.6f, null, "loot_cap"), new Vector3(0f, 0.15f, 0f), new Vector3(0.13f, 0.03f, 0.13f));
                    break;
                case LootKind.Keycard:
                    Color[] cols = { new Color(1f, 0.85f, 0.15f), new Color(0.25f, 0.5f, 1f), new Color(1f, 0.2f, 0.15f) };
                    Shapes.Part(root.transform, box, Mats.Emissive(cols[Mathf.Clamp(color, 0, 2)], 2.5f), Vector3.zero, new Vector3(0.22f, 0.03f, 0.15f));
                    break;
                default: Shapes.Part(root.transform, box, Mats.Lit(new Color(0.4f, 0.28f, 0.2f), 0.4f, 0.4f, null, "loot_scrap"), Vector3.zero, new Vector3(0.22f, 0.16f, 0.18f), new Vector3(20f, 30f, 10f)); break;
            }
            var col = root.AddComponent<BoxCollider>();
            col.size = Vector3.one * 0.45f;
            var item = root.AddComponent<LootItem>();
            item.kind = kind; item.color = color;
            return root;
        }
    }

}
