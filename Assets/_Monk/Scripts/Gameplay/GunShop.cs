using Monk.Cosmetics;
using UnityEngine;

namespace Monk.Gameplay
{
    /// <summary>The counter at the gun shop. Walk up to the clerk and a menu pops up; use the laser to buy a gun with coins.</summary>
    public class GunShop : MonoBehaviour
    {
        public static bool PanelOpen { get; private set; }

        public Transform clerk;
        public GameObject panel;
        public TextMesh[] rows;
        public TextMesh coins;
        public float openDistance = 3.6f;

        private bool _was;

        private void OnDestroy() { PanelOpen = false; PlayerWallet.Changed -= Redraw; }
        private void Start() { panel.SetActive(false); PlayerWallet.Changed += Redraw; }

        private void Update()
        {
            var cam = Camera.main;
            bool near = cam != null && GameFlow.Armed && !MainMenu2D.IsOpen && GameFlow.Current == GameFlow.Level.Zero &&
                        Vector3.Distance(cam.transform.position, clerk.position) < openDistance;
            if (near != _was)
            {
                _was = near;
                PanelOpen = near;
                panel.SetActive(near);
                if (near) Redraw();
            }
        }

        public void Buy(int i)
        {
            var gun = Gun.Instance;
            if (gun == null || i < 0 || i >= GunDefs.All.Length) return;
            var d = GunDefs.All[i];
            if (GunDefs.Owned(i)) gun.Select(i);
            else if (PlayerWallet.TrySpend(d.price))
            {
                GunDefs.Grant(i);
                gun.reserve[i] = d.mag;
                gun.Select(i);
            }
            Redraw();
        }

        private void Redraw()
        {
            if (!_was || rows == null) return;
            var gun = Gun.Instance;
            if (coins != null) coins.text = "COINS  " + PlayerWallet.Coins;
            for (int i = 0; i < rows.Length; i++)
            {
                var d = GunDefs.All[i];
                string status = GunDefs.Owned(i) ? (gun != null && gun.Current == i ? "EQUIPPED" : "OWNED") : d.price + " COINS";
                rows[i].text = d.name + "   DMG " + d.damage * d.pellets + "  MAG " + d.mag + "\n" + status;
            }
        }
    }
}
