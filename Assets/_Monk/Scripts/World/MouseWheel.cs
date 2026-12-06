using Monk.Core;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>The scroll wheel on the mouse: touch it to scroll the MonkTok feed to the next clip.</summary>
    public class MouseWheel : MonoBehaviour, IHandPressable
    {
        public RetroComputer computer;
        private float _next;
        public void Press(HandContactEvent e)
        {
            if (Time.time < _next) return;
            _next = Time.time + 0.5f;
            transform.Rotate(0f, 0f, 90f, Space.Self);
            computer?.Scroll(1);
        }
    }
}
