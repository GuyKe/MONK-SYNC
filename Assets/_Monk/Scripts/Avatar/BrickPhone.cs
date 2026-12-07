using Monk.Core;
using UnityEngine;

namespace Monk.Avatar
{
    /// <summary>A heavy 90s brick phone: hold it to your ear and it rings (or screeches dial-up).</summary>
    public class BrickPhone : MonoBehaviour
    {
        private AudioSource _a;
        private float _cool;
        private bool _wasNear;

        private void Start()
        {
            _a = gameObject.AddComponent<AudioSource>();
            _a.spatialBlend = 1f; _a.minDistance = 0.5f; _a.maxDistance = 10f; _a.volume = 0.8f;
        }

        private void Update()
        {
            var cam = Camera.main;
            if (cam == null) return;
            bool near = Vector3.Distance(transform.position, cam.transform.position + cam.transform.right * 0.12f) < 0.25f || Vector3.Distance(transform.position, cam.transform.position - cam.transform.right * 0.12f) < 0.25f;
            if (near && !_wasNear && Time.time > _cool)
            {
                _a.clip = Random.value < 0.5f ? Sfx.Ringtone() : Sfx.DialUp();
                _a.Play(); _cool = Time.time + 3f;
            }
            if (!near && _a.isPlaying) _a.Stop();
            _wasNear = near;
        }
    }
}
