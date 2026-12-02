using Monk.Cosmetics;
using UnityEngine;

namespace Monk.Gameplay
{
    /// <summary>
    /// The screen in the cosmetics room. Step through suits, visors, hats and badges (each is tried on right away, so the
    /// mirror shows it), and buy what you like with coins. Leave without buying and you go back to what you own.
    /// </summary>
    public class CosmeticShop : MonoBehaviour
    {
        public AvatarCosmetics cosmetics;
        public TextMesh screen;
        public float leaveDistance = 14f;

        private static readonly CosmeticSlot[] Slots = { CosmeticSlot.Suit, CosmeticSlot.Visor, CosmeticSlot.Hat, CosmeticSlot.Badge };
        private int _cat, _idx;
        private readonly int[] _equipped = new int[4];
        private bool _ready;
        private string _note = "";
        private float _noteUntil;

        private CosmeticSlot Slot => Slots[_cat];

        private System.Collections.IEnumerator Start()
        {
            while (cosmetics == null || cosmetics.Mats == null) yield return null;   // wait until your saved look has loaded
            PlayerWallet.Changed += Redraw;
            for (int i = 0; i < 4; i++) _equipped[i] = cosmetics.Get(Slots[i]);
            _idx = _equipped[0];
            _ready = true;
            Redraw();
        }

        private void OnDestroy() => PlayerWallet.Changed -= Redraw;

        private void Update()
        {
            if (!_ready || Camera.main == null) return;
            if (Vector3.Distance(Camera.main.transform.position, transform.position) > leaveDistance)
                for (int i = 0; i < 4; i++)
                    if (cosmetics.Get(Slots[i]) != _equipped[i]) cosmetics.Set(Slots[i], _equipped[i]);   // you left without buying
            if (_note.Length > 0 && Time.time > _noteUntil) { _note = ""; Redraw(); }
        }

        public void NextCategory()
        {
            _cat = (_cat + 1) % Slots.Length;
            _idx = cosmetics.Get(Slot);
            Redraw();
        }

        public void Step(int d)
        {
            int n = CosmeticModels.Count(Slot);
            _idx = ((_idx + d) % n + n) % n;
            cosmetics.Set(Slot, _idx);   // try it on
            Redraw();
        }

        public void BuyOrEquip()
        {
            int price = PlayerWallet.PriceOf(Slot, _idx);
            if (PlayerWallet.Owns(Slot, _idx)) { _equipped[_cat] = _idx; cosmetics.Set(Slot, _idx); Say("EQUIPPED"); }
            else if (PlayerWallet.TrySpend(price)) { PlayerWallet.Grant(Slot, _idx); _equipped[_cat] = _idx; cosmetics.Set(Slot, _idx); Say("BOUGHT"); }
            else Say("NOT ENOUGH COINS");
            Redraw();
        }

        private void Say(string s) { _note = s; _noteUntil = Time.time + 2.5f; }

        private void Redraw()
        {
            if (screen == null) return;
            bool owned = PlayerWallet.Owns(Slot, _idx);
            string status = owned ? (_equipped[_cat] == _idx ? "EQUIPPED" : "OWNED") : PlayerWallet.PriceOf(Slot, _idx) + " COINS";
            screen.text =
                "COSMETICS SHOP\n" +
                "COINS: " + PlayerWallet.Coins + "\n\n" +
                Slot.ToString().ToUpperInvariant() + "  (" + (_idx + 1) + "/" + CosmeticModels.Count(Slot) + ")\n" +
                CosmeticModels.NameOf(Slot, _idx) + "\n" +
                status + (_note.Length > 0 ? "\n\n" + _note : "");
        }
    }
}
