using System;
using Monk.Avatar;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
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
}
