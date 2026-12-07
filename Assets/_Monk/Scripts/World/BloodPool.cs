using UnityEngine;

namespace Monk.World
{
    /// <summary>A pool of blood that spreads out over a few seconds.</summary>
    public class BloodPool : MonoBehaviour
    {
        public float radius = 1.2f;
        public float seconds = 5f;
        private float _t;

        private void Update()
        {
            _t += Time.deltaTime;
            float k = Mathf.Sqrt(Mathf.Clamp01(_t / seconds));
            transform.localScale = new Vector3(radius * 2f * k, 0.01f, radius * 2f * k);
            if (_t > 90f) Destroy(gameObject);
        }
    }
}
