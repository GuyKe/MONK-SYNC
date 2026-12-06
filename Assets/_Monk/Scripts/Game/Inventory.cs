using System.Collections.Generic;
using Monk.Avatar;
using Monk.Core;
using UnityEngine;

namespace Monk.Game
{
    public enum LootKind { Scrap, Gold, Relic, Diamond, Keycard, DataDrive, Canister }

    /// <summary>What you are carrying out of the facility. Lose it if you are caught; cash it in at the Recycler to keep it.</summary>
    public class Inventory : MonoBehaviour
    {
        public static Inventory Instance { get; private set; }

        public ApeAvatar avatar;
        public int Value { get; private set; }
        public int Count { get; private set; }
        public readonly int[] Cards = new int[3];      // yellow, blue, red
        public int Keycards => Cards[0] + Cards[1] + Cards[2];
        public static readonly string[] CardNames = { "YELLOW", "BLUE", "RED" };

        private Transform _bag;
        private readonly List<LootKind> _items = new List<LootKind>();

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        public static int ValueOf(LootKind k)
        {
            switch (k)
            {
                case LootKind.Scrap: return 10;
                case LootKind.Gold: return 60;
                case LootKind.Relic: return 120;
                case LootKind.Diamond: return 200;
                case LootKind.DataDrive: return 90;
                case LootKind.Canister: return 110;
                default: return 0;
            }
        }

        public void Add(LootKind kind, int color = 0)
        {
            if (kind == LootKind.Keycard) { Cards[Mathf.Clamp(color, 0, 2)]++; GameManager.Instance?.Notify(CardNames[Mathf.Clamp(color, 0, 2)] + " KEYCARD"); return; }
            _items.Add(kind);
            Value += ValueOf(kind);
            Count++;
            UpdateBag();
        }

        public bool UseKeycard(int color) { if (Cards[color] <= 0) return false; Cards[color]--; return true; }

        public void Drop()
        {
            _items.Clear(); Value = 0; Count = 0; Cards[0] = Cards[1] = Cards[2] = 0;
            UpdateBag();
        }

        /// <summary>Cash everything in at the Recycler. Returns coins earned.</summary>
        public int CashIn()
        {
            int coins = Value;
            Profile.AddCoins(coins);
            Profile.AddXp(Mathf.Max(0, coins / 2));
            Profile.QuestAdd(0, Count);
            _items.Clear(); Value = 0; Count = 0;
            UpdateBag();
            return coins;
        }

        private void UpdateBag()
        {
            if (avatar == null || avatar.Rig == null) return;
            if (_bag == null)
            {
                _bag = Shapes.Part(avatar.Rig.bodyRoot, Shapes.Sphere(8, 6), Mats.Emissive(new Color(1f, 0.75f, 0.2f), 1.2f), new Vector3(0f, 0.12f, -0.27f), Vector3.one * 0.1f, null, ApeModel.BodyLayer, "Loot Bag").transform;
            }
            _bag.gameObject.SetActive(Count > 0);
            float s = 0.12f + Mathf.Min(Count, 8) * 0.03f;
            _bag.localScale = Vector3.one * s;
        }
    }
}
