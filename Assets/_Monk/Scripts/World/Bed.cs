using System.Collections;
using Monk.Audio;
using Monk.Gameplay;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>A bed. Slap it to sleep: the screen fades, time moves on, you wake rested.</summary>
    public class Bed : MonoBehaviour, IHandPressable
    {
        public float sleepHours = 8f;

        private bool _busy;

        public void Press(HandContactEvent contact)
        {
            if (!_busy) StartCoroutine(Sleep());
        }

        private IEnumerator Sleep()
        {
            _busy = true;
            var fader = ScreenFader.Instance;
            if (fader != null) yield return fader.Fade(1f, 1.2f);

            AudioSource.PlayClipAtPoint(ProceduralAudio.Rustle(), transform.position, 0.5f);
            yield return new WaitForSeconds(0.8f);

            if (DayNightCycle.Instance != null) DayNightCycle.Instance.AdvanceHours(sleepHours);
            var player = PlayerHealth.Instance;
            var needs = player != null ? player.GetComponent<PlayerNeeds>() : null;
            if (needs != null) needs.Rest();

            if (fader != null) yield return fader.Fade(0f, 1.6f);
            yield return new WaitForSeconds(1f);
            _busy = false;
        }
    }
}
