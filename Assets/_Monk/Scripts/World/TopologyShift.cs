using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>
    /// Level 0 is not a normal space. Pairs of far-apart doorways are secretly linked: step through one and you come out
    /// through the other, still walking the same way, in a room that looks just like the one you left.
    /// </summary>
    public class TopologyShift : MonoBehaviour
    {
        public ArmLocomotion locomotion;
        public Vector3[] a, b;        // the two ends of each link, in the middle of the doorway at floor level
        public bool[] alongX;         // the wall runs along X, so you pass through it along Z
        public float[] halfWidth;

        private float _cooldown;

        private void Update()
        {
            if (locomotion == null || a == null) return;
            if (_cooldown > 0f) { _cooldown -= Time.deltaTime; return; }
            Vector3 head = locomotion.head.position;
            for (int i = 0; i < a.Length; i++)
            {
                if (Check(i, a[i], b[i], head)) return;
                if (Check(i, b[i], a[i], head, true)) return;
            }
        }

        private bool Check(int i, Vector3 here, Vector3 there, Vector3 head, bool second = false)
        {
            Vector3 normal = alongX[i] ? Vector3.forward : Vector3.right;
            Vector3 tangent = alongX[i] ? Vector3.right : Vector3.forward;
            Vector3 rel = head - here;
            float s = Vector3.Dot(rel, normal), lat = Vector3.Dot(rel, tangent);
            int idx = i * 2 + (second ? 1 : 0);
            if (_ids == null) _ids = new int[a.Length * 2];
            if (Mathf.Abs(lat) > halfWidth[i] || Mathf.Abs(rel.y) > 3f || Mathf.Abs(s) > 1.2f) { _ids[idx] = 0; return false; }
            int side = s >= 0f ? 1 : -1;
            int last = _ids[idx];
            _ids[idx] = side;
            if (last == 0 || last == side) return false;

            // Crossed the doorway going from 'last' side to 'side': come out of the other one, still going that way.
            Vector3 target = there + tangent * lat + normal * (side * 0.8f);
            target.y = there.y + rel.y;
            locomotion.Teleport(target);
            _cooldown = 1f;
            for (int k = 0; k < _ids.Length; k++) _ids[k] = 0;
            return true;
        }

        private int[] _ids;
    }
}
