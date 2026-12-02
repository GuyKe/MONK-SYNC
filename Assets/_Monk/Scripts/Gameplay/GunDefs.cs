using UnityEngine;

namespace Monk.Gameplay
{
    public struct GunDef
    {
        public string name;
        public int price, mag, damage, pellets;
        public float spread, cooldown, reload, range;
        public bool auto;
        public Vector3 body;     // size of the gun's body (w, h, length)
        public float barrel;     // barrel length
        public Color colour;
    }

    /// <summary>The guns you can own. The Glock is yours from the start; the rest are bought at the counter with coins.</summary>
    public static class GunDefs
    {
        public static readonly GunDef[] All =
        {
            new GunDef { name = "GLOCK",   price = 0,   mag = 17, damage = 1, pellets = 1, spread = 0f,    cooldown = 0.2f,  reload = 1.2f, range = 70f,  auto = false, body = new Vector3(0.045f, 0.075f, 0.2f),  barrel = 0.08f, colour = new Color(0.1f, 0.1f, 0.12f) },
            new GunDef { name = "REVOLVER", price = 150, mag = 6,  damage = 3, pellets = 1, spread = 0f,    cooldown = 0.45f, reload = 1.8f, range = 80f,  auto = false, body = new Vector3(0.05f, 0.09f, 0.22f),  barrel = 0.14f, colour = new Color(0.45f, 0.45f, 0.5f) },
            new GunDef { name = "SMG",     price = 300, mag = 30, damage = 1, pellets = 1, spread = 0.012f, cooldown = 0.07f, reload = 1.6f, range = 60f,  auto = true,  body = new Vector3(0.06f, 0.1f, 0.3f),    barrel = 0.1f,  colour = new Color(0.12f, 0.14f, 0.12f) },
            new GunDef { name = "SHOTGUN", price = 400, mag = 8,  damage = 1, pellets = 8, spread = 0.07f, cooldown = 0.8f,  reload = 2.2f, range = 35f,  auto = false, body = new Vector3(0.06f, 0.09f, 0.4f),   barrel = 0.35f, colour = new Color(0.3f, 0.2f, 0.12f) },
            new GunDef { name = "RIFLE",   price = 600, mag = 30, damage = 2, pellets = 1, spread = 0.004f, cooldown = 0.11f, reload = 2.0f, range = 100f, auto = true,  body = new Vector3(0.06f, 0.1f, 0.42f),   barrel = 0.3f,  colour = new Color(0.14f, 0.16f, 0.1f) },
            new GunDef { name = "SNIPER",  price = 900, mag = 5,  damage = 8, pellets = 1, spread = 0f,    cooldown = 1.1f,  reload = 2.5f, range = 200f, auto = false, body = new Vector3(0.055f, 0.1f, 0.5f),  barrel = 0.5f,  colour = new Color(0.08f, 0.1f, 0.08f) },
        };

        public static bool Owned(int i) => i == 0 || PlayerPrefs.GetInt("monk.gun." + i, 0) == 1;
        public static void Grant(int i) { PlayerPrefs.SetInt("monk.gun." + i, 1); PlayerPrefs.Save(); }
    }
}
