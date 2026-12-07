using Monk.Core;
using UnityEngine;

namespace Monk.World
{
    /// <summary>Binds a breaker-box lever to one of the game settings and keeps its label current.</summary>
    public class SettingsLever : MonoBehaviour
    {
        public enum Setting { VoiceChat, VhsFilter, AiDifficulty }
        public Setting setting;
        public Lever lever;
        public ShapeText label;
        private static readonly string[] Diff = { "EASY", "NORMAL", "HARD" };

        private void Start()
        {
            lever.Init(Value());
            lever.onChange = v => { Set(v); Refresh(); };
            Refresh();
        }

        private int Value() => setting == Setting.VoiceChat ? (GameSettings.VoiceChat ? 1 : 0) : setting == Setting.VhsFilter ? (GameSettings.VhsFilter ? 1 : 0) : GameSettings.Difficulty;

        private void Set(int v)
        {
            if (setting == Setting.VoiceChat) GameSettings.VoiceChat = v == 1;
            else if (setting == Setting.VhsFilter) GameSettings.VhsFilter = v == 1;
            else GameSettings.Difficulty = v;
        }

        private void Refresh()
        {
            if (label == null) return;
            int v = Value();
            label.Text = setting == Setting.VoiceChat ? "VOICE CHAT\n" + (v == 1 ? "ON" : "OFF")
                : setting == Setting.VhsFilter ? "VHS FILTER\n" + (v == 1 ? "ON" : "OFF")
                : "AI LEVEL\n" + Diff[Mathf.Clamp(v, 0, 2)];
        }
    }
}
