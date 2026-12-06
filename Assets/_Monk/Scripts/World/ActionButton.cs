using System.Collections;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>A button that does something when touched (opens the blast door, calls the lift, ...).</summary>
    public class ActionButton : MonoBehaviour, IHandPressable
    {
        public System.Action onPress;
        public float cooldown = 1f;
        private float _next;
        public void Press(HandContactEvent e)
        {
            if (Time.time < _next) return;
            _next = Time.time + cooldown;
            AudioSource.PlayClipAtPoint(Sfx.Click(), transform.position, 0.8f);
            Haptics.Both(0.35f, 0.05f);
            onPress?.Invoke();
        }
    }
}
