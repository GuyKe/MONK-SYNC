using Monk.Core;
using UnityEngine;

namespace Monk.World
{
    /// <summary>A damaged server rack: now and then it throws a flash of sparks (a small noise too).</summary>
    public class SparkRack : MonoBehaviour
    {
        public Renderer lamp;
        public Material hot, idle;
        private float _next, _off;

        private void Start() => _next = Time.time + Random.Range(2f, 10f);

        private void Update()
        {
            if (_off > 0f && Time.time > _off) { lamp.sharedMaterial = idle; _off = 0f; }
            if (Time.time < _next) return;
            _next = Time.time + Random.Range(3f, 12f);
            lamp.sharedMaterial = hot;
            _off = Time.time + 0.12f;
            AudioSource.PlayClipAtPoint(Sfx.Spark(), transform.position, 0.5f);
            Noise.Emit(transform.position, 0.12f, NoiseKind.Other);
        }
    }
}
