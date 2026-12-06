using System.Collections.Generic;
using Monk.Core;
using Monk.Game;
using UnityEngine;

namespace Monk.World
{
    /// <summary>A place loot can spawn. Which nodes actually hold loot is randomised every run.</summary>
    public class LootNode : MonoBehaviour
    {
        public LootTier tier;
        public int keyColor;      // for Key nodes: 0 yellow, 1 blue, 2 red
        public int group;         // Key nodes with the same group: exactly one gets the card
    }
}
