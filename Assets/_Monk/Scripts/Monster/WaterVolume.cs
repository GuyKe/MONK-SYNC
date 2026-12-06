using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.Monsters
{
    /// <summary>
    /// Murky water. Falling in splashes loudly, and an aquatic predator rapidly closes in on every splash. Climb out
    /// quickly: push off the walls and the platforms.
    /// </summary>
    public class WaterVolume : MonoBehaviour
    {
        public Bounds area;           // world-space; the top face is the surface
        public AquaticPredator predator;

        public bool PlayerInWater { get; private set; }
        public Vector3 LastSplash { get; private set; }
        public float SplashTime { get; private set; } = -99f;

        private float _thrash;

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.InGame) { PlayerInWater = false; return; }
            Vector3 p = gm.Locomotion.BodyPosition;
            bool inside = area.Contains(new Vector3(p.x, area.center.y, p.z)) && p.y < area.max.y;
            if (inside && !PlayerInWater) Splash(p, 1f);
            if (inside && Time.time > _thrash && gm.Locomotion.Velocity.magnitude > 1.5f) { _thrash = Time.time + 1.2f; Splash(p, 0.7f); }
            PlayerInWater = inside;
        }

        private void Splash(Vector3 p, float loud)
        {
            LastSplash = new Vector3(p.x, area.max.y, p.z);
            SplashTime = Time.time;
            AudioSource.PlayClipAtPoint(Sfx.Splash(), LastSplash, 0.9f);
            Noise.Emit(LastSplash, loud, NoiseKind.Splash);
            Haptics.Both(0.7f, 0.15f);
        }
    }
}
