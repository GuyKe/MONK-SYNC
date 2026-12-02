using System.Collections.Generic;
using Monk.Cosmetics;
using Monk.Gameplay;
using Monk.World;
using UnityEngine;

namespace Monk.EditorTools
{
    /// <summary>
    /// The gun shop you start in: a sealed room in the middle of Level 0 with three sliding glass doors, a poster about a
    /// monster, and a counter with a clerk behind it (a survivor in a "GUNS" cap). It is the safe room.
    /// </summary>
    public static partial class MapBuilder
    {
        private static Bounds _shopSafe;
        private static GunShop _gunShop;

        private static void BuildShop()
        {
            const float H = Level0Layout.Height;
            var sh = Level0Layout.Shop;
            var root = new GameObject("Gun Shop").transform;
            root.SetParent(_l0Root, false);
            var sp = root.gameObject.AddComponent<SurfaceProperties>();
            sp.kind = SurfaceKind.Carpet; sp.slipPercentage = 0.02f;
            Vector3 o = Level0Origin;
            float cx = (sh.x0 + sh.x1) * 0.5f, cz = (sh.z0 + sh.z1) * 0.5f;
            _shopSafe = new Bounds(o + new Vector3(cx, 1.5f, cz), new Vector3(sh.W - 0.4f, 6f, sh.H - 0.4f));

            // Three glass doors.
            foreach (var d in Level0Layout.ShopDoors)
            {
                Vector3 c = o + new Vector3(d.x, 0f, d.z);
                Vector3 axis = d.alongX ? Vector3.right : Vector3.forward;
                float dh = 2.6f, half = d.width * 0.5f;
                // frame: a lintel and two posts
                Part("Door Lintel", root, c + new Vector3(0f, (dh + H) * 0.5f, 0f), d.alongX ? new Vector3(d.width + 0.3f, H - dh, 0.3f) : new Vector3(0.3f, H - dh, d.width + 0.3f), M.Metal, 1f);
                foreach (float sgn in new[] { -1f, 1f })
                    Part("Door Post", root, c + axis * (sgn * (half + 0.08f)) + Vector3.up * (dh * 0.5f), d.alongX ? new Vector3(0.16f, dh, 0.3f) : new Vector3(0.3f, dh, 0.16f), M.Metal, 1f);
                var door = new GameObject("Glass Door").AddComponent<SlidingGlassDoor>();
                door.transform.SetParent(root, false);
                door.transform.position = c;
                Vector3 psize = d.alongX ? new Vector3(half, dh, 0.06f) : new Vector3(0.06f, dh, half);
                var left = Part("Glass Panel", door.transform, c - axis * (half * 0.5f) + Vector3.up * (dh * 0.5f), psize, M.Glass, 1f);
                var right = Part("Glass Panel", door.transform, c + axis * (half * 0.5f) + Vector3.up * (dh * 0.5f), psize, M.Glass, 1f);
                door.left = left.transform; door.right = right.transform;
                door.axis = axis;
                door.slide = half;
                door.triggerDistance = 3.2f;
            }

            // Counter along the north wall, with the clerk behind it.
            float counterZ = sh.z1 - 2.3f;
            Part("Counter", root, o + new Vector3(cx, 0.55f, counterZ), new Vector3(7f, 1.1f, 0.9f), M.WoodFloor, 1f);
            Part("Counter Top", root, o + new Vector3(cx, 1.13f, counterZ), new Vector3(7.3f, 0.07f, 1.15f), M.Trim, 1f);
            Part("Back Shelf", root, o + new Vector3(cx, 1.0f, sh.z1 - 0.4f), new Vector3(8f, 0.1f, 0.6f), M.WoodFloor, 1f);
            for (int i = 0; i < 5; i++)    // decorative guns on the back wall
            {
                var g = Part("Wall Gun", root, o + new Vector3(cx - 3.2f + i * 1.6f, 2.1f, sh.z1 - 0.2f), new Vector3(0.6f, 0.12f, 0.06f), Tinted(M.Metal, new Color(0.15f, 0.15f, 0.17f)), 1f, false);
            }

            var mats = HazmatModel.CreateMats(M.Suit);
            var clerk = HazmatModel.BuildFigure(root, mats, 0);
            clerk.root.name = "Clerk";
            clerk.root.SetPositionAndRotation(o + new Vector3(cx, 1.05f, sh.z1 - 1.5f), Quaternion.Euler(0f, 180f, 0f));
            // The "GUNS" cap.
            var capMat = Tinted(M.Plastic, new Color(0.75f, 0.12f, 0.1f));
            HazmatModel.Prim(PrimitiveType.Cylinder, clerk.head, new Vector3(0f, 0.2f, -0.03f), new Vector3(0.36f, 0.05f, 0.36f), capMat, 0);
            HazmatModel.Prim(PrimitiveType.Cube, clerk.head, new Vector3(0f, 0.18f, 0.17f), new Vector3(0.3f, 0.015f, 0.2f), capMat, 0);
            var capText = MenuText(clerk.head, "GUNS", Vector3.zero, 0.012f, Color.white);
            capText.transform.SetParent(clerk.head, false);
            capText.transform.localPosition = new Vector3(0f, 0.235f, 0.15f);
            capText.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            MenuText(root, "GUNS", o + new Vector3(cx, 2.65f, sh.z1 - 0.2f), 0.09f, new Color(0.8f, 0.15f, 0.1f));

            // The menu that pops up when you walk up to him.
            var panel = new GameObject("Shop Menu").transform;
            panel.SetParent(root, false);
            Vector3 pc = o + new Vector3(cx, 1.78f, counterZ - 0.9f);
            Part("Panel", panel, pc + new Vector3(0f, 0f, 0.06f), new Vector3(4.0f, 1.95f, 0.04f), Tinted(M.Plastic, new Color(0.08f, 0.09f, 0.1f)), 1f, false);
            MenuText(panel, "GUN SHOP", pc + new Vector3(-1.2f, 0.82f, 0f), 0.04f, new Color(1f, 0.85f, 0.3f));
            var coins = MenuText(panel, "COINS", pc + new Vector3(1.2f, 0.82f, 0f), 0.03f, new Color(0.6f, 1f, 0.7f));
            var shop = root.gameObject.AddComponent<GunShop>();
            shop.clerk = clerk.root;
            shop.panel = panel.gameObject;
            shop.coins = coins;
            shop.rows = new TextMesh[GunDefs.All.Length];
            for (int i = 0; i < GunDefs.All.Length; i++)
            {
                float bx = (i % 2 == 0 ? -1f : 1f) * 0.98f, by = 0.4f - (i / 2) * 0.62f;
                var btn = MenuBtn(panel, "", pc + new Vector3(bx, by, 0f), new Vector2(1.9f, 0.55f), MenuButton.Action.BuyGun, 0.02f, new Color(0.7f, 0.74f, 0.78f), i);
                btn.shop = shop;
                shop.rows[i] = btn.label;
            }
            _gunShop = shop;

            // The poster about the Crawler, on the north wall beside the counter.
            Vector3 pp = o + new Vector3(cx - 6.2f, 1.75f, sh.z1 - 0.17f);
            Part("Poster Frame", root, pp, new Vector3(1.5f, 2.1f, 0.04f), M.Trim, 1f, false);
            Part("Poster", root, pp + new Vector3(0f, 0f, -0.025f), new Vector3(1.38f, 1.98f, 0.02f), M.Paper, 1f, false);
            MenuText(root, "WARNING", pp + new Vector3(0f, 0.85f, -0.045f), 0.035f, new Color(0.7f, 0.1f, 0.08f));
            MenuText(root, "THE CRAWLER", pp + new Vector3(0f, 0.68f, -0.045f), 0.028f, new Color(0.1f, 0.1f, 0.1f));
            DrawCrawlerPoster(root, pp + new Vector3(0f, 0.05f, -0.045f));
            MenuText(root, "seen near the shop.\ndo not run: it is faster.\naim low. stay in the light.", pp + new Vector3(0f, -0.75f, -0.045f), 0.014f, new Color(0.1f, 0.1f, 0.1f));

            // A few extra lights and some stock.
            for (float x = sh.x0 + 3f; x < sh.x1; x += 5f)
                Part("Shop Light", root, o + new Vector3(x, H - 0.03f, cz), new Vector3(1.25f, 0.05f, 0.62f), M.PanelOn, 1f, false);
        }

