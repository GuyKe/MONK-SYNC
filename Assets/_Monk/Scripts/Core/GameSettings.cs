using UnityEngine;

namespace Monk.Core
{
    /// <summary>The settings the physical switchboard in the safe room controls, saved on this device.</summary>
    public static class GameSettings
    {
        public static bool VoiceChat { get => PlayerPrefs.GetInt("monk.set.voice", 1) == 1; set { PlayerPrefs.SetInt("monk.set.voice", value ? 1 : 0); Changed?.Invoke(); } }
        public static bool VhsFilter { get => PlayerPrefs.GetInt("monk.set.vhs", 0) == 1; set { PlayerPrefs.SetInt("monk.set.vhs", value ? 1 : 0); Changed?.Invoke(); } }
        /// <summary>0 easy, 1 normal, 2 hard.</summary>
        public static int Difficulty { get => PlayerPrefs.GetInt("monk.set.diff", 1); set { PlayerPrefs.SetInt("monk.set.diff", Mathf.Clamp(value, 0, 2)); Changed?.Invoke(); } }
        public static string RoomCode { get => PlayerPrefs.GetString("monk.set.code", "0000"); set { PlayerPrefs.SetString("monk.set.code", value); Changed?.Invoke(); } }
        /// <summary>Which VHS tape (level) is in the deck. Only tape 0, the Courtyard, has a map so far.</summary>
        public static int Level { get => PlayerPrefs.GetInt("monk.set.level", 0); set { PlayerPrefs.SetInt("monk.set.level", value); Changed?.Invoke(); } }
        public static float AiSpeed => Difficulty == 0 ? 0.8f : Difficulty == 1 ? 1f : 1.25f;
        public static event System.Action Changed;
    }
}
