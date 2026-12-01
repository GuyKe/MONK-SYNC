using UnityEngine;

namespace Monk.World
{
    /// <summary>Switches on the few night lights nearest the player once it gets dark (real lights are expensive on a headset).</summary>
    public class NightLightManager : MonoBehaviour
    {
        public Transform target;
        public int maxLit = 6;
        public float range = 60f;

        private float _timer;
        private NightLight[] _best;
        private float[] _bestD;

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = 0.25f;

            if (target == null)
            {
                var cam = Camera.main;
                if (cam == null) return;
                target = cam.transform;
            }

            float dark = DayNightCycle.Instance != null ? DayNightCycle.Instance.Darkness : 0f;
            if (_best == null) { _best = new NightLight[maxLit]; _bestD = new float[maxLit]; }

            if (dark < 0.15f)
            {
                foreach (var l in NightLight.All) l.Set(false, 0f);
                return;
            }

            for (int i = 0; i < maxLit; i++) { _best[i] = null; _bestD[i] = range * range; }
            foreach (var l in NightLight.All)
            {
                float d = (l.transform.position - target.position).sqrMagnitude;
                for (int i = 0; i < maxLit; i++)
                {
                    if (d >= _bestD[i]) continue;
                    for (int j = maxLit - 1; j > i; j--) { _best[j] = _best[j - 1]; _bestD[j] = _bestD[j - 1]; }
                    _best[i] = l; _bestD[i] = d;
                    break;
                }
            }

            float level = Mathf.Clamp01((dark - 0.15f) / 0.4f);
            foreach (var l in NightLight.All) l.Set(false, 0f);
            for (int i = 0; i < maxLit; i++) if (_best[i] != null) _best[i].Set(true, level);
        }
    }
}
