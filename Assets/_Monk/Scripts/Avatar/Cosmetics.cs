using System;
using System.Collections.Generic;
using Monk.Core;
using UnityEngine;

namespace Monk.Avatar
{
    public enum CosSlot { Head, Face, Chest, Wrist, Tool, Torso, Fingers }

    public sealed class CosDef
    {
        public string id, name;
        public CosSlot slot;
        public int price, level;
        public bool collectible;           // can't be bought: found in the Backrooms
        public Action<Transform> build;
    }

    /// <summary>The cosmetics catalogue. Each item is built from a few low-poly shapes at a socket on the ape.</summary>
    public static class Cosmetics
    {
        public static readonly List<CosDef> All = new List<CosDef>();

        static Cosmetics()
        {
            var sph = Shapes.Sphere(8, 5); var box = Shapes.Box(); var cyl = Shapes.Cylinder(8);
            Material yellow = Mats.Lit(new Color(0.95f, 0.75f, 0.1f), 0.4f, 0f, null, "c_yellow");
            Material red = Mats.Lit(new Color(0.75f, 0.12f, 0.1f), 0.3f, 0f, null, "c_red");
            Material grey = Mats.Lit(new Color(0.3f, 0.32f, 0.34f), 0.5f, 0.6f, null, "c_grey");
            Material black = Mats.Lit(new Color(0.06f, 0.06f, 0.07f), 0.3f, 0f, null, "c_black");
            Material glass = Mats.Lit(new Color(0.5f, 0.85f, 0.95f), 0.9f, 0f, null, "c_glass");
            Material cloth = Mats.Lit(new Color(0.2f, 0.35f, 0.55f), 0.1f, 0f, null, "c_cloth");
            Material lamp = Mats.Emissive(new Color(1f, 0.95f, 0.7f), 2.5f);
            Material green = Mats.Emissive(new Color(0.3f, 1f, 0.5f), 1.5f);

            Add("none_head", "NONE", CosSlot.Head, 0, 1, t => { });
            Add("hardhat", "HARD HAT", CosSlot.Head, 80, 1, t =>
            {
                Shapes.Part(t, sph, yellow, new Vector3(0f, 0.01f, 0f), new Vector3(0.34f, 0.2f, 0.34f));
                Shapes.Part(t, cyl, yellow, new Vector3(0f, -0.04f, 0.03f), new Vector3(0.4f, 0.025f, 0.42f));
            });
            Add("miner", "MINER HELMET", CosSlot.Head, 200, 2, t =>
            {
                Shapes.Part(t, sph, grey, new Vector3(0f, 0.01f, 0f), new Vector3(0.34f, 0.2f, 0.34f));
                Shapes.Part(t, cyl, grey, new Vector3(0f, -0.04f, 0.03f), new Vector3(0.4f, 0.025f, 0.42f));
                Shapes.Part(t, sph, lamp, new Vector3(0f, 0.03f, 0.17f), Vector3.one * 0.07f);
            });
            Add("beanie", "BEANIE", CosSlot.Head, 60, 1, t =>
            {
                Shapes.Part(t, sph, red, new Vector3(0f, 0.0f, 0f), new Vector3(0.33f, 0.22f, 0.33f));
                Shapes.Part(t, sph, red, new Vector3(0f, 0.12f, 0f), Vector3.one * 0.07f);
            });

            Material gold = Mats.Lit(new Color(1f, 0.8f, 0.25f), 0.85f, 1f, null, "c_gold");
            Material neon = Mats.Emissive(new Color(0.2f, 1f, 0.9f), 2.5f);
            Material pink = Mats.Emissive(new Color(1f, 0.3f, 0.7f), 2.2f);
            Add("crown", "CROWN", CosSlot.Head, 300, 4, t =>
            {
                Shapes.Part(t, cyl, gold, new Vector3(0f, 0.05f, 0f), new Vector3(0.3f, 0.1f, 0.3f));
                for (int i = 0; i < 6; i++) { float a = i * 60f * Mathf.Deg2Rad; Shapes.Part(t, Shapes.Cone(4), gold, new Vector3(Mathf.Cos(a) * 0.14f, 0.15f, Mathf.Sin(a) * 0.14f), new Vector3(0.05f, 0.1f, 0.05f)); }
            });
            Add("party", "PARTY HAT", CosSlot.Head, 90, 2, t =>
            {
                Shapes.Part(t, Shapes.Cone(8), pink, new Vector3(0f, 0.14f, 0f), new Vector3(0.2f, 0.3f, 0.2f));
                Shapes.Part(t, sph, yellow, new Vector3(0f, 0.3f, 0f), Vector3.one * 0.05f);
            });
            Add("headphones", "HEADPHONES", CosSlot.Head, 110, 2, t =>
            {
                Shapes.Part(t, cyl, black, new Vector3(0f, 0.12f, 0f), new Vector3(0.36f, 0.025f, 0.05f), new Vector3(0f, 0f, 90f));
                foreach (float s in new[] { -1f, 1f }) Shapes.Part(t, cyl, neon, new Vector3(0.17f * s, -0.03f, 0f), new Vector3(0.1f, 0.05f, 0.1f), new Vector3(0f, 0f, 90f));
            });
            Add("none_face", "NONE", CosSlot.Face, 0, 1, t => { });
            Add("shades", "SHADES", CosSlot.Face, 130, 2, t =>
            {
                foreach (float s in new[] { -1f, 1f }) Shapes.Part(t, sph, black, new Vector3(0.075f * s, 0.05f, -0.03f), new Vector3(0.13f, 0.09f, 0.05f));
                Shapes.Part(t, Shapes.Box(), black, new Vector3(0f, 0.055f, -0.03f), new Vector3(0.06f, 0.015f, 0.02f));
            });
            Add("skullmask", "SKULL MASK", CosSlot.Face, 260, 4, t =>
            {
                Material bone = Mats.Lit(new Color(0.9f, 0.9f, 0.84f), 0.3f, 0f, null, "c_bone2");
                Shapes.Part(t, sph, bone, new Vector3(0f, -0.03f, -0.04f), new Vector3(0.24f, 0.2f, 0.1f));
                foreach (float s in new[] { -1f, 1f }) Shapes.Part(t, sph, black, new Vector3(0.06f * s, 0.01f, -0.0f), new Vector3(0.07f, 0.08f, 0.03f));
            });
            Add("goggles", "GOGGLES", CosSlot.Face, 60, 1, t =>
            {
                foreach (float s in new[] { -1f, 1f }) Shapes.Part(t, sph, glass, new Vector3(0.075f * s, 0.05f, -0.03f), new Vector3(0.12f, 0.12f, 0.06f));
                Shapes.Part(t, box, black, new Vector3(0f, 0.05f, -0.03f), new Vector3(0.05f, 0.03f, 0.03f));
            });
            Add("bandana", "BANDANA", CosSlot.Face, 50, 1, t => Shapes.Part(t, sph, cloth, new Vector3(0f, -0.1f, -0.06f), new Vector3(0.24f, 0.12f, 0.16f)));

            Add("none_chest", "NONE", CosSlot.Chest, 0, 1, t => { });
            Add("badge_star", "STAR BADGE", CosSlot.Chest, 40, 1, t => Shapes.Part(t, cyl, yellow, new Vector3(0.12f, 0.08f, 0f), new Vector3(0.08f, 0.01f, 0.08f), new Vector3(90f, 0f, 0f)));
            Add("badge_skull", "SKULL BADGE", CosSlot.Chest, 90, 2, t => { Shapes.Part(t, sph, Mats.Lit(new Color(0.9f, 0.9f, 0.85f), 0.3f, 0f, null, "c_bone"), new Vector3(0.12f, 0.08f, 0f), Vector3.one * 0.07f); });
            Add("walkie", "WALKIE-TALKIE", CosSlot.Chest, 120, 2, t =>
            {
                Shapes.Part(t, box, black, new Vector3(-0.14f, 0.05f, 0f), new Vector3(0.07f, 0.16f, 0.04f));
                Shapes.Part(t, cyl, black, new Vector3(-0.14f, 0.16f, 0f), new Vector3(0.012f, 0.1f, 0.012f));
                Shapes.Part(t, sph, green, new Vector3(-0.14f, 0.1f, 0.025f), Vector3.one * 0.02f);
            });

            // ---- worn, liminal-industrial gear (PS1-flat materials)
            Material canvas = Ps1.Make(new Color(0.46f, 0.42f, 0.3f), 9, 0.45f, "g_canvas");
            Material canvasDark = Ps1.Make(new Color(0.3f, 0.28f, 0.2f), 10, 0.4f, "g_canvas2");
            Material pocket = Ps1.Make(new Color(0.04f, 0.04f, 0.04f), 0, 0f, "g_pocket");
            Material scrapMetal = Ps1.Make(new Color(0.42f, 0.44f, 0.46f), 11, 0.4f, "g_scrap");
            Material scrapRust = Ps1.Make(new Color(0.45f, 0.28f, 0.18f), 12, 0.4f, "g_scrap2");
            Material board = Ps1.Make(new Color(0.18f, 0.35f, 0.22f), 13, 0.3f, "g_board");
            Material hazmat = Ps1.Make(new Color(0.72f, 0.62f, 0.16f), 14, 0.4f, "g_hazmat");
            Material visorGlass = Mats.Particle(new Color(0.85f, 0.75f, 0.2f, 0.38f));
            Material crack = Ps1.Make(new Color(0.08f, 0.07f, 0.04f), 0, 0f, "g_crack");
            Material cord = Ps1.Make(new Color(0.5f, 0.52f, 0.5f), 15, 0.4f, "g_cord");
            Material card = Ps1.Make(new Color(0.8f, 0.78f, 0.7f), 16, 0.5f, "g_card");
            Material stripe = Ps1.Make(new Color(0.3f, 0.38f, 0.5f), 17, 0.5f, "g_stripe");
            Material clip = Ps1.Make(new Color(0.15f, 0.15f, 0.16f), 0, 0.2f, "g_clip");
            Material torch = Ps1.Glow(new Color(1f, 0.95f, 0.75f), 2.5f);

            Add("chestlight", "CHEST LIGHT", CosSlot.Chest, 90, 1, t =>
            {
                Shapes.Part(t, box, clip, new Vector3(0f, 0.02f, 0.015f), new Vector3(0.1f, 0.12f, 0.05f));
                Shapes.Part(t, cyl, clip, new Vector3(0f, 0.02f, 0.05f), new Vector3(0.085f, 0.04f, 0.085f), new Vector3(90f, 0f, 0f));
                Shapes.Part(t, cyl, torch, new Vector3(0f, 0.02f, 0.075f), new Vector3(0.065f, 0.006f, 0.065f), new Vector3(90f, 0f, 0f));
                Shapes.Part(t, box, canvasDark, new Vector3(0f, 0.02f, -0.01f), new Vector3(0.2f, 0.04f, 0.02f));
            });
            Add("lanyard", "VISITOR LANYARD", CosSlot.Chest, 40, 1, t =>
            {
                foreach (float sx in new[] { -1f, 1f })
                    Shapes.Part(t, box, cord, new Vector3(0.1f * sx, 0.17f, -0.01f), new Vector3(0.02f, 0.4f, 0.012f), new Vector3(0f, 0f, 14f * sx));
                Shapes.Part(t, box, clip, new Vector3(0f, -0.05f, 0.005f), new Vector3(0.04f, 0.03f, 0.02f));
                Shapes.Part(t, box, card, new Vector3(0f, -0.14f, 0.0f), new Vector3(0.13f, 0.17f, 0.012f));
                Shapes.Part(t, box, stripe, new Vector3(0f, -0.09f, 0.008f), new Vector3(0.13f, 0.04f, 0.004f));
                var txt = ShapeText.Create(t, "VISITOR", t.position, 0.02f, new Color(0.25f, 0.22f, 0.2f), null, ShapeText.Anchor.Center);
                txt.transform.SetParent(t, false); txt.transform.localPosition = new Vector3(0f, -0.15f, 0.012f); txt.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            });
            Add("hazmat", "CRACKED HAZMAT VISOR", CosSlot.Face, 120, 2, t =>
            {
                Shapes.Part(t, sph, visorGlass, new Vector3(0f, 0.05f, 0.0f), new Vector3(0.36f, 0.19f, 0.07f));
                Shapes.Part(t, box, hazmat, new Vector3(0f, 0.15f, 0.0f), new Vector3(0.37f, 0.03f, 0.07f));
                Shapes.Part(t, box, hazmat, new Vector3(0f, -0.05f, 0.0f), new Vector3(0.37f, 0.03f, 0.07f));
                foreach (float sx in new[] { -1f, 1f }) Shapes.Part(t, box, hazmat, new Vector3(0.18f * sx, 0.05f, 0.0f), new Vector3(0.03f, 0.2f, 0.07f));
                Shapes.Part(t, box, crack, new Vector3(0.05f, 0.07f, 0.04f), new Vector3(0.012f, 0.16f, 0.004f), new Vector3(0f, 0f, 25f));
                Shapes.Part(t, box, crack, new Vector3(0.09f, 0.1f, 0.04f), new Vector3(0.008f, 0.08f, 0.004f), new Vector3(0f, 0f, -35f));
                Shapes.Part(t, box, crack, new Vector3(0.0f, 0.02f, 0.04f), new Vector3(0.1f, 0.008f, 0.004f), new Vector3(0f, 0f, 10f));
                Shapes.Part(t, box, crack, new Vector3(-0.08f, 0.0f, 0.04f), new Vector3(0.008f, 0.12f, 0.004f), new Vector3(0f, 0f, -15f));
            });
            Add("harness", "CANVAS HARNESS", CosSlot.Torso, 100, 2, t =>
            {
                // crossed shoulder straps, a belt, and three slots for scavenged scrap (two filled, one empty)
                foreach (float sx in new[] { -1f, 1f })
                    Shapes.Part(t, box, canvas, new Vector3(0.2f * sx, 0.12f, 0.19f), new Vector3(0.07f, 0.5f, 0.03f), new Vector3(0f, 0f, -22f * sx));
                Shapes.Part(t, box, canvas, new Vector3(0f, -0.28f, 0.1f), new Vector3(0.5f, 0.07f, 0.28f));
                Shapes.Part(t, box, canvasDark, new Vector3(0f, -0.1f, 0.2f), new Vector3(0.44f, 0.2f, 0.03f));
                for (int i = 0; i < 3; i++)
                {
                    float x = -0.14f + i * 0.14f;
                    Shapes.Part(t, box, pocket, new Vector3(x, -0.095f, 0.22f), new Vector3(0.1f, 0.15f, 0.02f));              // the open slot
                    Shapes.Part(t, box, canvas, new Vector3(x, -0.165f, 0.235f), new Vector3(0.11f, 0.05f, 0.02f));           // its front flap
                }
                Shapes.Part(t, box, scrapMetal, new Vector3(-0.14f, -0.02f, 0.225f), new Vector3(0.02f, 0.13f, 0.02f), new Vector3(0f, 0f, 12f));     // a bent pipe
                Shapes.Part(t, box, scrapRust, new Vector3(-0.12f, -0.03f, 0.232f), new Vector3(0.05f, 0.07f, 0.01f), new Vector3(0f, 0f, -20f));
                Shapes.Part(t, box, board, new Vector3(0f, -0.03f, 0.228f), new Vector3(0.07f, 0.09f, 0.012f), new Vector3(0f, 0f, 8f));            // a circuit board
                Shapes.Part(t, cyl, scrapMetal, new Vector3(-0.02f, 0.01f, 0.23f), new Vector3(0.012f, 0.05f, 0.012f), new Vector3(0f, 0f, 30f));
            });
            Add("none_torso", "NONE", CosSlot.Torso, 0, 1, t => { });

            // ---- collectibles (found around the map; see the Collectibles Room)
            Material coneYellow = Ps1.Make(new Color(0.9f, 0.76f, 0.1f), 18, 0.35f, "g_cone");
            Material coneOrange = Ps1.Make(new Color(0.85f, 0.4f, 0.1f), 19, 0.35f, "g_cone2");
            Material whiteBand = Ps1.Make(new Color(0.85f, 0.85f, 0.8f), 20, 0.3f, "g_band");
            Material phoneGrey = Ps1.Make(new Color(0.42f, 0.43f, 0.42f), 21, 0.4f, "g_phone");
            Material phoneScreen = Ps1.Make(new Color(0.45f, 0.52f, 0.4f), 0, 0.1f, "g_phonescr");
            Material eyeWhite = Ps1.Make(new Color(0.9f, 0.9f, 0.88f), 0, 0.1f, "g_eyewhite");
            AddFind("conehat", "WET FLOOR CONE HAT", CosSlot.Head, t =>
            {
                Shapes.Part(t, Shapes.Cone(4), coneYellow, new Vector3(0.03f, 0.13f, 0f), new Vector3(0.2f, 0.28f, 0.2f), new Vector3(0f, 45f, -14f));
                Shapes.Part(t, box, coneYellow, new Vector3(0.02f, 0.0f, 0f), new Vector3(0.26f, 0.025f, 0.26f), new Vector3(0f, 0f, -14f));
                Shapes.Part(t, box, whiteBand, new Vector3(0.035f, 0.09f, 0.0f), new Vector3(0.14f, 0.03f, 0.14f), new Vector3(0f, 45f, -14f));
                Shapes.Part(t, box, black, new Vector3(0.05f, 0.14f, -0.075f), new Vector3(0.05f, 0.05f, 0.005f), new Vector3(0f, 0f, 45f));       // the tiny warning icon
            });
            AddFind("brickphone", "BRICK PHONE", CosSlot.Tool, t =>
            {
                Shapes.Part(t, box, phoneGrey, new Vector3(0f, 0.05f, 0.08f), new Vector3(0.07f, 0.04f, 0.2f));
                Shapes.Part(t, box, phoneScreen, new Vector3(0f, 0.073f, 0.11f), new Vector3(0.045f, 0.006f, 0.05f));
                for (int i = 0; i < 3; i++) Shapes.Part(t, box, black, new Vector3(0f, 0.073f, 0.04f - i * 0.0f), new Vector3(0.04f, 0.005f, 0.012f));
                Shapes.Part(t, cyl, black, new Vector3(0.025f, 0.05f, 0.2f), new Vector3(0.012f, 0.1f, 0.012f), new Vector3(90f, 0f, 0f));        // the stubby antenna
                t.gameObject.AddComponent<BrickPhone>();
            });
            AddFind("googly", "GOOGLY EYES", CosSlot.Face, t =>
            {
                var pup = new Transform[2];
                int i = 0;
                foreach (float s in new[] { -1f, 1f })
                {
                    var e = Shapes.Part(t, sph, eyeWhite, new Vector3(0.095f * s, 0.075f, 0.03f), Vector3.one * 0.2f);
                    pup[i++] = Shapes.Part(e.transform, sph, black, new Vector3(0f, -0.1f, 0.34f), Vector3.one * 0.5f).transform;
                }
                t.gameObject.AddComponent<GooglyEyes>().pupils = pup;
            });
            AddFind("fingercones", "TINY CONE FINGERS", CosSlot.Fingers, t =>
            {
                Shapes.Part(t, Shapes.Cone(6), coneOrange, new Vector3(0f, 0f, 0.04f), new Vector3(0.05f, 0.08f, 0.05f), new Vector3(90f, 0f, 0f));
                Shapes.Part(t, cyl, whiteBand, new Vector3(0f, 0f, 0.035f), new Vector3(0.042f, 0.008f, 0.042f), new Vector3(90f, 0f, 0f));
            });
            Add("none_fingers", "NONE", CosSlot.Fingers, 0, 1, t => { });

            Add("none_wrist", "NONE", CosSlot.Wrist, 0, 1, t => { });
            Add("monitor", "WRIST MONITOR", CosSlot.Wrist, 0, 1, t =>
            {
                Shapes.Part(t, box, black, new Vector3(0f, 0.035f, 0f), new Vector3(0.12f, 0.025f, 0.1f));
                Shapes.Part(t, box, green, new Vector3(0f, 0.05f, 0f), new Vector3(0.105f, 0.004f, 0.085f));
            });
            Add("watch", "WATCH", CosSlot.Wrist, 50, 1, t =>
            {
                Shapes.Part(t, cyl, grey, new Vector3(0f, 0.04f, 0f), new Vector3(0.07f, 0.02f, 0.07f));
            });

            Add("badge_medal", "GOLD MEDAL", CosSlot.Chest, 220, 3, t => { Shapes.Part(t, cyl, gold, new Vector3(0.1f, 0.0f, 0f), new Vector3(0.09f, 0.012f, 0.09f), new Vector3(90f, 0f, 0f)); });
            Add("dogtags", "DOG TAGS", CosSlot.Chest, 70, 1, t =>
            {
                Shapes.Part(t, Shapes.Box(), grey, new Vector3(0f, -0.02f, 0f), new Vector3(0.05f, 0.07f, 0.01f));
                Shapes.Part(t, Shapes.Box(), grey, new Vector3(0.02f, -0.04f, 0f), new Vector3(0.05f, 0.07f, 0.01f));
            });
            Add("none_tool", "NONE", CosSlot.Tool, 0, 1, t => { });
            Add("glowstick", "GLOWSTICK", CosSlot.Tool, 60, 1, t => { Shapes.Part(t, cyl, neon, new Vector3(0f, 0.04f, 0.08f), new Vector3(0.025f, 0.2f, 0.025f), new Vector3(90f, 0f, 0f)); });
            Add("flashlight", "FLASHLIGHT", CosSlot.Tool, 100, 1, t =>
            {
                Shapes.Part(t, cyl, black, new Vector3(0f, 0.04f, 0.08f), new Vector3(0.05f, 0.14f, 0.05f), new Vector3(90f, 0f, 0f));
                Shapes.Part(t, cyl, lamp, new Vector3(0f, 0.04f, 0.16f), new Vector3(0.06f, 0.01f, 0.06f), new Vector3(90f, 0f, 0f));
            });
        }

