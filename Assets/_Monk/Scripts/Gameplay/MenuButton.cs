using Monk.Audio;
using Monk.Locomotion;
using Monk.World;
using UnityEngine;

namespace Monk.Gameplay
{
    /// <summary>A button in the main menu or the gun shop. Point the laser at it and pull the trigger (or slap it).</summary>
    public class MenuButton : MonoBehaviour, IHandPressable
    {
        public enum Action { StartUnlimited, StartSurvival, Volume, Speed, BuyGun }

        public Action action;
        public int arg;
        public GameSettings settings;
        public GunShop shop;
        public TextMesh label;

        private float _next;
        private Vector3 _baseScale;

        private void Awake() => _baseScale = transform.localScale;
        private void Start() => Refresh();

        public void SetHover(bool on) => transform.localScale = _baseScale * (on ? 1.06f : 1f);

        public void Press(HandContactEvent contact) => Activate();

        public void Activate()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.4f;
            AudioSource.PlayClipAtPoint(ProceduralAudio.Click(), transform.position, 0.8f);
            HapticFeedback.Pulse(0.4f, 0.06f);
            switch (action)
            {
                case Action.StartUnlimited: GameFlow.Instance?.StartMode(GameFlow.Mode.Unlimited); break;
                case Action.StartSurvival: GameFlow.Instance?.StartMode(GameFlow.Mode.Survival); break;
                case Action.Volume: settings?.CycleVolume(); break;
                case Action.Speed: settings?.CycleSpeed(); break;
                case Action.BuyGun: shop?.Buy(arg); break;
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
