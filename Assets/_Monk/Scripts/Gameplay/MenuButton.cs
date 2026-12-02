using Monk.Audio;
using Monk.Locomotion;
using Monk.World;
using UnityEngine;

namespace Monk.Gameplay
{
    /// <summary>A big button in the main-menu room. Slap it with a hand.</summary>
    public class MenuButton : MonoBehaviour, IHandPressable
    {
        public enum Action { Play, ToggleSettings, Volume, Speed }

        public Action action;
        public GameSettings settings;
        public GameObject settingsPanel;
        public TextMesh label;

        private float _next;

        private void Start() => Refresh();

        public void Press(HandContactEvent contact)
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.6f;
            AudioSource.PlayClipAtPoint(ProceduralAudio.Click(), transform.position, 0.8f);
            HapticFeedback.Pulse(0.4f, 0.06f);
            switch (action)
            {
                case Action.Play: if (GameFlow.Instance != null) GameFlow.Instance.StartGame(); break;
                case Action.ToggleSettings: if (settingsPanel != null) settingsPanel.SetActive(!settingsPanel.activeSelf); break;
                case Action.Volume: settings?.CycleVolume(); break;
                case Action.Speed: settings?.CycleSpeed(); break;
            }
            Refresh();
        }

        private void Refresh()
        {
            if (label == null || settings == null) return;
            if (action == Action.Volume) label.text = settings.VolumeLabel;
            else if (action == Action.Speed) label.text = settings.SpeedLabel;
        }
    }
}
