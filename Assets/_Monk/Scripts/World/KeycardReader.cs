using System.Collections;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>A reader beside a door: touch it with a keycard in your pocket and the door opens.</summary>
    public class KeycardReader : MonoBehaviour, IHandPressable
    {
        public SlidingDoor door;
        public Renderer lamp;
        public int color;
        private float _next;
        public void Press(HandContactEvent e)
        {
            if (Time.time < _next || door == null || door.IsOpen) return;
            _next = Time.time + 1f;
            if (Inventory.Instance != null && Inventory.Instance.UseKeycard(color))
            {
                door.Open();
                AudioSource.PlayClipAtPoint(Sfx.Beep(), transform.position, 1f);
                GameManager.Instance?.Notify("DOOR UNLOCKED");
                if (lamp != null) lamp.sharedMaterial = Mats.Emissive(new Color(0.2f, 1f, 0.3f), 3f);
            }
            else { AudioSource.PlayClipAtPoint(Sfx.Deny(), transform.position, 0.8f); GameManager.Instance?.Notify(Inventory.CardNames[color] + " KEYCARD NEEDED"); }
        }
    }
}
