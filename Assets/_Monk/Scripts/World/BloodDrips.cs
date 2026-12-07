using System.Collections.Generic;
using UnityEngine;

namespace Monk.World
{
    /// <summary>Sits on a blood particle system: every droplet that lands on something leaves a little spot of blood there.</summary>
    public class BloodDrips : MonoBehaviour
    {
        public float chance = 1f;
        private ParticleSystem _ps;
        private readonly List<ParticleCollisionEvent> _events = new List<ParticleCollisionEvent>();

        private void Awake() => _ps = GetComponent<ParticleSystem>();

        private void OnParticleCollision(GameObject other)
        {
            if (_ps == null) return;
            int n = _ps.GetCollisionEvents(other, _events);
            for (int i = 0; i < n; i++)
                if (Random.value <= chance) Gore.FloorSpot(_events[i].intersection, _events[i].normal);
        }
    }
}
