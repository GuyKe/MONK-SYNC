using UnityEngine;

namespace Monk.Gameplay
{
    /// <summary>A box of ammunition. Walk over it (or reach for it) to restock every gun you own.</summary>
    public class AmmoPickup : MonoBehaviour
    {
        public float magazines = 1f;
        public float radius = 1.3f;

        private float _t;

        private void Update()
        {
            _t -= Time.deltaTime;
            if (_t > 0f) return;
            _t = 0.1f;
            var cam = Camera.main;
            if (cam == null || Gun.Instance == null) return;
            Vector3 d = cam.transform.position - transform.position;
            if (new Vector2(d.x, d.z).magnitude < radius && d.y < 2.2f && d.y > -1.5f)
            {
                Gun.Instance.AddAmmo(magazines);
                AudioSource.PlayClipAtPoint(Monk.Audio.ProceduralAudio.Click(), transform.position, 0.7f);
                gameObject.SetActive(false);
            }
        }
    }
}
