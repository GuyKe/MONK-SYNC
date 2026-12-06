using System;
using Monk.Avatar;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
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
