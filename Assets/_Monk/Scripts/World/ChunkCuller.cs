using UnityEngine;

namespace Monk.World
{
    /// <summary>Big zones are built in chunks. Only the chunks near you stay switched on (renderers, colliders, lights).</summary>
    public class ChunkCuller : MonoBehaviour
    {
        public Transform target;
        public float radius = 70f, hysteresis = 12f, blockSize = 32f;
        public GameObject[] blocks;
        public Vector3[] centers;

        private bool[] _on;
        private float _timer;

        private void Start()
        {
            _on = new bool[blocks.Length];
            for (int i = 0; i < blocks.Length; i++) _on[i] = blocks[i] != null && blocks[i].activeSelf;
            Refresh(true);
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = 0.25f;
            Refresh(false);
        }

        private void Refresh(bool force)
        {
            if (target == null) return;
            Vector3 p = target.position;
            float reach = blockSize * 0.71f;
            for (int i = 0; i < blocks.Length; i++)
            {
                if (blocks[i] == null) continue;
                Vector3 d = p - centers[i];
                float dist = new Vector2(d.x, d.z).magnitude;
                bool near = Mathf.Abs(d.y) < 22f;
                bool want = near && (_on[i] ? dist < radius + hysteresis + reach : dist < radius + reach);
                if (force || want != _on[i]) { _on[i] = want; blocks[i].SetActive(want); }
            }
        }
    }

    /// <summary>A flickering fluorescent panel: swaps between a lit and a dark material at random.</summary>
    public class FlickerLight : MonoBehaviour
    {
        public Renderer panel;
        public Material on, off;
        public float chance = 0.4f;
        private float _next;
        private bool _isOn = true;
        private void Update()
        {
            if (Time.time < _next) return;
            _next = Time.time + (_isOn ? Random.Range(1f, 6f) : Random.Range(0.04f, 0.2f));
            if (_isOn && Random.value > chance) { _next = Time.time + Random.Range(1f, 4f); return; }
            _isOn = !_isOn;
            panel.sharedMaterial = _isOn ? on : off;
        }
    }
}
