using System.Collections;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>
    /// A zipline. Touch the handle with a hand and it carries you along the cable to the far end.
    /// </summary>
    public class Zipline : MonoBehaviour, IHandPressable
    {
        public Vector3 from, to;
        public float speed = 10f;
        private bool _riding;

        public void Press(HandContactEvent e)
        {
            if (_riding || GameManager.Instance == null) return;
            StartCoroutine(Ride());
        }

        private IEnumerator Ride()
        {
            _riding = true;
            var loco = GameManager.Instance.Locomotion;
            Vector3 dir = (to - from).normalized;
            // the rider is pulled along the cable, hanging a little below it
            Vector3 hang = Vector3.down * 0.9f;
            Vector3 start = loco.head.position;
            float along = Mathf.Clamp(Vector3.Dot(start - from, dir), 0f, (to - from).magnitude);
            var audio = new GameObject("Zip Sound").AddComponent<AudioSource>();
            audio.clip = Sfx.Whoosh(); audio.loop = true; audio.volume = 0.5f; audio.Play();
            float length = (to - from).magnitude;
            while (along < length)
            {
                along += speed * Time.deltaTime;
                Vector3 want = from + dir * along + hang;
                loco.Shift(want - loco.head.position);
                loco.Launch(Vector3.zero);
                transform.position = from + dir * along;
                yield return null;
            }
            Destroy(audio.gameObject);
            loco.Launch(dir * speed * 0.7f);
            _riding = false;
            transform.position = from;
        }
    }
}
