using Monk.Core;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>A tin can (or anything light) you can slap across the room, stack into a pyramid, or hurl at friends.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CanProp : MonoBehaviour, IHandPressable
    {
        private Rigidbody _rb;
        private float _next;
        private void Awake() => _rb = GetComponent<Rigidbody>();

        public void Press(HandContactEvent e)
        {
            if (Time.time < _next) return;
            _next = Time.time + 0.1f;
            Vector3 dir = (-e.normal + Vector3.up * 0.25f).normalized;
            _rb.AddForceAtPosition(dir * Mathf.Clamp(e.speed, 1.5f, 10f) * _rb.mass, e.point, ForceMode.Impulse);
            AudioSource.PlayClipAtPoint(Sfx.Clank(), transform.position, 0.6f);
        }

        private void OnCollisionEnter(Collision c)
        {
            if (c.relativeVelocity.magnitude > 2.5f && Time.time > _next) { _next = Time.time + 0.15f; AudioSource.PlayClipAtPoint(Sfx.Clank(), transform.position, 0.4f); }
        }
    }
}
