using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>A collectible lying around the map. Touch it to take it: it unlocks a cosmetic for good.</summary>
    public class Collectible : MonoBehaviour, IHandPressable
    {
        public string cosmeticId, label;
        private Vector3 _home;

        private void Start()
        {
            if (Profile.Owns(cosmeticId)) { gameObject.SetActive(false); return; }
            _home = transform.position;
        }

        private void Update()
        {
            transform.position = _home + Vector3.up * (0.04f * Mathf.Sin(Time.time * 2f));
            transform.Rotate(0f, 40f * Time.deltaTime, 0f, Space.World);
        }

        public void Press(HandContactEvent e)
        {
            if (Profile.Owns(cosmeticId)) return;
            Profile.Grant(cosmeticId);
            AudioSource.PlayClipAtPoint(Sfx.Coin(), transform.position, 1f);
            GameManager.Instance?.Notify("FOUND: " + label + "  -  SEE THE LOCKERS");
            gameObject.SetActive(false);
        }
    }
}
