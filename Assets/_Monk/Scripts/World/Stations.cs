using System;
using Monk.Avatar;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>A physical push-button you touch with a hand.</summary>
    public class Pad : MonoBehaviour, IHandPressable
    {
        public Action onPress;
        private float _next;
        private Vector3 _home;
        private void Awake() => _home = transform.position;
        public void Press(HandContactEvent e)
        {
            if (Time.time < _next) return;
            _next = Time.time + 0.35f;
            AudioSource.PlayClipAtPoint(Sfx.Click(), transform.position, 0.8f);
            Haptics.Pulse(e.side == HandSide.Left ? UnityEngine.XR.XRNode.LeftHand : UnityEngine.XR.XRNode.RightHand, 0.4f, 0.05f);
            onPress?.Invoke();
        }
    }

    /// <summary>The locker and mirror wall: step through cosmetics (they appear on you and in the mirror), buy or equip them.</summary>
    public class WardrobeStation : MonoBehaviour
    {
        public CosmeticLoadout loadout;
        public ShapeText screen;
        public Pad padCategory, padPrev, padNext, padBuy;

        private int _cat, _idx;
        private string _note = "";
        private float _noteUntil;
        private static readonly CosSlot[] Slots = { CosSlot.Head, CosSlot.Face, CosSlot.Chest, CosSlot.Wrist, CosSlot.Tool };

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
            string status = Cosmetics.Owned(d) ? (Profile.Equipped(d.slot.ToString()) == d.id ? "EQUIPPED" : "OWNED") : d.price + " COINS";
            screen.Text = "LOCKER\nCOINS " + Profile.Coins + "  LV " + Profile.Level + "\n\n" + d.slot.ToString().ToUpperInvariant() + "\n" + d.name + "\n" + status +
                          (d.level > 1 ? "  (LV " + d.level + ")" : "") + (_note.Length > 0 ? "\n\n" + _note : "");
        }
    }

    /// <summary>The fur colour selector, on the locker wall.</summary>
    public class FurTerminal : MonoBehaviour
    {
        public ShapeText screen;
        public Pad padPrev, padNext;
        private void Start()
        {
            padPrev.onPress = () => Profile.SetFur((Profile.FurIndex + Profile.FurColours.Length - 1) % Profile.FurColours.Length);
            padNext.onPress = () => Profile.SetFur((Profile.FurIndex + 1) % Profile.FurColours.Length);
            Profile.Changed += Redraw;
            Redraw();
        }
        private void OnDestroy() => Profile.Changed -= Redraw;
        private void Redraw() { if (screen != null) screen.Text = "FUR COLOUR\n\n" + Profile.FurNames[Profile.FurIndex]; }
    }

    /// <summary>The lobby terminal: physical push-buttons to pick a game mode and a zone, see who is here, set the room's privacy and start.</summary>
    public class LobbyTerminal : MonoBehaviour
    {
        public ShapeText screen;
        public Pad padMode, padZone, padPrivacy, padStart;

        private int _mode, _zone;
        private bool _private;
        private static readonly string[] ModeNames = { "ROAM + LOOT", "BE THE MONSTER", "INFECTION" };
        private static readonly Zone[] Zones = { Zone.Labs, Zone.Excavation };
        private static readonly string[] ZoneNames = { "CONTAINMENT LABS", "DEEP SHAFTS" };

        private void Start()
        {
            padMode.onPress = () => { _mode = (_mode + 1) % 3; Redraw(); };
            padZone.onPress = () => { _zone = (_zone + 1) % Zones.Length; Redraw(); };
            padPrivacy.onPress = () => { _private = !_private; Redraw(); };
            padStart.onPress = () => GameManager.Instance?.StartMode((Mode)_mode, Zones[_zone]);
            Redraw();
        }

        private void Update() { if (GameManager.Instance != null && GameManager.Instance.LastResult.Length > 0 && Time.frameCount % 45 == 0) Redraw(); }

        private void Redraw()
        {
            if (screen == null) return;
            var gm = GameManager.Instance;
            screen.Text = "LOBBY TERMINAL\n" +
                          "ROOM  " + (_private ? "PRIVATE" : "PUBLIC") + "  CODE ----\n" +
                          "PLAYERS  1  (YOU)  ONLINE LATER\n\n" +
                          "VOTE  " + ModeNames[_mode] + "\n" +
                          "ZONE  " + ZoneNames[_zone] +
                          (gm != null && gm.LastResult.Length > 0 ? "\n\nLAST  " + gm.LastResult : "");
        }
    }

    /// <summary>The lift between the atrium and Outpost Zero: a button calls it, another inside takes you up.</summary>
    public class LiftExit : MonoBehaviour
    {
        public SlidingDoor door;
        public ActionButton outside, inside;
        private void Start()
        {
            outside.onPress = () => door.Toggle();
            inside.onPress = () => { door.Open(); GameManager.Instance?.GoTo(Zone.Outpost); };
        }
    }

    /// <summary>The blast door at the top of the drop-slide: a button opens it.</summary>
    public class BlastDoorControl : MonoBehaviour
    {
        public SlidingDoor door;
        public ActionButton button;
        private void Start() => button.onPress = () => door.Toggle();
    }
}
