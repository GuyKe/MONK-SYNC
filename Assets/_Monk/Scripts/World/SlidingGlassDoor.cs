using UnityEngine;

namespace Monk.World
{
    /// <summary>A glass door that slides open when you come near and shuts again when you leave.</summary>
    public class SlidingGlassDoor : MonoBehaviour
    {
        public Transform left, right;
        public Vector3 axis = Vector3.right;     // the way the panels slide apart (world axis)
        public float slide = 1.3f;
        public float triggerDistance = 3.2f;

        private Vector3 _l0, _r0;
        private float _open;

        private void Start() { _l0 = left.position; _r0 = right.position; }

        private void Update()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 d = cam.transform.position - transform.position;
            bool near = new Vector2(d.x, d.z).magnitude < triggerDistance && Mathf.Abs(d.y) < 3f;
            _open = Mathf.MoveTowards(_open, near ? 1f : 0f, Time.deltaTime * 2.5f);
            left.position = _l0 - axis * (slide * _open);
            right.position = _r0 + axis * (slide * _open);
        }
    }
}
