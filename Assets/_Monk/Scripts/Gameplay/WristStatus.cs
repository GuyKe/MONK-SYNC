using UnityEngine;
using Monk.Locomotion;
using Monk.World;

namespace Monk.Gameplay
{
    /// <summary>Raise your left hand in front of you to see the time, health, food, water and energy.</summary>
    public class WristStatus : MonoBehaviour
    {
        public ArmLocomotion locomotion;
        public PlayerNeeds needs;
        public PlayerHealth health;

        private TextMesh _text;
        private string _flash;
        private float _flashUntil;

        private void Start()
        {
            var go = new GameObject("WristStatus");
            go.transform.SetParent(transform, false);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _text = go.AddComponent<TextMesh>();
            _text.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            _text.characterSize = 0.0045f;
            _text.fontSize = 64;
            _text.anchor = TextAnchor.LowerCenter;
            _text.alignment = TextAlignment.Center;
            _text.color = new Color(0.85f, 1f, 0.9f);
            if (needs != null) needs.Message += m => { _flash = m; _flashUntil = Time.time + 2f; };
        }

        private static string Bar(float v)
        {
            int n = Mathf.RoundToInt(Mathf.Clamp01(v) * 10f);
            return new string('|', n) + new string('.', 10 - n);
        }

        private void LateUpdate()
        {
            if (_text == null || locomotion == null || locomotion.leftVisual == null) return;
            Transform hand = locomotion.leftVisual, head = locomotion.head;

            Vector3 toHand = hand.position - head.position;
            bool visible = toHand.magnitude < 0.75f && Vector3.Dot(head.forward, toHand.normalized) > 0.55f;
            _text.gameObject.SetActive(visible);
            if (!visible) return;

            Vector3 pos = hand.position + Vector3.up * 0.1f;
            _text.transform.position = pos;
            _text.transform.rotation = Quaternion.LookRotation(pos - head.position);

            var cycle = DayNightCycle.Instance;
            string time = cycle != null ? cycle.ClockText + (cycle.IsNight ? "  NIGHT" : "  DAY") : "--:--";
            string line = _flash != null && Time.time < _flashUntil ? "\n" + _flash : "";
            _text.text = time +
                         (health != null ? "\nHEALTH " + Bar(health.Health / health.maxHealth) : "") +
                         (needs != null ? "\nFOOD   " + Bar(needs.hunger) + "\nWATER  " + Bar(needs.thirst) + "\nENERGY " + Bar(needs.energy) : "") + line;
        }
    }
}
