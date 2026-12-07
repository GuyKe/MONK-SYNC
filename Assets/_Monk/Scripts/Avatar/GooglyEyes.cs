using UnityEngine;

namespace Monk.Avatar
{
    /// <summary>Oversized googly eyes: the black pupils rattle around inside the white eyes whenever you move fast.</summary>
    public class GooglyEyes : MonoBehaviour
    {
        public Transform[] pupils;
        public float range = 0.03f;
        private Vector3 _last;
        private Vector3[] _off, _vel;

        private void Start() { _last = transform.position; _off = new Vector3[pupils.Length]; _vel = new Vector3[pupils.Length]; }

        private void Update()
        {
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 accel = Vector3.ClampMagnitude((transform.position - _last) / dt, 6f);
            _last = transform.position;
            Vector3 local = transform.InverseTransformDirection(accel) * 0.02f;
            for (int i = 0; i < pupils.Length; i++)
            {
                if (pupils[i] == null) continue;
                // a damped spring pulled by gravity and shaken by motion
                Vector3 force = -_off[i] * 120f - _vel[i] * 7f + new Vector3(-local.x, -local.y - 0.35f, 0f) * 40f * (i % 2 == 0 ? 1f : 0.85f);
                _vel[i] += force * dt;
                _off[i] += _vel[i] * dt;
                _off[i] = Vector3.ClampMagnitude(new Vector3(_off[i].x, _off[i].y, 0f), range);
                pupils[i].localPosition = new Vector3(_off[i].x, _off[i].y, pupils[i].localPosition.z);
            }
        }
    }
}
