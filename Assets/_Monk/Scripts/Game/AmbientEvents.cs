using Monk.Core;
using UnityEngine;

namespace Monk.Game
{
    /// <summary>The facility makes noises: metal groans, distant thuds and clanks, something far off. They are only sounds (not noise events), but they keep you on edge.</summary>
    public class AmbientEvents : MonoBehaviour
    {
        public Transform head;
        private float _next;

        private void Start() => _next = Time.time + 8f;

        private void Update()
        {
            var gm = GameManager.Instance;
            if (head == null || gm == null || Time.time < _next) return;
            _next = Time.time + Random.Range(14f, 34f);
            if (gm.CurrentZone == Zone.Outpost) { if (Random.value < 0.7f) return; }   // the lobby is calm
            Vector2 ring = Random.insideUnitCircle.normalized * Random.Range(10f, 28f);
            Vector3 pos = head.position + new Vector3(ring.x, Random.Range(-2f, 4f), ring.y);
            AudioClip clip; float vol;
            float r = Random.value;
            if (r < 0.34f) { clip = Sfx.Groan(); vol = 0.5f; }
            else if (r < 0.62f) { clip = Sfx.Clank2(); vol = 0.4f; }
            else if (r < 0.82f) { clip = Sfx.Thud(); vol = 0.6f; }
            else { clip = Sfx.Growl(); vol = 0.18f; }
            AudioSource.PlayClipAtPoint(clip, pos, vol);
        }
    }
}
