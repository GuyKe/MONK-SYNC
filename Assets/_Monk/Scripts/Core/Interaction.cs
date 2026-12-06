using Monk.Locomotion;
using UnityEngine;

namespace Monk.Core
{
    /// <summary>Anything a hand can slap or touch: buttons, loot, glass, platforms. Put it on or above the collider.</summary>
    public interface IHandPressable
    {
        void Press(HandContactEvent contact);
    }

}
