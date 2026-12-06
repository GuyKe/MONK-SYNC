using UnityEngine;

namespace Monk.World
{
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
