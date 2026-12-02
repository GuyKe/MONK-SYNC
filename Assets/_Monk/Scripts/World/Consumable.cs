using System.Collections;
using Monk.Audio;
using Monk.Gameplay;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>Food or water in a house. Slap it to eat or drink. Small items vanish for a while and come back.</summary>
    public class Consumable : MonoBehaviour, IHandPressable
    {
        public enum Kind { Food, Water }

        public Kind kind;
        [Range(0f, 1f)] public float amount = 0.25f;
        [Tooltip("0 = never runs out (a fridge, a tap).")]
        public float respawnSeconds;

        private float _next;
        private bool _hidden;

        public void Press(HandContactEvent contact)
        {
            if (_hidden || Time.time < _next) return;
            _next = Time.time + 0.6f;

            var player = PlayerHealth.Instance;
            var needs = player != null ? player.GetComponent<PlayerNeeds>() : null;
            if (needs == null) return;

            bool used = kind == Kind.Food ? needs.Eat(amount) : needs.Drink(amount);
            if (!used) return;

            AudioSource.PlayClipAtPoint(kind == Kind.Food ? ProceduralAudio.Crunch() : ProceduralAudio.Gulp(), transform.position, 0.55f);
            HapticFeedback.Pulse(0.25f, 0.06f);
            if (respawnSeconds > 0f) StartCoroutine(Regrow());
        }

        private IEnumerator Regrow()
        {
            _hidden = true;
            SetVisible(false);
            yield return new WaitForSeconds(respawnSeconds);
            SetVisible(true);
            _hidden = false;
        }

        private void SetVisible(bool on)
        {
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = on;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = on;
        }
    }
}
