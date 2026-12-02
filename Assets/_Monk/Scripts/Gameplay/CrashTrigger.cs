using Monk.Locomotion;
using Monk.World;
using UnityEngine;

namespace Monk.Gameplay
{
    /// <summary>Touch it and the game appears to crash. Used by the pink-and-black error block and the button on the roof.</summary>
    public class CrashTrigger : MonoBehaviour, IHandPressable
    {
        public void Press(HandContactEvent contact)
        {
            if (GameFlow.Instance != null) GameFlow.Instance.TriggerCrash();
        }
    }
}