        private static void AddFind(string id, string name, CosSlot slot, Action<Transform> build) =>
            All.Add(new CosDef { id = id, name = name, slot = slot, price = 0, level = 1, collectible = true, build = build });

        private static void Add(string id, string name, CosSlot slot, int price, int level, Action<Transform> build) =>
            All.Add(new CosDef { id = id, name = name, slot = slot, price = price, level = level, build = build });

        public static List<CosDef> OfSlot(CosSlot s) => All.FindAll(c => c.slot == s);
        public static CosDef Find(string id) => All.Find(c => c.id == id);
        public static string NoneId(CosSlot s) => "none_" + s.ToString().ToLowerInvariant();

        public static bool Owned(CosDef d) => d.collectible ? Profile.Owns(d.id) : (d.price == 0 || Profile.Owns(d.id));
    }


    public static class WristMonitorBuilder
    {
        public static void Attach(Transform host)
        {
            var t = ShapeText.Create(host, "", host.position, 0.026f, new Color(0.5f, 1f, 0.6f), null, ShapeText.Anchor.Center);
            t.transform.SetParent(host, false);
            t.transform.localPosition = new Vector3(0f, 0.058f, 0f);
            t.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            t.gameObject.AddComponent<Monk.Game.WristMonitor>().text = t;
        }
    }

}
