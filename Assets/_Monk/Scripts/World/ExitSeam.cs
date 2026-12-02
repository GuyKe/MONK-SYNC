using Monk.Gameplay;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>A stretch of Level 0's wall that is not really there. Walk into it and you fall out of the level.</summary>
    public class ExitSeam : MonoBehaviour
    {
        public ArmLocomotion locomotion;
        public float radius = 0.7f;

        private void Update()
        {
            if (locomotion == null || GameFlow.Instance == null || GameFlow.Current != GameFlow.Level.Zero) return;
            Vector3 d = locomotion.head.position - transform.position;
            if (new Vector2(d.x, d.z).magnitude < radius && Mathf.Abs(d.y) < 2.5f) GameFlow.Instance.LeaveLevelZero();
        }
    }
}
