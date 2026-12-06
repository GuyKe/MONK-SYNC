using System.Collections;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>Slides a door (up, by default). Used by the heavy blast door and the keycard door.</summary>
    public class SlidingDoor : MonoBehaviour
    {
        public Vector3 openOffset = new Vector3(0f, 3.6f, 0f);
        public float seconds = 1.6f;
        public bool IsOpen { get; private set; }
        private Vector3 _closed;
        private float _u;

        private void Start() => _closed = transform.position;
        public void Open() { if (!IsOpen) { IsOpen = true; AudioSource.PlayClipAtPoint(Sfx.Slam(), transform.position, 0.8f); Noise.Emit(transform.position, 0.5f, NoiseKind.Other); } }
        public void Toggle() { IsOpen = !IsOpen; AudioSource.PlayClipAtPoint(Sfx.Slam(), transform.position, 0.8f); }

        private void Update()
        {
            _u = Mathf.MoveTowards(_u, IsOpen ? 1f : 0f, Time.deltaTime / seconds);
            transform.position = _closed + openOffset * Mathf.SmoothStep(0f, 1f, _u);
        }
    }
}
