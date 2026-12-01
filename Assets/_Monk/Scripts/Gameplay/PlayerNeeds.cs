using System;
using UnityEngine;

namespace Monk.Gameplay
{
    /// <summary>
    /// Hunger, thirst and energy. They drain slowly; eat and drink in the houses and sleep in a bed.
    /// Starving or dehydrated hurts, and you recover health while fed and watered.
    /// </summary>
    public class PlayerNeeds : MonoBehaviour
    {
        public PlayerHealth health;
        [Range(0f, 1f)] public float hunger = 0.85f, thirst = 0.85f, energy = 0.9f;
        [Tooltip("Real seconds for each need to drain from full to empty.")]
        public float hungerSeconds = 1500f, thirstSeconds = 1000f, energySeconds = 2400f;
        public float starveDamagePerSecond = 1.5f;
        public float regenPerSecond = 1f;

        public event Action<string> Message;

        private void OnEnable()
        {
            if (health != null) health.Died += OnDied;
        }

        private void OnDisable()
        {
            if (health != null) health.Died -= OnDied;
        }

        private void OnDied(string cause)
        {
            hunger = thirst = 0.7f;
            energy = Mathf.Max(energy, 0.7f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            hunger = Mathf.Max(0f, hunger - dt / hungerSeconds);
            thirst = Mathf.Max(0f, thirst - dt / thirstSeconds);
            energy = Mathf.Max(0f, energy - dt / energySeconds);

            if (health == null) return;
            if (hunger <= 0f || thirst <= 0f) health.Damage(starveDamagePerSecond * dt, hunger <= 0f ? "Starved" : "Dehydrated");
            else if (hunger > 0.25f && thirst > 0.25f) health.Heal(regenPerSecond * dt);
        }

        public bool Eat(float amount)
        {
            if (hunger > 0.97f) { Message?.Invoke("NOT HUNGRY"); return false; }
            hunger = Mathf.Min(1f, hunger + amount);
            Message?.Invoke("ATE  +" + Mathf.RoundToInt(amount * 100f));
            return true;
        }

        public bool Drink(float amount)
        {
            if (thirst > 0.97f) { Message?.Invoke("NOT THIRSTY"); return false; }
            thirst = Mathf.Min(1f, thirst + amount);
            Message?.Invoke("DRANK  +" + Mathf.RoundToInt(amount * 100f));
            return true;
        }

        public void Rest()
        {
            energy = 1f;
            Message?.Invoke("RESTED");
        }
    }
}
