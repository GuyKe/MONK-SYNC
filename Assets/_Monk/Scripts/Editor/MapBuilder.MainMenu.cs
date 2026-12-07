using System.Collections.Generic;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using Monk.World;
using UnityEngine;

namespace Monk.EditorTools
{
    public static partial class MapBuilder
    {
        private static Transform _menuSpawn;

        /// <summary>
        /// The main menu: a smaller, darker dusk version of the courtyard (every window lit, deep blue haze) far from the rest of the map.
        /// You start here; slap PLAY on the pedestal and you are taken to the breakroom.
        /// </summary>
        private static void BuildMainMenu(Transform root, Vector3 o)
        {
            var g = Group(root, "Main Menu Courtyard");
            Material plaster = Tint(A.Plaster, new Color(0.62f, 0.66f, 0.8f));
            const float R = 18f, H = 14f;
            Box(g, "Menu Ground", o + new Vector3(0f, -0.5f, 0f), new Vector3(2 * R + 2f, 1f, 2 * R + 2f), Tint(A.GrassCourt, new Color(0.55f, 0.65f, 0.6f)), 4f, true, SurfaceKind.Grass, 0.03f);
            foreach (float yaw in new[] { 45f, -45f })
                RBox(g, "Menu Path", o + new Vector3(0f, 0.03f, 0f), new Vector3(3.2f, 0.06f, 50f), Quaternion.Euler(0f, yaw, 0f), Tint(A.Paving, new Color(0.7f, 0.72f, 0.85f)), 3f, true, SurfaceKind.Concrete, 0.04f);
            Shape(g, "Menu Medallion", Shapes.Cylinder(24), Tint(A.Paving, new Color(0.7f, 0.72f, 0.85f)), o + new Vector3(0f, 0.045f, 0f), new Vector3(11f, 0.09f, 11f), null, true, SurfaceKind.Concrete, 0.04f);
            Shape(g, "Menu Ring", Shapes.Cylinder(24), Mats.Emissive(new Color(0.4f, 0.65f, 1f), 1.6f), o + new Vector3(0f, 0.1f, 0f), new Vector3(8.4f, 0.04f, 8.4f), null, false);
            Shape(g, "Menu Ring Core", Shapes.Cylinder(24), Tint(A.Paving, new Color(0.7f, 0.72f, 0.85f)), o + new Vector3(0f, 0.12f, 0f), new Vector3(8f, 0.06f, 8f), null, false);

            // walls and ceiling
            var walls = new List<(Vector3, Vector3, Quaternion)>
            {
                (o + new Vector3(0f, H / 2, R + 0.5f), new Vector3(2 * R + 2f, H, 1f), Quaternion.identity),
                (o + new Vector3(0f, H / 2, -R - 0.5f), new Vector3(2 * R + 2f, H, 1f), Quaternion.identity),
                (o + new Vector3(R + 0.5f, H / 2, 0f), new Vector3(1f, H, 2 * R), Quaternion.identity),
                (o + new Vector3(-R - 0.5f, H / 2, 0f), new Vector3(1f, H, 2 * R), Quaternion.identity),
            };
            Merged(g, "Menu Walls", walls, plaster, 3f, true, SurfaceKind.Concrete, 0.05f);
            Box(g, "Menu Ceiling", o + new Vector3(0f, H + 0.25f, 0f), new Vector3(2 * R + 2f, 0.5f, 2 * R + 2f), Tint(A.Ceiling, new Color(0.35f, 0.38f, 0.5f)), 6f, true, SurfaceKind.Concrete, 0.05f);

            // every window is lit at dusk
            var warm = new List<(Vector3, Vector3, Quaternion)>(); var blue = new List<(Vector3, Vector3, Quaternion)>();
            var rng = new System.Random(91);
            foreach (float y in new[] { 2.8f, 5.8f, 8.8f, 11.8f })
                for (float t = -16.5f; t <= 16.5f; t += 3f)
                    foreach (int side in new[] { 0, 1, 2, 3 })
                    {
                        var list = rng.NextDouble() < 0.6 ? warm : blue;
                        Vector3 pos = side == 0 ? new Vector3(t, y, R - 0.03f) : side == 1 ? new Vector3(t, y, -R + 0.03f) : side == 2 ? new Vector3(R - 0.03f, y, t) : new Vector3(-R + 0.03f, y, t);
                        Vector3 sz = side < 2 ? new Vector3(1.1f, 1.1f, 0.06f) : new Vector3(0.06f, 1.1f, 1.1f);
                        if (side == 1 && Mathf.Abs(t) < 2f && y < 4f) continue;
                        list.Add((o + pos, sz, Quaternion.identity));
                    }
            Merged(g, "Menu Windows (warm)", warm, A.WindowWarm, 1f, false);
            Merged(g, "Menu Windows (blue)", blue, A.WindowBlue, 1f, false);
            foreach (var p in new[] { new Vector3(-12f, 6f, 12f), new Vector3(12f, 6f, 12f), new Vector3(-12f, 6f, -12f), new Vector3(12f, 6f, -12f) })
                Spot(g, "Menu Window Glow", o + p, new Color(0.9f, 0.75f, 0.55f), 1.2f, 16f);
            Spot(g, "Menu Kiosk Light", o + new Vector3(0f, 3.5f, -2f), new Color(0.75f, 0.85f, 1f), 1.4f, 9f);

            // the title and the PLAY pedestal
            Text(g, "MONK-SYNC", o + new Vector3(0f, 8f, R - 0.1f), 1.3f, new Color(0.85f, 0.95f, 1f), Quaternion.LookRotation(Vector3.forward));
            Text(g, "A LIMINAL APE GAME", o + new Vector3(0f, 5.4f, R - 0.1f), 0.4f, new Color(1f, 0.8f, 0.5f), Quaternion.LookRotation(Vector3.forward));
            Box(g, "Play Pedestal", o + new Vector3(0f, 0.55f, 0f), new Vector3(1.6f, 1.1f, 1.2f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
            Box(g, "Play Pedestal Cap", o + new Vector3(0f, 1.14f, 0f), new Vector3(1.8f, 0.08f, 1.4f), A.Rust, 1f, false);
            var pad = MakePad(g, "PLAY", o + new Vector3(0f, 0.7f, -0.64f), Vector3.back, new Vector2(1.3f, 0.5f), new Color(0.4f, 0.85f, 0.45f));
            Text(g, "SLAP PLAY", o + new Vector3(0f, 1.5f, 0f), 0.2f, new Color(0.85f, 0.95f, 1f), Quaternion.LookRotation(Vector3.forward));

            var sp = new GameObject("Menu Spawn").transform; sp.SetParent(g, false); sp.position = o + new Vector3(0f, 0.05f, -10f);
            _menuSpawn = sp;
            var pb = pad.gameObject.AddComponent<PlayButton>();
            pb.pad = pad;                        // its destination (the breakroom spawn) is filled in once that exists (see BuildBackrooms)

            // the MAPS pedestal: to the pictures gallery
            Box(g, "Maps Pedestal", o + new Vector3(4.5f, 0.55f, 0f), new Vector3(1.6f, 1.1f, 1.2f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
            Box(g, "Maps Pedestal Cap", o + new Vector3(4.5f, 1.14f, 0f), new Vector3(1.8f, 0.08f, 1.4f), A.Rust, 1f, false);
            var mapsPad = MakePad(g, "MAPS", o + new Vector3(4.5f, 0.7f, -0.64f), Vector3.back, new Vector2(1.3f, 0.5f), new Color(0.85f, 0.75f, 0.4f));
            BuildMapGallery(g, o + new Vector3(0f, 0f, 60f));
            var mb = mapsPad.gameObject.AddComponent<PlayButton>(); mb.pad = mapsPad; mb.destination = _gallerySpawn; mb.message = "MAPS";
            AddZone(g, "Menu Atmosphere", Zone.Outpost, new Bounds(o + new Vector3(0f, 7f, 0f), new Vector3(2 * R + 4f, 18f, 2 * R + 4f)),
                new Color(0.18f, 0.22f, 0.34f), 0.014f, new Color(0.36f, 0.4f, 0.55f), 0f, false, null, 0f);
        }
    }
}
