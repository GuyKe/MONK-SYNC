using UnityEngine;

namespace Monk.World
{
    /// <summary>Christmas lights: each coloured string of bulbs switches between lit and dim at its own pace.</summary>
    public class TwinkleLights : MonoBehaviour
    {
        public Renderer[] strings;
        public Material[] lit;
        public Material dim;
        private float[] _next;
        private bool[] _on;

        private void Start()
        {
            _next = new float[strings.Length];
            _on = new bool[strings.Length];
            for (int i = 0; i < strings.Length; i++) { _next[i] = Random.Range(0f, 1.2f); _on[i] = true; }
        }

        private void Update()
        {
            for (int i = 0; i < strings.Length; i++)
            {
                if (strings[i] == null || Time.time < _next[i]) continue;
                _on[i] = !_on[i];
                _next[i] = Time.time + Random.Range(0.35f, 1.1f);
                strings[i].sharedMaterial = _on[i] ? lit[i % lit.Length] : dim;
            }
        }
    }
}
