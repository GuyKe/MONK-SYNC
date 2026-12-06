using System;
using Monk.Avatar;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>The finish pad of the warm-up parkour course.</summary>
    public class CourseFinish : MonoBehaviour
    {
        public ActionButton button;
        private void Start() => button.onPress = () => { Profile.QuestAdd(3, 1); GameManager.Instance?.Notify("COURSE COMPLETE"); Profile.AddCoins(10); };
    }
}
