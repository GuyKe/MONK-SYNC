using System.Collections.Generic;
using Monk.Core;
using Monk.Game;
using UnityEngine;

namespace Monk.World
{
    /// <summary>On start, fills a random selection of the loot nodes with loot (and drops each coloured keycard on one random node).</summary>
    public class LootSpawner : MonoBehaviour
    {
        [Range(0f, 1f)] public float scrapChance = 0.55f, midChance = 0.5f, rareChance = 0.6f;

        private void Start()
        {
            var nodes = FindObjectsByType<LootNode>(FindObjectsSortMode.None);
            var keyGroups = new Dictionary<int, List<LootNode>>();
            foreach (var n in nodes)
            {
                switch (n.tier)
                {
                    case LootTier.Scrap: if (Random.value < scrapChance) Spawn(n, Random.value < 0.25f ? LootKind.Gold : LootKind.Scrap); break;
                    case LootTier.Mid:
                        if (Random.value < midChance) { float r = Random.value; Spawn(n, r < 0.35f ? LootKind.Gold : r < 0.7f ? LootKind.DataDrive : LootKind.Canister); }
                        break;
                    case LootTier.Rare:
                        if (Random.value < rareChance) { float r = Random.value; Spawn(n, r < 0.25f ? LootKind.Gold : r < 0.65f ? LootKind.Relic : LootKind.Diamond); }
                        break;
                    default:
                        if (!keyGroups.ContainsKey(n.group)) keyGroups[n.group] = new List<LootNode>();
                        keyGroups[n.group].Add(n);
                        break;
                }
            }
            foreach (var kv in keyGroups) { var pick = kv.Value[Random.Range(0, kv.Value.Count)]; Spawn(pick, LootKind.Keycard, pick.keyColor); }
        }

        private static void Spawn(LootNode n, LootKind k, int color = 0) => LootFactory.Create(k, n.transform.position, n.transform, color);
    }
}
