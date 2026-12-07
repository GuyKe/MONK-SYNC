using Monk.Game;
using UnityEngine;

namespace Monk.World
{
    /// <summary>
    /// Makes a repeating map endless: when you walk further than 'limit' from the centre along 'axis', you are quietly moved back by
    /// 'shift' (a whole number of the map's repeat length), so the scenery looks identical and the corridor never ends.
    /// </summary>
    public class EndlessWrap : MonoBehaviour
    {
        public Vector3 centre;
        public Vector3 axis = Vector3.forward;
        public float limit = 36f, shift = 48f;
        public float activeRadius = 100f;      // only while you are in this map

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.locomotion == null || gm.Head == null) return;
            Vector3 p = gm.Head.position - centre;
            if (new Vector2(p.x, p.z).magnitude > activeRadius + limit || Mathf.Abs(p.y) > 60f) return;
            float d = Vector3.Dot(p, axis);
            if (d > limit) gm.locomotion.ShiftRig(-axis * shift);
            else if (d < -limit) gm.locomotion.ShiftRig(axis * shift);
        }
    }
}
