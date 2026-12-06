using Monk.Core;
using Monk.Monsters;
using UnityEngine;

namespace Monk.Game
{
    /// <summary>
    /// What it feels like to be hunted: a heartbeat that speeds up as a chasing monster gets close, controller pulses with each
    /// beat, and a red vignette made of four bars at the edges of your view.
    /// </summary>
    public class ThreatFeedback : MonoBehaviour
    {
        public Transform head;

        private AudioSource _beat;
        private Renderer[] _bars;
        private Material[] _mats;
        private float _next, _level;

        private void Start()
        {
            _beat = gameObject.AddComponent<AudioSource>();
            _beat.clip = Sfx.Heartbeat(); _beat.spatialBlend = 0f; _beat.volume = 0f; _beat.loop = false;
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            _bars = new Renderer[4]; _mats = new Material[4];
            Vector3[] pos = { new Vector3(0f, 0.2f, 0.3f), new Vector3(0f, -0.2f, 0.3f), new Vector3(-0.25f, 0f, 0.3f), new Vector3(0.25f, 0f, 0.3f) };
            Vector3[] scl = { new Vector3(0.7f, 0.12f, 1f), new Vector3(0.7f, 0.12f, 1f), new Vector3(0.12f, 0.7f, 1f), new Vector3(0.12f, 0.7f, 1f) };
            for (int i = 0; i < 4; i++)
            {
                var q = Shapes.Part(head, Shapes.Box(), null, pos[i], new Vector3(scl[i].x, scl[i].y, 0.002f), null, 0, "Vignette");
                _mats[i] = new Material(sh) { color = new Color(0.7f, 0f, 0f, 0f) };
                if (_mats[i].HasProperty("_Surface")) { _mats[i].SetFloat("_Surface", 1f); _mats[i].SetFloat("_Blend", 0f); _mats[i].SetFloat("_SrcBlend", 5f); _mats[i].SetFloat("_DstBlend", 10f); _mats[i].SetFloat("_ZWrite", 0f); _mats[i].EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); _mats[i].renderQueue = 4000; }
                _bars[i] = q.GetComponent<Renderer>();
                _bars[i].sharedMaterial = _mats[i];
                _bars[i].enabled = false;
            }
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            float threat = 0f;
            if (gm != null && gm.InGame && !gm.PlayerProtected)
                foreach (var m in MonsterAI.All)
                {
                    float d = Vector3.Distance(m.transform.position, head.position);
                    float t = m.Current == MonsterAI.State.Chase ? Mathf.Clamp01(1f - d / 32f) : Mathf.Clamp01(1f - d / 12f) * 0.4f;
                    threat = Mathf.Max(threat, t);
                }
            _level = Mathf.MoveTowards(_level, threat, Time.deltaTime * (threat > _level ? 1.5f : 0.5f));

            for (int i = 0; i < 4; i++)
            {
                var c = _mats[i].color; c.a = _level * 0.55f; _mats[i].color = c;
                _bars[i].enabled = _level > 0.05f;
            }
            if (_level > 0.08f && Time.time >= _next)
            {
                _beat.pitch = Mathf.Lerp(0.9f, 1.7f, _level);
                _beat.PlayOneShot(_beat.clip, Mathf.Lerp(0.15f, 0.9f, _level));
                Haptics.Both(Mathf.Lerp(0.1f, 0.5f, _level), 0.07f);
                _next = Time.time + Mathf.Lerp(1.1f, 0.4f, _level);
            }
        }
    }
}
