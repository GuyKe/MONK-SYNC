using System.Collections;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>The Loot Recycler near the main exit: touch it while carrying loot to turn it into coins and XP.</summary>
    public class Recycler : MonoBehaviour, IHandPressable
    {
        private float _next;
        public void Press(HandContactEvent e)
        {
            if (Time.time < _next || Inventory.Instance == null) return;
            _next = Time.time + 1f;
            if (Inventory.Instance.Count == 0) { AudioSource.PlayClipAtPoint(Sfx.Deny(), transform.position, 0.7f); GameManager.Instance?.Notify("NOTHING TO RECYCLE"); return; }
            int coins = Inventory.Instance.CashIn();
            AudioSource.PlayClipAtPoint(Sfx.Coin(), transform.position, 1f);
            Haptics.Both(0.6f, 0.2f);
            GameManager.Instance?.Notify("RECYCLED  +" + coins);
        }
    }
}