        /// <summary>A crude flat silhouette of the Crawler for the poster.</summary>
        private static void DrawCrawlerPoster(Transform parent, Vector3 c)
        {
            var ink = Tinted(M.Plastic, new Color(0.08f, 0.08f, 0.08f));
            void Blob(PrimitiveType t, Vector3 off, Vector3 scale, Vector3 euler)
            {
                var g = GameObject.CreatePrimitive(t);
                Object.DestroyImmediate(g.GetComponent<Collider>());
                g.transform.SetParent(parent, false);
                g.transform.position = c + off;
                g.transform.rotation = Quaternion.Euler(euler);
                g.transform.localScale = new Vector3(scale.x, scale.y, 0.01f);
                g.GetComponent<MeshRenderer>().sharedMaterial = ink;
                NoShadows(g);
            }
            Blob(PrimitiveType.Capsule, new Vector3(-0.05f, 0f, 0f), new Vector3(0.28f, 0.42f, 0f), new Vector3(0f, 0f, 90f));
            Blob(PrimitiveType.Sphere, new Vector3(0.42f, 0.05f, 0f), new Vector3(0.28f, 0.22f, 0f), Vector3.zero);
            foreach (float x in new[] { -0.4f, -0.15f, 0.2f, 0.4f })
                Blob(PrimitiveType.Capsule, new Vector3(x, -0.38f, 0f), new Vector3(0.05f, 0.28f, 0f), new Vector3(0f, 0f, x > 0 ? 12f : -12f));
        }
    }
}
