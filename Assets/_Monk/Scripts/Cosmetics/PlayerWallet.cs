using System;
using UnityEngine;

namespace Monk.Cosmetics
{
    /// <summary>Coins and the cosmetics you own, saved on this device. The first item of every category is free.</summary>
    public static class PlayerWallet
    {
        public const int StartingCoins = 300;
        public static event Action Changed;

        public static int Coins => PlayerPrefs.GetInt("monk.coins", StartingCoins);

        public static void Add(int amount)
        {
            PlayerPrefs.SetInt("monk.coins", Mathf.Max(0, Coins + amount));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static bool TrySpend(int amount)
        {
            if (Coins < amount) return false;
            Add(-amount);
            return true;
        }

        public static int PriceOf(CosmeticSlot slot, int index)
        {
            if (index == 0) return 0;
            switch (slot)
            {
                case CosmeticSlot.Hat: return 120;
                case CosmeticSlot.Visor: return 100;
                case CosmeticSlot.Badge: return 80;
                default: return 150;
            }
        }

        public static bool Owns(CosmeticSlot slot, int index) => index == 0 || PlayerPrefs.GetInt($"monk.own.{(int)slot}.{index}", 0) == 1;

        public static void Grant(CosmeticSlot slot, int index)
        {
            PlayerPrefs.SetInt($"monk.own.{(int)slot}.{index}", 1);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
