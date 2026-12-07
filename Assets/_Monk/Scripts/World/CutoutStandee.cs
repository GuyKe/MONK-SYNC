using Monk.Core;
using Monk.Game;
using UnityEngine;

namespace Monk.World
{
    /// <summary>A poorly printed cardboard standee of the stalker in a party hat. Only appears once you have survived your first chase.</summary>
    public class CutoutStandee : MonoBehaviour
    {
        public GameObject visual;
        private float _check;
        private bool _shown;

        private void Start() { if (!Profile.Flag("survivedChase")) visual.SetActive(false); else _shown = true; }

        private void Update()
        {
            if (_shown || Time.time < _check) return;
            _check = Time.time + 1f;
            if (!Profile.Flag("survivedChase")) return;
            _shown = true; visual.SetActive(true);
            GameManager.Instance?.Notify("STANDEE UNLOCKED  -  YOU SURVIVED A CHASE");
        }
    }
}
