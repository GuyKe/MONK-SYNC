using Monk.Locomotion;
using UnityEngine;
using UnityEngine.XR;

namespace Monk.Game
{
    public enum TurnMode { Snap30, Snap45, Smooth, Off }

    /// <summary>Comfort options, saved on this device.</summary>
    public static class ComfortSettings
    {
        public static TurnMode Turn { get => (TurnMode)PlayerPrefs.GetInt("monk.turn", 0); set => PlayerPrefs.SetInt("monk.turn", (int)value); }
        public static bool BoundaryWarning { get => PlayerPrefs.GetInt("monk.boundary", 1) == 1; set => PlayerPrefs.SetInt("monk.boundary", value ? 1 : 0); }
        public static float MicSensitivity { get => PlayerPrefs.GetFloat("monk.mic", 1f); set => PlayerPrefs.SetFloat("monk.mic", value); }
    }


}
