using System;
using Monk.Avatar;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>The lift between the atrium and Outpost Zero: a button calls it, another inside takes you up.</summary>
    public class LiftExit : MonoBehaviour
    {
        public SlidingDoor door;
        public ActionButton outside, inside;
        private void Start()
        {
            outside.onPress = () => door.Toggle();
            inside.onPress = () => { door.Open(); GameManager.Instance?.GoTo(Zone.Outpost); };
        }
    }
}
