using Monk.Core;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>One digit of the private room code: slap the knob to step 0-9. (Rooms with friends come later.)</summary>
    public class CodeKnob : MonoBehaviour, IHandPressable
    {
        public int index;
        public ShapeText display;
        private float _next;

        private void Start() { Refresh(); GameSettings.Changed += Refresh; }
        private void OnDestroy() => GameSettings.Changed -= Refresh;

        private void Refresh()
        {
            string c = GameSettings.RoomCode.PadRight(4, '0');
            transform.localRotation = Quaternion.Euler(0f, 0f, (c[index] - '0') * 36f);
            if (display != null) display.Text = c;
        }

        public void Press(HandContactEvent e)
        {
            if (Time.time < _next) return;
            _next = Time.time + 0.25f;
            var c = GameSettings.RoomCode.PadRight(4, '0').ToCharArray();
            c[index] = (char)('0' + ((c[index] - '0' + 1) % 10));
            GameSettings.RoomCode = new string(c);
            AudioSource.PlayClipAtPoint(Sfx.Click(), transform.position, 0.9f);
        }
    }
}
