using System;
using Monk.Avatar;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>The blast door at the top of the drop-slide: a button opens it.</summary>
    public class BlastDoorControl : MonoBehaviour
    {
        public SlidingDoor door;
        public ActionButton button;
        private void Start() => button.onPress = () => door.Toggle();
    }
}
