using System.Collections.Generic;
using Monk.Core;
using Monk.World;
using UnityEngine;

namespace Monk.EditorTools
{
    public static partial class MapBuilder
    {
        /// <summary>
        /// The holiday lobby: Christmas trees and presents, twinkling fairy lights, a crackling fireplace, snow drifting in through the
        /// broken skylights, a snowman, wreaths, garlands, candy canes, icicles and paper snowflakes. Warm and a little unsettling.
        /// </summary>
        private static void BuildHoliday(Transform root)
        {
            var g = Group(root, "Holiday Decorations");
            var rng = new System.Random(Seed + 77);
            float top = OutY + 10f;
            Color red = new Color(0.85f, 0.12f, 0.1f), gold = new Color(1f, 0.8f, 0.25f), green = new Color(0.15f, 0.7f, 0.25f), blue = new Color(0.25f, 0.5f, 1f);

            // ---- fairy lights: wires with bulbs along the walls and swagged across the hall (four colours, each twinkling on its own)
            Color[] cols = { new Color(1f, 0.25f, 0.2f), new Color(0.3f, 1f, 0.4f), new Color(1f, 0.8f, 0.3f), new Color(0.35f, 0.55f, 1f) };
            var bulbs = new List<(Vector3, Vector3, Quaternion)>[4];
            for (int i = 0; i < 4; i++) bulbs[i] = new List<(Vector3, Vector3, Quaternion)>();
            var wire = new List<(Vector3, Vector3, Quaternion)>();
            int n = 0;
            void String(Vector3 a, Vector3 b, float sag)
            {
                int steps = Mathf.CeilToInt(Vector3.Distance(a, b) / 0.7f);
                Vector3 prev = a;
                for (int s = 1; s <= steps; s++)
                {
                    float t = s / (float)steps;
                    Vector3 p = Vector3.Lerp(a, b, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * sag;
                    wire.Add(((prev + p) * 0.5f, new Vector3(0.025f, 0.025f, Vector3.Distance(prev, p)), Quaternion.LookRotation(p - prev)));
                    if (s < steps) bulbs[n++ % 4].Add((p + Vector3.down * 0.1f, new Vector3(0.13f, 0.17f, 0.13f), Quaternion.identity));
                    prev = p;
                }
            }
            for (int seg = 0; seg < 8; seg++)   // north and south walls, a drooping chain of 5 m swags
            {
                float x0 = -99.8f + seg * 5f, x1 = x0 + 5f;
                String(new Vector3(x0, top - 0.5f, 19.88f), new Vector3(x1, top - 0.5f, 19.88f), 0.7f);
                String(new Vector3(x0, top - 0.5f, -19.88f), new Vector3(x1, top - 0.5f, -19.88f), 0.7f);
            }
            for (int seg = 0; seg < 8; seg++)   // west and east walls
            {
                float z0 = -19.8f + seg * 5f, z1 = z0 + 5f;
                String(new Vector3(-99.88f, top - 0.5f, z0), new Vector3(-99.88f, top - 0.5f, z1), 0.7f);
                String(new Vector3(-60.12f, top - 0.5f, z0), new Vector3(-60.12f, top - 0.5f, z1), 0.7f);
            }
            foreach (float cz in new[] { -12f, 12f }) String(new Vector3(-99.8f, top - 0.6f, cz), new Vector3(-60.2f, top - 0.6f, cz), 1.6f);
            // a ring of lights around the main entrance and the two annex doors
            String(new Vector3(-84.2f, OutY + 6.2f, -19.88f), new Vector3(-75.8f, OutY + 6.2f, -19.88f), 0.5f);
            String(new Vector3(-90.2f, OutY + 4.8f, 20.12f), new Vector3(-83.8f, OutY + 4.8f, 20.12f), 0.35f);
            String(new Vector3(-78.2f, OutY + 4.8f, 20.12f), new Vector3(-71.8f, OutY + 4.8f, 20.12f), 0.35f);
            Merged(g, "Light Wire", wire, A.Steel, 1f, false);
            var dim = Tint(A.PaintWhite, new Color(0.12f, 0.12f, 0.14f));
            var rends = new Renderer[4]; var lits = new Material[4];
            for (int i = 0; i < 4; i++)
            {
                lits[i] = Mats.Emissive(cols[i], 3.5f);
                rends[i] = Merged(g, "Fairy Lights " + i, bulbs[i], lits[i], 1f, false).GetComponent<Renderer>();
            }
            var tw = g.gameObject.AddComponent<TwinkleLights>(); tw.strings = rends; tw.lit = lits; tw.dim = dim;

            // ---- Christmas trees
            BuildTree(g, new Vector3(-63.5f, OutY, -16.5f), 1.0f, rng);
            BuildTree(g, new Vector3(-97.5f, OutY, 16.5f), 0.7f, rng);
            BuildTree(g, new Vector3(-97.5f, OutY, -2.5f), 0.55f, rng);

            // ---- the fireplace on the east wall (inner face x = -60), with stockings and a mantel
            {
                float fz = -12f;
                Box(g, "Hearth", new Vector3(-60.9f, OutY + 1.6f, fz), new Vector3(1.8f, 3.2f, 4f), A.Brick, 1.5f, true, SurfaceKind.Concrete, 0.05f);
                Box(g, "Chimney", new Vector3(-60.7f, OutY + 6.6f, fz), new Vector3(1.4f, 6.8f, 2.2f), A.Brick, 1.5f, false);
                Box(g, "Fire Opening", new Vector3(-61.82f, OutY + 1.0f, fz), new Vector3(0.1f, 1.5f, 2.2f), A.Screen, 1f, false);
                var flame = Box(g, "Flames", new Vector3(-61.76f, OutY + 0.7f, fz), new Vector3(0.12f, 0.8f, 1.5f), Mats.Emissive(new Color(1f, 0.5f, 0.12f), 3f), 1f, false);
                Box(g, "Logs", new Vector3(-61.7f, OutY + 0.3f, fz), new Vector3(0.3f, 0.2f, 1.6f), A.Bark, 1f, false);
                Box(g, "Mantel", new Vector3(-61.95f, OutY + 3.3f, fz), new Vector3(0.7f, 0.18f, 3.4f), A.Planks, 1f, true, SurfaceKind.Wood, 0.03f);
                var fl = Spot(g, "Fire Light", new Vector3(-62.8f, OutY + 1.2f, fz), new Color(1f, 0.55f, 0.2f), 1.8f, 11f);
                var fp = g.gameObject.AddComponent<Fireplace>(); fp.fireLight = fl.GetComponent<Light>(); fp.flames = flame.GetComponent<Renderer>();
                for (int i = 0; i < 4; i++)    // stockings hanging from the mantel
                {
                    float sz = fz - 1.2f + i * 0.8f;
                    Box(g, "Stocking", new Vector3(-62.1f, OutY + 2.85f, sz), new Vector3(0.12f, 0.8f, 0.3f), Tint(A.Fabric, i % 2 == 0 ? red : green), 1f, false);
                    Box(g, "Stocking Toe", new Vector3(-62.1f, OutY + 2.5f, sz + 0.1f), new Vector3(0.12f, 0.25f, 0.4f), Tint(A.Fabric, i % 2 == 0 ? red : green), 1f, false);
                    Box(g, "Stocking Cuff", new Vector3(-62.1f, OutY + 3.22f, sz), new Vector3(0.14f, 0.14f, 0.34f), A.Snow, 1f, false);
                }
                Box(g, "Mantel Garland", new Vector3(-62.0f, OutY + 3.5f, fz), new Vector3(0.45f, 0.2f, 3.4f), A.Pine, 1f, false);
                Sign(g, "HAPPY HOLIDAYS", new Vector3(-60.0f, OutY + 6.2f, fz), Vector3.left, 0.3f, true, new Color(1f, 0.3f, 0.25f));
                Box(g, "Hearth Rug", new Vector3(-64.2f, OutY + 0.02f, fz), new Vector3(3.2f, 0.04f, 5f), A.Plaid, 2f, false);
                // a cocoa table beside it
                Box(g, "Cocoa Table", new Vector3(-64.5f, OutY + 0.45f, -7.5f), new Vector3(1.2f, 0.1f, 1.2f), A.Planks, 1f, true, SurfaceKind.Wood, 0.03f);
                Box(g, "Cocoa Table Leg", new Vector3(-64.5f, OutY + 0.2f, -7.5f), new Vector3(0.12f, 0.4f, 0.12f), A.Steel, 1f, false);
                foreach (float mx in new[] { -64.8f, -64.2f }) Shape(g, "Cocoa Mug", Shapes.Cylinder(8), Tint(A.PaintWhite, mx < -64.5f ? red : blue), new Vector3(mx, OutY + 0.57f, -7.5f), new Vector3(0.14f, 0.14f, 0.14f));
            }

            // ---- snow: falling through the skylights and piled up where it lands
            foreach (var sk in new[] { new Vector2(-89.5f, -9.5f), new Vector2(-89.5f, 10.5f), new Vector2(-69.5f, 10.5f), new Vector2(-75.5f, -11.5f) })
                Snowfall(g, new Vector3(sk.x, top - 0.5f, sk.y), new Vector3(5f, 0.5f, 5f), 14f, 5.5f);
            var drift = Shapes.Sphere(10, 6);
            foreach (var (dx, dz, w, d, h) in new[] { (-89.5f, -9.5f, 6f, 6f, 0.5f), (-89.5f, 10.5f, 5f, 5f, 0.4f), (-69.5f, 10.5f, 5f, 5f, 0.45f), (-75.5f, -11.5f, 6f, 5f, 0.5f),
                (-80f, -19f, 9f, 3f, 0.7f), (-99f, -19f, 4f, 4f, 0.8f), (-61f, 19f, 4f, 3f, 0.7f), (-99f, 19f, 3f, 3f, 0.6f) })
                Shape(g, "Snow Drift", drift, A.Snow, new Vector3(dx, OutY, dz), new Vector3(w, h * 2f, d));

            // ---- a snowman by the entrance
            {
                var sm = Group(g, "Snowman"); Vector3 p = new Vector3(-72.5f, OutY, -16f);
                var sph = Shapes.Sphere(10, 7);
                Shape(sm, "Snowman Base", sph, A.Snow, p + Vector3.up * 0.55f, Vector3.one * 1.3f);
                Shape(sm, "Snowman Middle", sph, A.Snow, p + Vector3.up * 1.5f, Vector3.one * 1.0f);
                Shape(sm, "Snowman Head", sph, A.Snow, p + Vector3.up * 2.25f, Vector3.one * 0.7f);
                var coal = Tint(A.PaintWhite, new Color(0.04f, 0.04f, 0.05f));
                foreach (float ex in new[] { -0.12f, 0.12f }) Shape(sm, "Eye", sph, coal, p + new Vector3(ex, 2.32f, -0.32f), Vector3.one * 0.07f);
                for (int i = 0; i < 3; i++) Shape(sm, "Button", sph, coal, p + new Vector3(0f, 1.7f - i * 0.22f, -0.5f), Vector3.one * 0.08f);
                Shape(sm, "Carrot", Shapes.Cone(5), Tint(A.PaintWhite, new Color(1f, 0.5f, 0.1f)), p + new Vector3(0f, 2.22f, -0.5f), new Vector3(0.1f, 0.4f, 0.1f), new Vector3(-90f, 0f, 0f));
                Box(sm, "Scarf", p + new Vector3(0f, 1.95f, 0f), new Vector3(0.65f, 0.14f, 0.65f), A.Plaid, 1f, false);
                Box(sm, "Hat Brim", p + new Vector3(0f, 2.62f, 0f), new Vector3(0.7f, 0.05f, 0.7f), coal, 1f, false);
                Box(sm, "Hat", p + new Vector3(0f, 2.82f, 0f), new Vector3(0.4f, 0.4f, 0.4f), coal, 1f, false);
                foreach (float ax in new[] { -1f, 1f }) RBox(sm, "Stick Arm", p + new Vector3(ax * 0.75f, 1.65f, 0f), new Vector3(0.9f, 0.05f, 0.05f), Quaternion.Euler(0f, 0f, ax * 25f), A.Bark, 1f, false);
            }

            // ---- wreaths on the south wall, garland over the entrance, candy canes at the doors
            foreach (float wx in new[] { -90f, -70f })
            {
                var parts = new List<(Vector3, Vector3, Quaternion)>(); var berries = new List<(Vector3, Vector3, Quaternion)>();
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI * 2f / 16f;
                    parts.Add((new Vector3(wx + Mathf.Cos(a) * 0.85f, OutY + 6f + Mathf.Sin(a) * 0.85f, -19.88f), new Vector3(0.45f, 0.45f, 0.3f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)));
                    if (i % 3 == 0) berries.Add((new Vector3(wx + Mathf.Cos(a + 0.2f) * 0.85f, OutY + 6f + Mathf.Sin(a + 0.2f) * 0.85f, -19.7f), new Vector3(0.14f, 0.14f, 0.14f), Quaternion.identity));
                }
                Merged(g, "Wreath", parts, A.Pine, 1f, false); Merged(g, "Wreath Berries", berries, Mats.Emissive(red, 1f), 1f, false);
                Box(g, "Wreath Bow", new Vector3(wx, OutY + 5.15f, -19.7f), new Vector3(0.6f, 0.28f, 0.14f), Tint(A.Fabric, red), 1f, false);
            }
            Box(g, "Entrance Garland", new Vector3(-80f, OutY + 6.25f, -19.85f), new Vector3(8.4f, 0.32f, 0.3f), A.Pine, 1f, false);
            foreach (float bx in new[] { -84.2f, -75.8f }) Box(g, "Garland Bow", new Vector3(bx, OutY + 6.2f, -19.7f), new Vector3(0.5f, 0.4f, 0.14f), Tint(A.Fabric, red), 1f, false);
            foreach (var (cx, cz) in new[] { (-84.6f, -19.5f), (-75.4f, -19.5f), (-90.3f, 20.4f), (-83.7f, 20.4f), (-78.3f, 20.4f), (-71.7f, 20.4f) })
            {
                for (int i = 0; i < 6; i++) Box(g, "Candy Cane", new Vector3(cx, OutY + 0.2f + i * 0.3f, cz), new Vector3(0.12f, 0.3f, 0.12f), i % 2 == 0 ? Tint(A.PaintWhite, red) : A.Snow, 1f, false);
                Box(g, "Candy Cane Hook", new Vector3(cx + 0.1f, OutY + 1.95f, cz), new Vector3(0.3f, 0.12f, 0.12f), Tint(A.PaintWhite, red), 1f, false);
            }

            // ---- icicles under the ceiling edge and hanging snowflakes
            var cone = Shapes.Cone(4); var iceParts = new List<(Mesh, Matrix4x4)>();
            for (int i = 0; i < 60; i++)
            {
                float t = (float)rng.NextDouble(), len = 0.5f + (float)rng.NextDouble() * 1.1f;
                int w = i % 4;
                Vector3 p = w == 0 ? new Vector3(-99.9f + t * 39.8f, top - len * 0.5f, 19.9f) : w == 1 ? new Vector3(-99.9f + t * 39.8f, top - len * 0.5f, -19.9f) : w == 2 ? new Vector3(-99.9f, top - len * 0.5f, -19.8f + t * 39.6f) : new Vector3(-60.1f, top - len * 0.5f, -19.8f + t * 39.6f);
                iceParts.Add((cone, Matrix4x4.TRS(p, Quaternion.Euler(180f, 0f, 0f), new Vector3(0.14f, len, 0.14f))));
            }
            MergeMeshes(g, "Icicles", iceParts, Mats.Emissive(new Color(0.7f, 0.9f, 1f), 0.5f));
            var flakes = new List<(Vector3, Vector3, Quaternion)>(); var cords = new List<(Vector3, Vector3, Quaternion)>();
            for (int i = 0; i < 22; i++)
            {
                float fx = -97f + (float)rng.NextDouble() * 34f, fz = -17f + (float)rng.NextDouble() * 34f, len = 1f + (float)rng.NextDouble() * 2.4f;
                Vector3 c = new Vector3(fx, top - 0.5f - len, fz);
                cords.Add((new Vector3(fx, top - 0.5f - len * 0.5f + 0.25f, fz), new Vector3(0.015f, len + 0.5f, 0.015f), Quaternion.identity));
                for (int k = 0; k < 3; k++) flakes.Add((c, new Vector3(0.7f, 0.04f, 0.05f), Quaternion.Euler(0f, 0f, k * 60f)));
            }
            Merged(g, "Snowflake Cords", cords, A.Steel, 1f, false);
            Merged(g, "Paper Snowflakes", flakes, Mats.Emissive(new Color(0.85f, 0.95f, 1f), 1.2f), 1f, false);

            // ---- the big sign
            Sign(g, "HAPPY HOLIDAYS FROM MONK-SYNC", new Vector3(-80f, OutY + 9.2f, -19.97f), Vector3.forward, 0.2f, true, new Color(1f, 0.85f, 0.4f));
        }

