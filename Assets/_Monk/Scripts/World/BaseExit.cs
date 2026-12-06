using System;
using Monk.Avatar;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>The base's main exit: a button opens the heavy blast door; inside the lift, a button takes you up to the Canopy.</summary>
    public class BaseExit : MonoBehaviour
    {
        public SlidingDoor door;
        public ActionButton outside, inside;
        private void Start()
        {
            outside.onPress = () => door.Toggle();
            inside.onPress = () => { door.Open(); GameManager.Instance?.GoTo(Zone.Hub); };
        }
    }
}
