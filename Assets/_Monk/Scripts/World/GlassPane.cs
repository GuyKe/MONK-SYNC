using System.Collections;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>A window you can smash through: hit it hard with a hand. It is loud: every monster nearby hears it.</summary>
    public class GlassPane : MonoBehaviour, IHandPressable
    {
        public float breakSpeed = 2.4f;
        private bool _broken;

        public void Press(HandContactEvent e)
        {
            if (_broken || e.speed < breakSpeed) return;
            _broken = true;
            Vector3 c = transform.position;
            AudioSource.PlayClipAtPoint(Sfx.Glass(), c, 1f);
            Noise.Emit(c, 1f, NoiseKind.Glass);
            Haptics.Both(0.9f, 0.2f);
            Core.Profile.QuestAdd(1, 1);
            var cubes = Shapes.Box();
            var mat = Mats.Lit(new Color(0.6f, 0.85f, 0.95f, 1f), 0.9f, 0f, null, "shard");
            Vector3 size = transform.localScale;
            for (int i = 0; i < 16; i++)
            {
                var s = Shapes.Part(null, cubes, mat, c + new Vector3(Random.Range(-0.5f, 0.5f) * size.x, Random.Range(-0.5f, 0.5f) * size.y, 0f), Vector3.one * Random.Range(0.08f, 0.2f), new Vector3(Random.value * 360f, Random.value * 360f, 0f));
                s.AddComponent<Shard>().velocity = (e.normal * -1f + Random.insideUnitSphere * 0.8f) * 2.5f;
            }
            Destroy(gameObject);
        }
    }
}
