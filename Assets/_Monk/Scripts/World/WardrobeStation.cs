using System;
using Monk.Avatar;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>The locker and mirror wall: step through cosmetics (they appear on you and in the mirror), buy or equip them.</summary>
    public class WardrobeStation : MonoBehaviour
    {
        public CosmeticLoadout loadout;
        public ShapeText screen;
        public Pad padCategory, padPrev, padNext, padBuy;

        private int _cat, _idx;
        private string _note = "";
        private float _noteUntil;
        private static readonly CosSlot[] Slots = { CosSlot.Head, CosSlot.Face, CosSlot.Chest, CosSlot.Torso, CosSlot.Wrist, CosSlot.Tool, CosSlot.Fingers };

        private void Start()
        {
            padCategory.onPress = () => { _cat = (_cat + 1) % Slots.Length; _idx = 0; Show(); };
            padPrev.onPress = () => Step(-1);
            padNext.onPress = () => Step(1);
            padBuy.onPress = Buy;
            Profile.Changed += Redraw;
            Redraw();
        }

        private void OnDestroy() => Profile.Changed -= Redraw;
        private CosDef Current { get { var l = Cosmetics.OfSlot(Slots[_cat]); return l[Mathf.Clamp(_idx, 0, l.Count - 1)]; } }
        private void Step(int d) { int n = Cosmetics.OfSlot(Slots[_cat]).Count; _idx = ((_idx + d) % n + n) % n; Show(); }
        private void Show() { loadout.Preview(Current); Redraw(); }

        private void Buy()
        {
            var d = Current;
            if (Profile.Level < d.level) _note = "NEEDS LEVEL " + d.level;
            else if (Cosmetics.Owned(d)) { Profile.Equip(d.slot.ToString(), d.id); _note = "EQUIPPED"; }
            else if (d.collectible) _note = "FIND IT IN THE BACKROOMS";
            else if (Profile.Spend(d.price)) { Profile.Grant(d.id); Profile.Equip(d.slot.ToString(), d.id); _note = "BOUGHT"; }
            else _note = "NOT ENOUGH COINS";
            _noteUntil = Time.time + 2.5f;
            Redraw();
        }

        private void Update() { if (_note.Length > 0 && Time.time > _noteUntil) { _note = ""; Redraw(); } }

        private void Redraw()
        {
            if (screen == null) return;
            var d = Current;
            string status = Cosmetics.Owned(d) ? (Profile.Equipped(d.slot.ToString()) == d.id ? "EQUIPPED" : "OWNED") : d.collectible ? "FIND IT" : d.price + " COINS";
            screen.Text = "LOCKER\nCOINS " + Profile.Coins + "  LV " + Profile.Level + "\n\n" + d.slot.ToString().ToUpperInvariant() + "\n" + d.name + "\n" + status +
                          (d.level > 1 ? "  (LV " + d.level + ")" : "") + (_note.Length > 0 ? "\n\n" + _note : "");
        }
    }
}
