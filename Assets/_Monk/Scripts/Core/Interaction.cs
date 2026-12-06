using Monk.Locomotion;
using UnityEngine;

namespace Monk.Core
{
    /// <summary>Anything a hand can slap or touch: buttons, loot, glass, platforms. Put it on or above the collider.</summary>
    public interface IHandPressable
    {
        void Press(HandContactEvent contact);
    }

    /// <summary>Forwards hand contacts (from the locomotion) to whatever IHandPressable was touched.</summary>
    public class HandInteractor : MonoBehaviour
    {
        public ArmLocomotion locomotion;
        private void OnEnable() { if (locomotion != null) locomotion.HandContacted += OnContact; }
        private void OnDisable() { if (locomotion != null) locomotion.HandContacted -= OnContact; }

        private void OnContact(HandContactEvent e)
        {
            if (e.collider == null) return;
            foreach (var p in e.collider.GetComponentsInParent<IHandPressable>()) p.Press(e);
        }
    }
}
