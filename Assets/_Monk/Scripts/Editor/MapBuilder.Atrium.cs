using System.Collections.Generic;
using Monk.Core;
using Monk.Game;
using Monk.Monsters;
using Monk.World;
using UnityEngine;

namespace Monk.EditorTools
{
    public static partial class MapBuilder
    {
        private const float AtH = 22f, AtHalf = 22f;
        private const float SlideY = 14.5f;
        private static Transform _atriumSpawn;
        private static NavGrid _atriumNav;
        private static readonly Rect CoolingHole = new Rect(-4f, -19f, 8f, 8f);   // x, z, w, h of the floor hole down to the reactor

        /// <summary>Boxes for a slab with a rectangular hole (four boxes around the hole). Coordinates are world x/z.</summary>
        private static void SlabWithHole(List<(Vector3, Vector3, Quaternion)> list, float cx, float cz, float w, float d, float y, float t, Rect hole)
        {
            float x0 = cx - w / 2, x1 = cx + w / 2, z0 = cz - d / 2, z1 = cz + d / 2;
            void Add(float ax0, float az0, float ax1, float az1) { if (ax1 - ax0 > 0.01f && az1 - az0 > 0.01f) list.Add((new Vector3((ax0 + ax1) / 2, y, (az0 + az1) / 2), new Vector3(ax1 - ax0, t, az1 - az0), Quaternion.identity)); }
            Add(x0, z0, hole.xMin, z1); Add(hole.xMax, z0, x1, z1);
            Add(hole.xMin, z0, hole.xMax, hole.yMin); Add(hole.xMin, hole.yMax, hole.xMax, z1);
        }

        /// <summary>A slab with several rectangular holes, as boxes (the slab is cut on a grid at the holes' edges).</summary>
        private static void SlabWithHoles(List<(Vector3, Vector3, Quaternion)> list, float cx, float cz, float w, float d, float y, float t, List<Rect> holes)
        {
            var xs = new SortedSet<float> { cx - w / 2, cx + w / 2 }; var zs = new SortedSet<float> { cz - d / 2, cz + d / 2 };
            foreach (var h in holes) { xs.Add(h.xMin); xs.Add(h.xMax); zs.Add(h.yMin); zs.Add(h.yMax); }
            var xl = new List<float>(xs); var zl = new List<float>(zs);
            for (int i = 0; i + 1 < xl.Count; i++)
                for (int j = 0; j + 1 < zl.Count; j++)
                {
                    var c = new Vector2((xl[i] + xl[i + 1]) / 2, (zl[j] + zl[j + 1]) / 2);
                    bool inHole = false;
                    foreach (var h in holes) if (h.Contains(c)) inHole = true;
                    if (inHole) continue;
                    list.Add((new Vector3(c.x, y, c.y), new Vector3(xl[i + 1] - xl[i], t, zl[j + 1] - zl[j]), Quaternion.identity));
                }
        }

