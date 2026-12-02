using Monk.Locomotion;
using UnityEngine;

namespace Monk.Gameplay
{
    /// <summary>The settings you can change from the main menu: volume and how hard your arms launch you. Saved on this device.</summary>
    public class GameSettings : MonoBehaviour
    {
        public ArmLocomotion locomotion;

        public static readonly float[] Volumes = { 0.25f, 0.5f, 0.75f, 1f };
        public static readonly float[] SpeedScales = { 0.7f, 1f, 1.4f };
        public static readonly string[] SpeedNames = { "SLOW", "NORMAL", "FAST" };

        public int VolumeIndex { get; private set; }
        public int SpeedIndex { get; private set; }

        private float _baseJump, _baseMax;

        private void Awake()
        {
            VolumeIndex = Mathf.Clamp(PlayerPrefs.GetInt("monk.set.volume", 3), 0, Volumes.Length - 1);
            SpeedIndex = Mathf.Clamp(PlayerPrefs.GetInt("monk.set.speed", 1), 0, SpeedScales.Length - 1);
        }

        private void Start()
        {
            if (locomotion != null && locomotion.profile != null)
            {
                // Work on a copy so the asset on disk is never changed by playing.
                locomotion.profile = Instantiate(locomotion.profile);
                _baseJump = locomotion.profile.jumpMultiplier;
                _baseMax = locomotion.profile.maxJumpSpeed;
            }
            Apply();
        }

        public string VolumeLabel => "VOLUME  " + Mathf.RoundToInt(Volumes[VolumeIndex] * 100f) + "%";
        public string SpeedLabel => "SPEED  " + SpeedNames[SpeedIndex];

        public void CycleVolume() { VolumeIndex = (VolumeIndex + 1) % Volumes.Length; Save(); }
        public void CycleSpeed() { SpeedIndex = (SpeedIndex + 1) % SpeedScales.Length; Save(); }

        private void Save()
        {
            PlayerPrefs.SetInt("monk.set.volume", VolumeIndex);
            PlayerPrefs.SetInt("monk.set.speed", SpeedIndex);
            PlayerPrefs.Save();
            Apply();
        }

        private void Apply()
        {
            AudioListener.volume = Volumes[VolumeIndex];
            if (locomotion != null && locomotion.profile != null && _baseJump > 0f)
            {
                locomotion.profile.jumpMultiplier = _baseJump * SpeedScales[SpeedIndex];
                locomotion.profile.maxJumpSpeed = _baseMax * SpeedScales[SpeedIndex];
            }
        }
    }
}
