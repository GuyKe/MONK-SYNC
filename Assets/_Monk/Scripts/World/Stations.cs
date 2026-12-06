using System;
using Monk.Avatar;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>A button you touch with a hand.</summary>
    public class Pad : MonoBehaviour, IHandPressable
    {
        public Action onPress;
        private float _next;
        public void Press(HandContactEvent e)
        {
            if (Time.time < _next) return;
            _next = Time.time + 0.35f;
            AudioSource.PlayClipAtPoint(Sfx.Click(), transform.position, 0.8f);
            Haptics.Pulse(e.side == HandSide.Left ? UnityEngine.XR.XRNode.LeftHand : UnityEngine.XR.XRNode.RightHand, 0.4f, 0.05f);
            onPress?.Invoke();
        }
    }

    /// <summary>The wardrobe screen: step through cosmetics (they appear on you and in the mirror), buy or equip them.</summary>
    public class WardrobeStation : MonoBehaviour
    {
        public CosmeticLoadout loadout;
        public TextMesh screen;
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

        private void Step(int d)
        {
            int n = Cosmetics.OfSlot(Slots[_cat]).Count;
            _idx = ((_idx + d) % n + n) % n;
            Show();
        }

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
            screen.text = "COSMETICS WARDROBE\nCOINS " + Profile.Coins + "   LEVEL " + Profile.Level + "\n\n" + d.slot.ToString().ToUpperInvariant() + "\n" + d.name + "\n" + status +
                          (d.level > 1 ? "  (LV " + d.level + ")" : "") + (_note.Length > 0 ? "\n\n" + _note : "");
        }
    }

    /// <summary>The fur colour selector terminal.</summary>
    public class FurTerminal : MonoBehaviour
    {
        public TextMesh screen;
        public Pad padPrev, padNext;
        private void Start()
        {
            padPrev.onPress = () => { Profile.SetFur((Profile.FurIndex + Profile.FurColours.Length - 1) % Profile.FurColours.Length); };
            padNext.onPress = () => { Profile.SetFur((Profile.FurIndex + 1) % Profile.FurColours.Length); };
            Profile.Changed += Redraw;
            Redraw();
        }
        private void OnDestroy() => Profile.Changed -= Redraw;
        private void Redraw() { if (screen != null) screen.text = "FUR COLOUR\n\n" + Profile.FurNames[Profile.FurIndex] + "\n\n< >  to change"; }
    }

    /// <summary>The daily quest board.</summary>
    public class QuestBoard : MonoBehaviour
    {
        public TextMesh screen;
        public Pad[] claim = new Pad[4];

        public static readonly string[] Names = { "RECYCLE 3 LOOT", "SMASH 2 WINDOWS", "CROSS THE ABYSS", "FINISH THE COURSE" };
        public static readonly int[] Targets = { 3, 2, 1, 1 };
        public static readonly int[] Rewards = { 80, 60, 120, 40 };

        private void Start()
        {
            for (int i = 0; i < 4; i++)
            {
                int q = i;
                claim[i].onPress = () =>
                {
                    if (Profile.QuestProgress(q) >= Targets[q] && !Profile.QuestClaimed(q)) { Profile.QuestClaim(q); Profile.AddCoins(Rewards[q]); Profile.AddXp(Rewards[q] / 2); GameManager.Instance?.Notify("QUEST  +" + Rewards[q]); }
                };
            }
            Profile.Changed += Redraw;
            Redraw();
        }
        private void OnDestroy() => Profile.Changed -= Redraw;
        private void Redraw()
        {
            if (screen == null) return;
            string s = "DAILY QUESTS\n";
            for (int i = 0; i < 4; i++)
            {
                int p = Mathf.Min(Profile.QuestProgress(i), Targets[i]);
                s += "\n" + (i + 1) + ". " + Names[i] + "  " + p + "/" + Targets[i] + (Profile.QuestClaimed(i) ? "  DONE" : p >= Targets[i] ? "  CLAIM +" + Rewards[i] : "  +" + Rewards[i]);
            }
            screen.text = s;
        }
    }

    /// <summary>The lobby computer: pick a mode and a zone, start, and change comfort settings. Online rooms come later.</summary>
    public class LobbyComputer : MonoBehaviour
    {
        public TextMesh screen;
        public Pad padMode, padZone, padStart, padTurn, padBoundary, padMic, padLoot;

        private int _mode, _zone;
        private static readonly string[] ModeNames = { "ROAM & LOOT", "BE THE MONSTER", "INFECTION" };
        private static readonly Zone[] Zones = { Zone.Base, Zone.Mines };
        private static readonly string[] ZoneNames = { "RESEARCH BASE", "DEEP MINES" };
        private static readonly float[] MicLevels = { 0.5f, 1f, 1.6f };

        private void Start()
        {
            padMode.onPress = () => { _mode = (_mode + 1) % 3; Redraw(); };
            padZone.onPress = () => { _zone = (_zone + 1) % Zones.Length; Redraw(); };
            padStart.onPress = () => GameManager.Instance?.StartMode((Mode)_mode, Zones[_zone]);
            padLoot.onPress = () => GameManager.Instance?.GoTo(Zone.Base);
            padTurn.onPress = () => { ComfortSettings.Turn = (TurnMode)(((int)ComfortSettings.Turn + 1) % 4); Redraw(); };
            padBoundary.onPress = () => { ComfortSettings.BoundaryWarning = !ComfortSettings.BoundaryWarning; Redraw(); };
            padMic.onPress = () =>
            {
                int i = Array.FindIndex(MicLevels, v => Mathf.Approximately(v, ComfortSettings.MicSensitivity));
                ComfortSettings.MicSensitivity = MicLevels[(i + 1) % MicLevels.Length];
                var mic = FindFirstObjectByType<MicMonitor>();
                if (mic != null) mic.sensitivity = ComfortSettings.MicSensitivity;
                Redraw();
            };
            Redraw();
        }

        private void Update() { if (GameManager.Instance != null && GameManager.Instance.LastResult.Length > 0 && Time.frameCount % 30 == 0) Redraw(); }

        private void Redraw()
        {
            if (screen == null) return;
            var gm = GameManager.Instance;
            screen.text =
                "LOBBY COMPUTER\n" +
                "ROOM CODE  ----   (ONLINE LATER)\n\n" +
                "MODE  " + ModeNames[_mode] + "\n" +
                "ZONE  " + ZoneNames[_zone] + "\n\n" +
                "TURNING  " + ComfortSettings.Turn + "    BOUNDARY  " + (ComfortSettings.BoundaryWarning ? "ON" : "OFF") + "    MIC  x" + ComfortSettings.MicSensitivity + "\n" +
                "MUTE / REPORT  ONLINE LATER" +
                (gm != null && gm.LastResult.Length > 0 ? "\n\nLAST  " + gm.LastResult : "");
        }
    }
}

namespace Monk.World
{
    /// <summary>The base's main exit: a button opens the heavy blast door; inside the lift, a button takes you up to the Canopy.</summary>
    public class BaseExit : MonoBehaviour
    {
        public SlidingDoor door;
        public ActionButton outside, inside;
        private void Start()
        {
            outside.onPress = () => door.Toggle();
            inside.onPress = () => { door.Open(); GameManager.Instance?.GoTo(Zone.Hub); };
        }
    }
}

namespace Monk.World
{
    /// <summary>The finish pad of the warm-up parkour course.</summary>
    public class CourseFinish : MonoBehaviour
    {
        public ActionButton button;
        private void Start() => button.onPress = () => { Profile.QuestAdd(3, 1); GameManager.Instance?.Notify("COURSE COMPLETE"); Profile.AddCoins(10); };
    }
}