        /// <summary>
        /// Zone 2: the Central Atrium and Catwalk Hub. A massive three-storey brutalist hall: rusted catwalks with missing
        /// railings and leap-wide gaps, hanging cables, I-beams and pillars to climb and rebound off, roots and glowing moss for
        /// handholds, breakable glass observation booths (smashing one is loud), flickering tube lights and drifting dust.
        /// </summary>
        private static void BuildAtrium()
        {
            var root = Group(_root, "Zone 2 - Central Atrium");
            var rng = new System.Random(Seed + 2);
            const float T = 1f;

            // shell: floor with the reactor hole, four walls with openings, ceiling
            var shell = new List<(Vector3, Vector3, Quaternion)>();
            SlabWithHole(shell, 0f, 0f, 46f, 46f, -0.5f, 1f, CoolingHole);
            shell.Add((new Vector3(0f, AtH + 0.5f, 0f), new Vector3(46f, 1f, 46f), Quaternion.identity));
            WallWithHoles(shell, false, -AtHalf - 0.5f, -AtHalf, AtHalf, 0f, AtH, T, new List<(float, float, float, float)> { (-3.4f, 3.4f, 0f, 5.4f) });   // the corridor from Outpost Zero
            WallWithHoles(shell, false, AtHalf + 0.5f, -AtHalf, AtHalf, 0f, AtH, T, new List<(float, float, float, float)> { (0f, 8f, 0f, 4.4f) });
            WallWithHoles(shell, true, -AtHalf - 0.5f, -AtHalf, AtHalf, 0f, AtH, T, new List<(float, float, float, float)>());
            WallWithHoles(shell, true, AtHalf + 0.5f, -AtHalf, AtHalf, 0f, AtH, T, new List<(float, float, float, float)>());
            Merged(root, "Atrium Shell", shell, A.Concrete, 3f, true, SurfaceKind.Concrete, 0.05f);

            // pillars (to rebound between) and I-beams (to pinch-climb)
            var pillars = new List<(Vector3, Vector3, Quaternion)>(); var beams = new List<(Vector3, Vector3, Quaternion)>();
            foreach (var (px, pz) in new[] { (-10f, -10f), (10f, -10f), (-10f, 10f), (10f, 10f), (0f, 12f), (0f, -2f) })
                pillars.Add((new Vector3(px, AtH / 2, pz), new Vector3(2f, AtH, 2f), Quaternion.identity));
            foreach (var (px, pz) in new[] { (-5f, 6f), (5f, 6f), (-6f, -6f), (6f, -4f) })     // narrow pillars about a body-width apart
                pillars.Add((new Vector3(px, AtH / 2, pz), new Vector3(0.7f, AtH, 0.7f), Quaternion.identity));
            foreach (float z in new[] { -14f, 0f, 14f })
            {
                beams.Add((new Vector3(-20.9f, AtH / 2, z), new Vector3(0.5f, AtH, 1.2f), Quaternion.identity));
                beams.Add((new Vector3(-20.7f, AtH / 2, z + 0.55f), new Vector3(0.9f, AtH, 0.2f), Quaternion.identity));
                beams.Add((new Vector3(20.9f, AtH / 2, z), new Vector3(0.5f, AtH, 1.2f), Quaternion.identity));
            }
            Merged(root, "Pillars", pillars, A.Concrete, 3f, true, SurfaceKind.Concrete, 0.05f);
            Merged(root, "I-Beams", beams, A.Steel, 2f, true, SurfaceKind.Metal, 0.08f);

            // rusted catwalks on two levels, ringing the hall, with gaps and missing railings
            var walk = new List<(Vector3, Vector3, Quaternion)>(); var rail = new List<(Vector3, Vector3, Quaternion)>();
            foreach (float y in new[] { 7f, SlideY })
            {
                for (int side = 0; side < 4; side++)
                {
                    bool alongX = side < 2;
                    float fixedC = (side % 2 == 0 ? -1f : 1f) * 18f;
                    float pos = -18f;
                    int gaps = 0;
                    while (pos < 18f)
                    {
                        float len = 4f + (float)rng.NextDouble() * 5f;
                        if (pos + len > 18f) len = 18f - pos;
                        bool gap = pos > -14f && pos < 14f && rng.NextDouble() < 0.28 && gaps < 2;
                        if (gap) { len = 5.5f; gaps++; }
                        else
                        {
                            Vector3 c = alongX ? new Vector3(pos + len / 2, y - 0.15f, fixedC) : new Vector3(fixedC, y - 0.15f, pos + len / 2);
                            Vector3 sz = alongX ? new Vector3(len, 0.3f, 3f) : new Vector3(3f, 0.3f, len);
                            walk.Add((c, sz, Quaternion.identity));
                            for (float q = pos; q < pos + len; q += 2.5f)
                                if (rng.NextDouble() < 0.7)
                                    rail.Add((alongX ? new Vector3(q, y + 0.55f, fixedC + (fixedC < 0 ? 1.4f : -1.4f)) : new Vector3(fixedC + (fixedC < 0 ? 1.4f : -1.4f), y + 0.55f, q), new Vector3(0.1f, 1.1f, 0.1f), Quaternion.identity));
                            if (rng.NextDouble() < 0.55)
                                rail.Add((alongX ? new Vector3(pos + len / 2, y + 1.05f, fixedC + (fixedC < 0 ? 1.4f : -1.4f)) : new Vector3(fixedC + (fixedC < 0 ? 1.4f : -1.4f), y + 1.05f, pos + len / 2), alongX ? new Vector3(len, 0.08f, 0.08f) : new Vector3(0.08f, 0.08f, len), Quaternion.identity));
                        }
                        pos += len;
                    }
                }
                // a cross bridge with a leap-wide gap in the middle
                walk.Add((new Vector3(-11f, y - 0.15f, 0f), new Vector3(14f, 0.3f, 2.4f), Quaternion.identity));
                walk.Add((new Vector3(11f, y - 0.15f, 0f), new Vector3(14f, 0.3f, 2.4f), Quaternion.identity));
            }
            Merged(root, "Catwalks", walk, A.Grate, 2f, true, SurfaceKind.MetalGrate, 0.1f);
            Merged(root, "Railings", rail, A.Rust, 2f, true, SurfaceKind.Metal, 0.08f);

            // hanging power cables
            var cables = new List<(Vector3, Vector3, Quaternion)>();
            for (int i = 0; i < 16; i++)
            {
                float x = (float)rng.NextDouble() * 34f - 17f, z = (float)rng.NextDouble() * 34f - 17f, len = 6f + (float)rng.NextDouble() * 9f;
                cables.Add((new Vector3(x, AtH - len / 2, z), new Vector3(0.14f, len, 0.14f), Quaternion.identity));
            }
            Merged(root, "Cables", cables, A.ConcreteDark, 1f, true, SurfaceKind.Metal, 0.05f);

            // roots through the cracked walls, and glowing moss
            var rootParts = new List<(Mesh, Matrix4x4)>(); var mossParts = new List<(Mesh, Matrix4x4)>();
            var cone = Shapes.Cone(5); var box = Shapes.Box();
            for (int i = 0; i < 26; i++)
            {
                int wall = rng.Next(4);
                float t = (float)rng.NextDouble() * 38f - 19f, top = 8f + (float)rng.NextDouble() * 14f, len = 5f + (float)rng.NextDouble() * 8f;
                Vector3 p = wall == 0 ? new Vector3(-21.3f, top - len / 2, t) : wall == 1 ? new Vector3(21.3f, top - len / 2, t) : wall == 2 ? new Vector3(t, top - len / 2, -21.3f) : new Vector3(t, top - len / 2, 21.3f);
                rootParts.Add((cone, Matrix4x4.TRS(p, Quaternion.Euler(180f, 0f, (float)rng.NextDouble() * 10f), new Vector3(0.7f, len, 0.7f))));
            }
            for (int i = 0; i < 46; i++)
            {
                int wall = rng.Next(4);
                float t = (float)rng.NextDouble() * 40f - 20f, y = 1f + (float)rng.NextDouble() * 19f, s = 0.6f + (float)rng.NextDouble() * 1.6f;
                Vector3 p = wall == 0 ? new Vector3(-21.45f, y, t) : wall == 1 ? new Vector3(21.45f, y, t) : wall == 2 ? new Vector3(t, y, -21.45f) : new Vector3(t, y, 21.45f);
                mossParts.Add((box, Matrix4x4.TRS(p, Quaternion.identity, wall < 2 ? new Vector3(0.05f, s, s) : new Vector3(s, s, 0.05f))));
            }
            var rootObj = new GameObject("Roots"); rootObj.transform.SetParent(root, false);
            MergeMeshes(root, "Roots", rootParts, A.Root);
            MergeMeshes(root, "Glowing Moss", mossParts, A.Moss);
            for (int i = 0; i < 10; i++)   // grabbable roots
            {
                int wall = rng.Next(2);
                float z = (float)rng.NextDouble() * 30f - 15f, y = 3f + (float)rng.NextDouble() * 12f;
                Shape(root, "Root Handhold", Shapes.Sphere(6, 5), A.Root, new Vector3(wall == 0 ? -20.7f : 20.7f, y, z), new Vector3(0.5f, 1.4f, 0.5f), new Vector3(0f, 0f, 20f), true, SurfaceKind.Wood, 0.01f);
            }

            // observation booths on the north wall, tier one: tempered glass fronts you can smash through (loud!)
            for (int b = 0; b < 3; b++)
            {
                float bx = -12f + b * 12f, by = 7f;
                var g = Group(root, "Observation Booth " + (b + 1));
                Box(g, "Booth Floor", new Vector3(bx, by - 0.15f, 18.8f), new Vector3(7f, 0.3f, 6.2f), A.Steel, 2f, true, SurfaceKind.Metal, 0.08f);
                Box(g, "Booth Roof", new Vector3(bx, by + 3.5f, 18.8f), new Vector3(7f, 0.3f, 6.2f), A.Steel, 2f, true, SurfaceKind.Metal, 0.08f);
                Box(g, "Booth Side", new Vector3(bx - 3.4f, by + 1.7f, 18.8f), new Vector3(0.2f, 3.4f, 6.2f), A.Steel, 2f, true, SurfaceKind.Metal, 0.08f);
                Box(g, "Booth Side", new Vector3(bx + 3.4f, by + 1.7f, 18.8f), new Vector3(0.2f, 3.4f, 6.2f), A.Steel, 2f, true, SurfaceKind.Metal, 0.08f);
                Box(g, "Booth Sill", new Vector3(bx, by + 0.45f, 15.8f), new Vector3(6.8f, 0.9f, 0.2f), A.Steel, 2f, true, SurfaceKind.Metal, 0.08f);
                for (int p = 0; p < 3; p++)
                {
                    var pane = Box(g, "Observation Glass", new Vector3(bx - 2.2f + p * 2.2f, by + 2.2f, 15.8f), new Vector3(2.1f, 2.5f, 0.07f), A.Glass, 1f, true, SurfaceKind.Glass, 0.1f);
                    pane.AddComponent<GlassPane>();
                }
                Box(g, "Booth Desk", new Vector3(bx, by + 0.5f, 19.5f), new Vector3(4f, 1f, 1f), A.Metal, 1f, true, SurfaceKind.Metal, 0.05f);
                Node(g, new Vector3(bx, by + 1.3f, 19.5f), LootTier.Mid);
            }

            // hanging fluorescent tubes (they buzz and flicker)
            for (int i = 0; i < 14; i++)
            {
                float x = -15f + (i % 5) * 7.5f, z = -12f + (i / 5) * 12f;
                var tube = Box(root, "Hanging Tube", new Vector3(x, AtH - 3.2f, z), new Vector3(3.2f, 0.12f, 0.3f), A.PanelOn, 1f, false);
                var f = tube.AddComponent<FlickerLight>();
                f.panel = tube.GetComponent<Renderer>(); f.on = A.PanelOn; f.off = A.PanelOff; f.chance = 0.45f;
                foreach (float dx in new[] { -1.4f, 1.4f }) Box(root, "Hanger", new Vector3(x + dx, AtH - 1.6f, z), new Vector3(0.04f, 3.2f, 0.04f), A.Steel, 1f, false);
            }
            // a few real lights, and drifting dust
            foreach (var (lx, ly, lz) in new[] { (-12f, 5f, -12f), (12f, 5f, 12f), (0f, 12f, 0f) })
            {
                var lg = new GameObject("Atrium Light"); lg.transform.SetParent(root, false); lg.transform.position = new Vector3(lx, ly, lz);
                var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 18f; l.intensity = 1.1f; l.color = new Color(0.8f, 0.9f, 0.75f); l.shadows = LightShadows.None;
            }
            var dust = new GameObject("Dust Motes");
            dust.transform.SetParent(root, false);
            dust.transform.position = new Vector3(0f, AtH / 2, 0f);
            var ps = dust.AddComponent<ParticleSystem>();
            var main = ps.main; main.loop = true; main.startLifetime = 14f; main.startSpeed = 0.15f; main.startSize = 0.05f; main.maxParticles = 220; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emi = ps.emission; emi.rateOverTime = 16f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(40f, 20f, 40f);
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = A.Dust;

            // signage: sector number and directions
            Sign(root, "SECTOR 2\nCENTRAL ATRIUM", new Vector3(0f, 4.2f, -21.4f), Vector3.forward, 0.3f);
            Sign(root, "LABS  >", new Vector3(21.4f, 3.4f, 4f), Vector3.left, 0.2f);
            Sign(root, "REACTOR  ~", new Vector3(0f, 3.4f, -21.4f), Vector3.forward, 0.18f, false, new Color(1f, 0.6f, 0.2f));
            Sign(root, "< OUTPOST ZERO\nSAFE LOBBY", new Vector3(-21.4f, 6.4f, 0f), Vector3.right, 0.17f);
            Box(root, "Arrow Stripe", new Vector3(16f, 0.02f, 4f), new Vector3(8f, 0.02f, 0.25f), A.PaintYellow, 1f, false);
            Box(root, "Arrow Stripe", new Vector3(0f, 0.02f, -9f), new Vector3(0.25f, 0.02f, 6f), A.PaintYellow, 1f, false);

            // the generator core: a glowing reactor column with spinning rings, a landmark in the middle of the hall
            var core = Group(root, "Generator Core");
            Shape(core, "Core Base", Shapes.Cylinder(12), A.Steel, new Vector3(-12f, 0.6f, 0f), new Vector3(5.6f, 1.2f, 5.6f), null, true, SurfaceKind.Metal, 0.05f);
            Shape(core, "Core Column", Shapes.Cylinder(12), A.CrystalCyan, new Vector3(-12f, 5.5f, 0f), new Vector3(2.6f, 9f, 2.6f), null, true, SurfaceKind.Metal, 0.05f);
            Shape(core, "Core Cap", Shapes.Cylinder(12), A.Steel, new Vector3(-12f, 10.4f, 0f), new Vector3(4.2f, 0.8f, 4.2f), null, true, SurfaceKind.Metal, 0.05f);
            for (int i = 0; i < 4; i++)
            {
                var ring = Shape(core, "Core Ring", Shapes.Cylinder(16), A.Rust, new Vector3(-12f, 2.5f + i * 2.2f, 0f), new Vector3(4.4f, 0.18f, 4.4f));
                var sp = ring.AddComponent<Spinner>(); sp.axis = Vector3.up; sp.degreesPerSecond = (i % 2 == 0 ? 1f : -1f) * (25f + i * 12f);
                Box(ring.transform, "Ring Nub", new Vector3(-12f + 2.3f, 2.5f + i * 2.2f, 0f), new Vector3(0.5f, 0.3f, 0.5f), A.PaintYellow, 1f, false);
            }
            var coreLight = new GameObject("Core Light"); coreLight.transform.SetParent(core, false); coreLight.transform.position = new Vector3(-12f, 5f, 0f);
            var cl = coreLight.AddComponent<Light>(); cl.type = LightType.Point; cl.range = 20f; cl.intensity = 1.6f; cl.color = new Color(0.3f, 0.9f, 1f); cl.shadows = LightShadows.None;
            Sign(core, "REACTOR CORE 02", new Vector3(-12f, 11.5f, 2.5f), Vector3.back, 0.22f, true);

            // a huge ventilation fan in the north wall, turning behind a grate
            var fan = Group(root, "Ventilation Fan");
            Box(fan, "Fan Housing", new Vector3(0f, 13f, 21.2f), new Vector3(12f, 12f, 0.5f), A.ConcreteDark, 2f, false);
            var hub = Shape(fan, "Fan Hub", Shapes.Cylinder(8), A.Steel, new Vector3(0f, 13f, 20.8f), new Vector3(1.2f, 0.5f, 1.2f), new Vector3(90f, 0f, 0f));
            var fs = hub.AddComponent<Spinner>(); fs.axis = Vector3.up; fs.degreesPerSecond = 140f;
            for (int i = 0; i < 6; i++)
                Box(hub.transform, "Fan Blade", new Vector3(0f, 13f, 20.8f) + Quaternion.Euler(0f, 0f, i * 60f) * new Vector3(0f, 2.4f, 0f), new Vector3(0.9f, 4.2f, 0.08f), A.Rust, 1f, false).transform.rotation = Quaternion.Euler(0f, 0f, i * 60f) * Quaternion.Euler(0f, 18f, 0f);
            for (int i = -2; i <= 2; i++) Box(fan, "Fan Grate Bar", new Vector3(i * 2.4f, 13f, 20.6f), new Vector3(0.12f, 11f, 0.12f), A.Steel, 1f, false);
            for (int i = -2; i <= 2; i++) Box(fan, "Fan Grate Bar", new Vector3(0f, 13f + i * 2.4f, 20.6f), new Vector3(11f, 0.12f, 0.12f), A.Steel, 1f, false);
            fan.gameObject.AddComponent<SteamVent>();

            DetailAtrium(root);

            // ground-floor loot nodes, monsters, and the navigation grid
            var props = Group(root, "Loot and Cover");
            for (int i = 0; i < 16; i++)
            {
                float x = (float)rng.NextDouble() * 36f - 18f, z = (float)rng.NextDouble() * 36f - 18f;
                if (CoolingHole.Contains(new Vector2(x, z))) continue;
                Box(props, "Crate", new Vector3(x, 0.5f, z), new Vector3(1f, 1f, 1f), A.Beam, 1.5f, true, SurfaceKind.Wood, 0.03f);
                Node(props, new Vector3(x, 1.2f, z), LootTier.Scrap);
            }
            foreach (float y in new[] { 7f, SlideY })
                for (int i = 0; i < 4; i++) Node(props, new Vector3(-16f + i * 10.5f, y + 0.4f, i % 2 == 0 ? 18f : -18f), y > 10f ? LootTier.Mid : LootTier.Scrap);

            var blocked = new List<Rect>();
            foreach (var (px, pz) in new[] { (-10f, -10f), (10f, -10f), (-10f, 10f), (10f, 10f), (0f, 12f), (0f, -2f) }) blocked.Add(new Rect(px - 1.8f, pz - 1.8f, 3.6f, 3.6f));
            blocked.Add(new Rect(CoolingHole.xMin - 1.5f, CoolingHole.yMin - 1.5f, CoolingHole.width + 3f, CoolingHole.height + 3f));
            blocked.Add(new Rect(-15f, -3f, 6f, 6f));
            _atriumNav = MakeHallNav(root, "Atrium Nav", new Vector3(-22f, 0f, -22f), 22, 22, 2f, blocked);
            var wps = new[] { new Vector3(-15f, 0f, -15f), new Vector3(15f, 0f, -15f), new Vector3(15f, 0f, 8f), new Vector3(-15f, 0f, 15f), new Vector3(0f, 0f, 5f) };
            NewMonster(root, _atriumNav, new Vector3(-15f, 0f, -15f), wps);
            NewMonster(root, _atriumNav, new Vector3(15f, 0f, 15f), wps);

            var sp = new GameObject("Atrium Spawn").transform; sp.SetParent(root, false); sp.position = new Vector3(0f, 0.05f, 6f);
            _atriumSpawn = sp;
            AddZone(root, "Atrium Atmosphere", Zone.Atrium, new Bounds(new Vector3(0f, 10f, 0f), new Vector3(47f, 24f, 47f)),
                new Color(0.1f, 0.12f, 0.1f), 0.014f, new Color(0.2f, 0.22f, 0.2f), 0f, false, Sfx.Drip(), 0.2f);
        }
    }
}
