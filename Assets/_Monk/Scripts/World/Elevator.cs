using System.Collections;
using Monk.Core;
using Monk.Game;
using UnityEngine;

namespace Monk.World
{
    /// <summary>
    /// An elevator car with two sliding doors. Step in and slap the button: the doors close, it rumbles, the screen fades and you step out of
    /// its twin at the other end (the safe room's car and the Backrooms' car) as the doors open again. Doors slide along local X.
    /// </summary>
    public class Elevator : MonoBehaviour
    {
        public Transform doorL, doorR;
        public float openOffset = 0.9f;
        public Pad ridePad;
        public Transform destination;      // where you stand in the twin car
        public Elevator twin;
        public Elevator[] mapTwins;        // if set: the twin and destination for each map, chosen by GameSettings.Level
        public Transform[] mapDests;
        public ShapeText sign;

        private float _open = 1f;          // 1 = open, 0 = closed
        private float _target = 1f;
        private bool _busy;
        private Vector3 _lc, _rc;
        private AudioSource _audio;

        private void Start()
        {
            _lc = doorL.localPosition; _rc = doorR.localPosition;
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.spatialBlend = 1f; _audio.minDistance = 2f; _audio.maxDistance = 20f; _audio.rolloffMode = AudioRolloffMode.Linear;
            if (ridePad != null) ridePad.onPress = Ride;
            SetDoors(1f);
        }

        private void SetDoors(float k)
        {
            _open = k;
            // doors slide apart when open (k = 1) and meet in the middle when closed (k = 0): the left door is at -x, the right at +x
            doorL.localPosition = new Vector3(_lc.x + openOffset * (1f - k), _lc.y, _lc.z);
            doorR.localPosition = new Vector3(_rc.x - openOffset * (1f - k), _rc.y, _rc.z);
        }

        private void Update()
        {
            if (!Mathf.Approximately(_open, _target)) SetDoors(Mathf.MoveTowards(_open, _target, Time.deltaTime / 1.1f));
        }

        private bool Pick(out Elevator tw, out Transform dest)
        {
            tw = twin; dest = destination;
            if (mapTwins != null && mapTwins.Length > 0)
            {
                int i = Mathf.Clamp(GameSettings.Level, 0, mapTwins.Length - 1);
                tw = mapTwins[i]; dest = mapDests[i];
            }
            return dest != null;      // the twin is optional: a car can open onto a place with no car of its own (the cave)
        }

        public void Ride()
        {
            if (_busy || !Pick(out _, out _)) return;
            StartCoroutine(RideRoutine());
        }

        public void Arrive()
        {
            if (sign != null) sign.Text = "";
            _target = 1f;
            _audio.PlayOneShot(Sfx.Ding(), 0.9f);
        }

        private IEnumerator RideRoutine()
        {
            _busy = true;
            _audio.PlayOneShot(Sfx.Ding(), 0.6f);
            _target = 0f;
            yield return new WaitForSeconds(1.3f);
            _audio.PlayOneShot(Sfx.ElevatorRumble(), 0.9f);
            yield return new WaitForSeconds(2.4f);
            Pick(out var tw, out var dest);
            if (tw != null) tw.Close();
            var gm = GameManager.Instance;
            if (gm != null) gm.TeleportTo(dest, 0.5f);
            yield return new WaitForSeconds(1.6f);
            if (tw != null) tw.Arrive();
            _busy = false;
        }

        public void Close() { _target = 0f; SetDoors(0f); }
    }
}
