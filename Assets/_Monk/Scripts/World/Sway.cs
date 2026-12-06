using UnityEngine;

namespace Monk.World
{
    /// <summary>Rocks gently in the breeze: trees, banners, wind chimes, hanging lanterns.</summary>
    public class Sway : MonoBehaviour
    {
        public Vector3 axis = Vector3.forward;
        public float degrees = 4f, speed = 0.8f, gustiness = 0.5f;
        private Quaternion _home;
        private float _phase;
        private void Start() { _home = transform.localRotation; _phase = Random.value * 10f; }
        private void Update()
        {
            float t = Time.time * speed + _phase;
            float gust = 1f + gustiness * Mathf.Sin(t * 0.37f);
            transform.localRotation = _home * Quaternion.AngleAxis(Mathf.Sin(t) * degrees * gust, axis);
        }
    }
}