        private static void BuildTree(Transform parent, Vector3 pos, float s, System.Random rng)
        {
            var t = Group(parent, "Christmas Tree");
            var coneM = Shapes.Cone(8);
            Box(t, "Tree Trunk", pos + Vector3.up * 0.6f * s, new Vector3(0.5f, 1.2f, 0.5f) * s, A.Bark, 1f, true, SurfaceKind.Wood, 0.03f);
            var baubles = new List<(Vector3, Vector3, Quaternion)>[4];
            for (int i = 0; i < 4; i++) baubles[i] = new List<(Vector3, Vector3, Quaternion)>();
            Color[] bc = { new Color(1f, 0.2f, 0.15f), new Color(1f, 0.8f, 0.3f), new Color(0.3f, 0.5f, 1f), new Color(0.9f, 0.9f, 1f) };
            for (int k = 0; k < 5; k++)
            {
                float r = (4.6f - k * 0.85f) * s, h = 2.5f * s, y = (1.5f + k * 1.4f) * s;
                Shape(t, "Boughs", coneM, A.Pine, pos + Vector3.up * y, new Vector3(r, h, r));
                for (int j = 0; j < 6 + (4 - k); j++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f, rr = r * 0.3f * (0.6f + (float)rng.NextDouble() * 0.4f);
                    baubles[rng.Next(4)].Add((pos + new Vector3(Mathf.Cos(a) * rr, y - h * 0.3f + (float)rng.NextDouble() * 0.3f, Mathf.Sin(a) * rr), Vector3.one * 0.2f * s, Quaternion.identity));
                }
            }
            for (int i = 0; i < 4; i++) Merged(t, "Baubles", baubles[i], Mats.Emissive(bc[i], 2f), 1f, false);
            Shape(t, "Star", Shapes.Sphere(5, 3), A.ExitGold, pos + Vector3.up * (8.6f * s), new Vector3(0.6f, 0.6f, 0.2f) * s);
            Spot(t, "Tree Glow", pos + Vector3.up * (4f * s), new Color(1f, 0.8f, 0.5f), 1.4f, 9f);
            // presents
            Color[] pc = { new Color(0.8f, 0.1f, 0.1f), new Color(0.15f, 0.55f, 0.25f), new Color(0.2f, 0.4f, 0.9f), new Color(0.95f, 0.75f, 0.2f) };
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.9f + 0.3f, rr = (1.9f + (float)rng.NextDouble() * 0.6f) * s, w = (0.4f + (float)rng.NextDouble() * 0.4f);
                Vector3 p = pos + new Vector3(Mathf.Cos(a) * rr, w * 0.5f, Mathf.Sin(a) * rr);
                var box = RBox(t, "Present", p, new Vector3(w, w, w * 1.2f), Quaternion.Euler(0f, a * 57f, 0f), Tint(A.PaintWhite, pc[i % 4]), 1f, true, SurfaceKind.Wood, 0.03f);
                RBox(t, "Ribbon", p + Vector3.up * 0.005f, new Vector3(w * 1.02f, w * 1.02f, 0.08f), Quaternion.Euler(0f, a * 57f, 0f), Tint(A.PaintWhite, pc[(i + 2) % 4]), 1f, false);
            }
        }
    }
}
