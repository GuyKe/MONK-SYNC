using System.Collections;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>Valuables and keycards. Touch one with a hand to grab it (it makes a little noise).</summary>
    public class LootItem : MonoBehaviour, IHandPressable
    {
        public LootKind kind;
        private bool _taken;
        private Vector3 _base;

        private void Start() => _base = transform.position;

        private void Update()
        {
            transform.Rotate(0f, 60f * Time.deltaTime, 0f, Space.World);
            transform.position = _base + Vector3.up * Mathf.Sin(Time.time * 2f + _base.x) * 0.05f;
        }

        public void Press(HandContactEvent e)
        {
            if (_taken || Inventory.Instance == null) return;
            _taken = true;
            Inventory.Instance.Add(kind);
            AudioSource.PlayClipAtPoint(Sfx.Pickup(), transform.position, 0.8f);
            Noise.Emit(transform.position, 0.2f, NoiseKind.Loot);
            Haptics.Both(0.4f, 0.08f);
            GameManager.Instance?.Notify(kind == LootKind.Keycard ? "KEYCARD" : "+" + Inventory.ValueOf(kind));
            Destroy(gameObject);
        }
    }
}
