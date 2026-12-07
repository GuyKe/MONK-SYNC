using System;
using UnityEngine;

namespace Monk.Core
{
    /// <summary>The player's progress, saved on this device: coins, XP and level, owned and equipped cosmetics, fur colour.</summary>
    public static class Profile
    {
        public static event Action Changed;

        public static int Coins => PlayerPrefs.GetInt("monk.coins", 150);
        public static int Xp => PlayerPrefs.GetInt("monk.xp", 0);
        public static int Level => 1 + Mathf.FloorToInt(Mathf.Sqrt(Xp / 40f));
        public static int XpForLevel(int level) => Mathf.RoundToInt((level - 1) * (level - 1) * 40f);

        public static void AddCoins(int n) { PlayerPrefs.SetInt("monk.coins", Mathf.Max(0, Coins + n)); Save(); }
        public static bool Spend(int n) { if (Coins < n) return false; AddCoins(-n); return true; }
        public static void AddXp(int n) { PlayerPrefs.SetInt("monk.xp", Xp + n); Save(); }

        public static bool Owns(string id) => PlayerPrefs.GetInt("monk.own." + id, 0) == 1;
        public static void Grant(string id) { PlayerPrefs.SetInt("monk.own." + id, 1); Save(); }

        public static bool Flag(string name) => PlayerPrefs.GetInt("monk.flag." + name, 0) == 1;
        public static void SetFlag(string name) { if (Flag(name)) return; PlayerPrefs.SetInt("monk.flag." + name, 1); Save(); }

        public static string Equipped(string slot) => PlayerPrefs.GetString("monk.eq." + slot, "");
        public static void Equip(string slot, string id) { PlayerPrefs.SetString("monk.eq." + slot, id); Save(); }

        public static readonly Color[] FurColours =
        {
            // muted, worn and desaturated: dusty concrete, faded rubber, pale mannequin vinyl
            new Color(0.3f, 0.26f, 0.27f), new Color(0.55f, 0.5f, 0.42f), new Color(0.78f, 0.76f, 0.7f), new Color(0.36f, 0.4f, 0.36f),
            new Color(0.5f, 0.38f, 0.33f), new Color(0.34f, 0.38f, 0.44f), new Color(0.52f, 0.53f, 0.52f), new Color(0.42f, 0.46f, 0.38f),
            // special fur shaders (animated or glowing, see ApeAvatar): rainbow, glow, gold, shadow
            new Color(0.8f, 0.3f, 0.3f), new Color(0.2f, 0.9f, 0.7f), new Color(0.9f, 0.7f, 0.2f), new Color(0.06f, 0.04f, 0.1f),
        };
        public static readonly string[] FurNames = { "CHARCOAL", "DUST", "VINYL", "RUBBER", "FADED RUST", "SLATE", "CONCRETE", "MOLD", "RAINBOW", "GLOW", "GOLD", "SHADOW" };
        public static bool FurIsSpecial => FurIndex >= 8;
        public static int FurIndex => Mathf.Clamp(PlayerPrefs.GetInt("monk.fur", 0), 0, FurColours.Length - 1);
        public static void SetFur(int i) { PlayerPrefs.SetInt("monk.fur", i); Save(); }
        public static Color Fur => FurColours[FurIndex];

        // ----- daily quests -----
        private static string Today => DateTime.UtcNow.ToString("yyyyMMdd");
        public static int QuestProgress(int q) { Roll(); return PlayerPrefs.GetInt("monk.q" + q, 0); }
        public static void QuestAdd(int q, int n) { Roll(); PlayerPrefs.SetInt("monk.q" + q, PlayerPrefs.GetInt("monk.q" + q, 0) + n); Save(); }
        public static bool QuestClaimed(int q) { Roll(); return PlayerPrefs.GetInt("monk.qc" + q, 0) == 1; }
        public static void QuestClaim(int q) { PlayerPrefs.SetInt("monk.qc" + q, 1); Save(); }
        private static void Roll()
        {
            if (PlayerPrefs.GetString("monk.qday", "") == Today) return;
            PlayerPrefs.SetString("monk.qday", Today);
            for (int i = 0; i < 4; i++) { PlayerPrefs.SetInt("monk.q" + i, 0); PlayerPrefs.SetInt("monk.qc" + i, 0); }
        }

        private static void Save() { PlayerPrefs.Save(); Changed?.Invoke(); }
    }
}
