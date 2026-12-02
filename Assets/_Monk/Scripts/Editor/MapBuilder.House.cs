using System.Collections.Generic;
using Monk.Locomotion;
using Monk.World;
using Monk.Gameplay;
using UnityEngine;

namespace Monk.EditorTools
{
    /// <summary>
    /// The houses: a two-storey cream clapboard block with white trim, a gabled brown roof, white four-pane windows
    /// and a lower tan wing, as in the reference picture. Each has a kitchen (food and water), a stair, and beds.
    /// House-local axes: x right, y up, z toward the front (the door side). Origin: centre of the main block at ground level.
    /// </summary>
    public static partial class MapBuilder
    {
        private struct HouseHole { public float c, w, y0, y1; public HouseHole(float c, float w, float y0, float y1) { this.c = c; this.w = w; this.y0 = y0; this.y1 = y1; } }

        private sealed class HouseCtx
        {
            public Transform root;
            public readonly Dictionary<string, Transform> groups = new Dictionary<string, Transform>();
            public int index;
        }

        private static HouseCtx _h;
        private const float WT = 0.25f;      // wall thickness
        private const float F0 = 0.2f;       // ground floor top
        private const float F1 = 3.4f;       // first floor top

        private static Transform HG(string name)
        {
            if (_h.groups.TryGetValue(name, out var t)) return t;
            var go = new GameObject(name);
            go.transform.SetParent(_h.root, false);
            SurfaceFor(name, out var kind, out float slip, out bool has);
            if (has)
            {
                var sp = go.AddComponent<SurfaceProperties>();
                sp.kind = kind;
                sp.slipPercentage = slip;
            }
            _h.groups[name] = go.transform;
            return go.transform;
        }

        private static Vector3 HL(float x, float y, float z) => _h.root.TransformPoint(new Vector3(x, y, z));
        private static Vector3 HL(Vector3 v) => _h.root.TransformPoint(v);

        private static GameObject HBox(string group, Vector3 localCentre, Vector3 size, Material mat, float tile = 2f,
            bool collider = true, Quaternion? localRot = null)
        {
            var go = Part("Part", HG(group), HL(localCentre), size, mat, tile, collider);
            if (localRot.HasValue) go.transform.localRotation = localRot.Value;
            return go;
        }

        private static GameObject HPrim(PrimitiveType type, string group, Vector3 localPos, Vector3 scale, Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(HG(group), false);
            go.transform.position = HL(localPos);
            go.transform.rotation = _h.root.rotation;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            NoShadows(go);
            return go;
        }

        private static Material Tinted(Material m, Color c) => new Material(m) { color = c };

        // ------------------------------------------------------------- wall pieces

        /// <summary>
        /// A wall run with openings. alongX: the wall runs along x at z = fixedC (else along z at x = fixedC).
        /// inward: +1/-1, the direction of the room along the thin axis. The inside face gets a plaster skin.
        /// </summary>
        private static void HWall(bool alongX, float fixedC, float a0, float a1, float y0, float y1, float inward,
            Material outer, List<HouseHole> holes)
        {
            void Piece(float p0, float p1, float q0, float q1)
            {
                if (p1 - p0 < 0.02f || q1 - q0 < 0.02f) return;
                float pm = (p0 + p1) * 0.5f, qm = (q0 + q1) * 0.5f;
                Vector3 centre = alongX ? new Vector3(pm, qm, fixedC) : new Vector3(fixedC, qm, pm);
                Vector3 size = alongX ? new Vector3(p1 - p0, q1 - q0, WT) : new Vector3(WT, q1 - q0, p1 - p0);
                HBox("Wood", centre, size, outer, 2f);

                float off = inward * (WT * 0.5f + 0.011f);
                Vector3 c2 = alongX ? new Vector3(pm, qm, fixedC + off) : new Vector3(fixedC + off, qm, pm);
                Vector3 s2 = alongX ? new Vector3(p1 - p0, q1 - q0, 0.02f) : new Vector3(0.02f, q1 - q0, p1 - p0);
                HBox("Wood", c2, s2, M.Plaster, 2f, false);
            }

            holes.Sort((p, q) => p.c.CompareTo(q.c));
            float cursor = a0;
            foreach (var h in holes)
            {
                Piece(cursor, h.c - h.w * 0.5f, y0, y1);
                Piece(h.c - h.w * 0.5f, h.c + h.w * 0.5f, y0, h.y0);
                Piece(h.c - h.w * 0.5f, h.c + h.w * 0.5f, h.y1, y1);
                cursor = h.c + h.w * 0.5f;
            }
            Piece(cursor, a1, y0, y1);
        }

        /// <summary>A four-pane window: glass that glows at night, a white frame and muntins, and a sill.</summary>
        private static void HWindow(bool alongX, float fixedC, HouseHole h, float inward)
        {
            float cy = (h.y0 + h.y1) * 0.5f, hh = h.y1 - h.y0;
            float outside = -inward;
            Vector3 P(float a, float y, float dz) => alongX ? new Vector3(a, y, fixedC + dz) : new Vector3(fixedC + dz, y, a);
            Vector3 S(float along, float y, float thin) => alongX ? new Vector3(along, y, thin) : new Vector3(thin, y, along);

            HBox("Glass", P(h.c, cy, 0f), S(h.w, hh, 0.04f), M.WindowGlass, 1f);
            float fz = outside * 0.09f;
            HBox("Wood", P(h.c, h.y1 + 0.04f, fz), S(h.w + 0.2f, 0.08f, 0.1f), M.Trim, 1f, false);
            HBox("Wood", P(h.c, h.y0 - 0.03f, outside * 0.13f), S(h.w + 0.3f, 0.06f, 0.22f), M.Trim, 1f, false);
            HBox("Wood", P(h.c - h.w * 0.5f - 0.04f, cy, fz), S(0.08f, hh + 0.1f, 0.1f), M.Trim, 1f, false);
            HBox("Wood", P(h.c + h.w * 0.5f + 0.04f, cy, fz), S(0.08f, hh + 0.1f, 0.1f), M.Trim, 1f, false);
            HBox("Wood", P(h.c, cy, outside * 0.05f), S(0.04f, hh, 0.05f), M.Trim, 1f, false);
            HBox("Wood", P(h.c, cy, outside * 0.05f), S(h.w, 0.04f, 0.05f), M.Trim, 1f, false);
        }

        private static void HDoorFrame(bool alongX, float fixedC, HouseHole h, float inward, bool leaf)
        {
            float outside = -inward;
            Vector3 P(float a, float y, float dz) => alongX ? new Vector3(a, y, fixedC + dz) : new Vector3(fixedC + dz, y, a);
            Vector3 S(float along, float y, float thin) => alongX ? new Vector3(along, y, thin) : new Vector3(thin, y, along);
            float hh = h.y1 - h.y0;
            HBox("Wood", P(h.c, h.y1 + 0.05f, outside * 0.08f), S(h.w + 0.3f, 0.1f, 0.12f), M.Trim, 1f, false);
            HBox("Wood", P(h.c - h.w * 0.5f - 0.07f, h.y0 + hh * 0.5f, outside * 0.08f), S(0.1f, hh, 0.12f), M.Trim, 1f, false);
            HBox("Wood", P(h.c + h.w * 0.5f + 0.07f, h.y0 + hh * 0.5f, outside * 0.08f), S(0.1f, hh, 0.12f), M.Trim, 1f, false);
            if (!leaf) return;
            // the door itself, left ajar
            var door = HBox("Wood", P(h.c + h.w * 0.5f - 0.05f, h.y0 + hh * 0.5f, outside * 0.25f), S(0.06f, hh - 0.05f, h.w - 0.1f), M.WoodFloor, 1f);
            door.transform.RotateAround(HL(P(h.c + h.w * 0.5f, 0f, 0f)), _h.root.up, 78f * (alongX ? -inward : inward));
        }

        // ------------------------------------------------------------------ house

        private static Transform BuildHouse(int index, HousePlot plot)
        {
            var root = new GameObject("House " + (index + 1)).transform;
            root.SetParent(_root, false);
            if (plot.floating)
                root.SetPositionAndRotation(new Vector3(plot.pos.x, plot.baseY + 46f, plot.pos.z), Quaternion.Euler(0f, plot.yaw, 180f));
            else
                root.SetPositionAndRotation(new Vector3(plot.pos.x, plot.baseY - plot.sink, plot.pos.z), Quaternion.Euler(plot.tiltX, plot.yaw, plot.tiltZ));
            _h = new HouseCtx { root = root, index = index };

            Color[] tints = { Color.white, new Color(1f, 0.96f, 0.96f), new Color(0.97f, 1f, 0.9f) };
            Material siding = Tinted(M.SidingCream, tints[plot.variant % tints.Length]);
            Material wing = M.SidingTan;

            BuildShell(siding, wing);
            BuildRoof(siding);
            BuildInterior(plot);
            if (index == SuburbLayout.SafeHouse) BuildSafeHouseExtras();
            return root;
        }

        /// <summary>The safe house: a green lamp over the door, and a flat deck on the roof ridge with a big red button.</summary>
        private static void BuildSafeHouseExtras()
        {
            var lamp = HPrim(PrimitiveType.Sphere, "Wood", new Vector3(-6.3f, 3.0f, 5.1f), Vector3.one * 0.35f, M.LedGreen, false);
            lamp.name = "Safe Lamp";
            var lg = new GameObject("Safe Light");
            lg.transform.SetParent(HG("Wood"), false);
            lg.transform.position = HL(new Vector3(-6.3f, 3.0f, 5.6f));
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 14f;
            l.intensity = 1.6f;
            l.color = new Color(0.3f, 1f, 0.45f);
            l.shadows = LightShadows.None;

            HBox("Wood", new Vector3(0f, 8.85f, 0f), new Vector3(0.7f, 0.5f, 1.8f), M.Trim, 1f);
            HBox("Wood", new Vector3(0f, 9.2f, 0f), new Vector3(1.7f, 0.12f, 1.8f), M.TowerWhite, 1f);
            var baseDisc = HPrim(PrimitiveType.Cylinder, "Metal", new Vector3(0f, 9.3f, 0f), new Vector3(0.5f, 0.05f, 0.5f), M.Rack);
            baseDisc.name = "Button Base";
            var cap = HPrim(PrimitiveType.Cylinder, "Metal", new Vector3(0f, 9.4f, 0f), new Vector3(0.34f, 0.07f, 0.34f), M.LampRed);
            cap.name = "Big Red Button";
            cap.AddComponent<CrashTrigger>();
        }

        private static void BuildShell(Material siding, Material wing)
        {
            // Foundations and floors.
            HBox("Masonry", new Vector3(0f, -0.33f, 0f), new Vector3(8.6f, 0.94f, 9.6f), M.Brick, 1f);
            HBox("Masonry", new Vector3(-6.5f, -0.33f, 1.5f), new Vector3(5.5f, 0.94f, 6.6f), M.Brick, 1f);
            HBox("Wood", new Vector3(0f, 0.17f, 0f), new Vector3(7.75f, 0.06f, 8.75f), M.WoodFloor, 2f);
            HBox("Wood", new Vector3(-6.5f, 0.17f, 1.5f), new Vector3(4.75f, 0.06f, 5.75f), M.WoodFloor, 2f);

            // Ground floor, main block.
            HWall(true, 4.5f, -4.125f, 4.125f, F0, 3.2f, -1f, siding, new List<HouseHole>
                { new HouseHole(-2.6f, 1.2f, 1.1f, 2.5f), new HouseHole(0f, 1.2f, 1.1f, 2.5f), new HouseHole(2.6f, 1.2f, 1.1f, 2.5f) });
            HWall(true, -4.5f, -4.125f, 4.125f, F0, 3.2f, 1f, siding, new List<HouseHole>
                { new HouseHole(-2f, 1.2f, 1.1f, 2.5f), new HouseHole(2f, 1.2f, 1.1f, 2.5f) });
            HWall(false, 4f, -4.375f, 4.375f, F0, 3.2f, -1f, siding, new List<HouseHole> { new HouseHole(-1.2f, 1.2f, 1.1f, 2.5f) });
            HWall(false, -4f, -4.375f, 4.375f, F0, 3.2f, 1f, siding, new List<HouseHole> { new HouseHole(1.5f, 1.4f, F0, 2.4f) });

            // Upper floor.
            HWall(true, 4.5f, -4.125f, 4.125f, F1, 6.4f, -1f, siding, new List<HouseHole>
                { new HouseHole(-2f, 1.2f, 4.3f, 5.7f), new HouseHole(2f, 1.2f, 4.3f, 5.7f) });
            HWall(true, -4.5f, -4.125f, 4.125f, F1, 6.4f, 1f, siding, new List<HouseHole>
                { new HouseHole(-2f, 1.2f, 4.3f, 5.7f), new HouseHole(2f, 1.2f, 4.3f, 5.7f) });
            HWall(false, 4f, -4.375f, 4.375f, F1, 6.4f, -1f, siding, new List<HouseHole> { new HouseHole(0f, 1.2f, 4.3f, 5.7f) });
            HWall(false, -4f, -4.375f, 4.375f, F1, 6.4f, 1f, siding, new List<HouseHole> { new HouseHole(0f, 1.2f, 4.3f, 5.7f) });

            // Tan wing with the front door (the kitchen).
            HWall(true, 4.5f, -9.125f, -3.875f, F0, 3.0f, -1f, wing, new List<HouseHole>
                { new HouseHole(-6.3f, 1.1f, F0, 2.4f), new HouseHole(-8.2f, 0.9f, 1.2f, 2.4f) });
            HWall(true, -1.5f, -9.125f, -3.875f, F0, 3.0f, 1f, wing, new List<HouseHole> { new HouseHole(-6.5f, 1.0f, 1.2f, 2.4f) });
            HWall(false, -9f, -1.375f, 4.375f, F0, 3.0f, 1f, wing, new List<HouseHole> { new HouseHole(1.5f, 1.0f, 1.2f, 2.4f) });

            // Windows (glass, frames, sills) and the front door.
            foreach (float x in new[] { -2.6f, 0f, 2.6f }) HWindow(true, 4.5f, new HouseHole(x, 1.2f, 1.1f, 2.5f), -1f);
            foreach (float x in new[] { -2f, 2f }) HWindow(true, -4.5f, new HouseHole(x, 1.2f, 1.1f, 2.5f), 1f);
            HWindow(false, 4f, new HouseHole(-1.2f, 1.2f, 1.1f, 2.5f), -1f);
            foreach (float x in new[] { -2f, 2f })
            {
                HWindow(true, 4.5f, new HouseHole(x, 1.2f, 4.3f, 5.7f), -1f);
                HWindow(true, -4.5f, new HouseHole(x, 1.2f, 4.3f, 5.7f), 1f);
            }
            HWindow(false, 4f, new HouseHole(0f, 1.2f, 4.3f, 5.7f), -1f);
            HWindow(false, -4f, new HouseHole(0f, 1.2f, 4.3f, 5.7f), 1f);
            HWindow(true, 4.5f, new HouseHole(-8.2f, 0.9f, 1.2f, 2.4f), -1f);
            HWindow(true, -1.5f, new HouseHole(-6.5f, 1.0f, 1.2f, 2.4f), 1f);
            HWindow(false, -9f, new HouseHole(1.5f, 1.0f, 1.2f, 2.4f), 1f);
            HDoorFrame(true, 4.5f, new HouseHole(-6.3f, 1.1f, F0, 2.4f), -1f, true);
            HDoorFrame(false, -4f, new HouseHole(1.5f, 1.4f, F0, 2.4f), 1f, false);

            // Floors between and above.
            Material floor = M.WoodFloor;
            const float hx = 3.875f, hz = 4.375f, stairL = 2.0f, stairR = 3.6f, openA = -3.15f, openB = 0.9f;
            HBox("Wood", new Vector3((-hx + stairL) * 0.5f, 3.3f, 0f), new Vector3(stairL + hx, 0.2f, 2f * hz), floor, 2f);
            HBox("Wood", new Vector3((stairL + hx) * 0.5f, 3.3f, (-hz + openA) * 0.5f), new Vector3(hx - stairL, 0.2f, openA + hz), floor, 2f);
            HBox("Wood", new Vector3((stairL + hx) * 0.5f, 3.3f, (openB + hz) * 0.5f), new Vector3(hx - stairL, 0.2f, hz - openB), floor, 2f);
            HBox("Wood", new Vector3((stairR + hx) * 0.5f, 3.3f, (openA + openB) * 0.5f), new Vector3(hx - stairR, 0.2f, openB - openA), floor, 2f);
            HBox("Wood", new Vector3(0f, 6.5f, 0f), new Vector3(2f * hx + 0.1f, 0.2f, 2f * hz + 0.1f), M.Plaster, 2f);
            HBox("Wood", new Vector3(-6.5f, 3.1f, 1.5f), new Vector3(4.75f, 0.2f, 5.75f), M.Plaster, 2f);

            // Stairs up the east side.
            for (int k = 0; k < 10; k++)
            {
                float top = F0 + 0.32f * (k + 1);
                float zc = openB - 0.45f * (k + 0.5f);
                HBox("Wood", new Vector3((stairL + stairR) * 0.5f, (top + 0.14f) * 0.5f, zc), new Vector3(stairR - stairL, top - 0.14f, 0.45f), floor, 1f);
            }

            // White trim: corner boards and a belt line between the floors.
            foreach (float sx in new[] { -4.125f, 4.125f })
                foreach (float sz in new[] { -4.5f, 4.5f })
                    HBox("Wood", new Vector3(sx + Mathf.Sign(sx) * 0.05f, 3.3f, sz + Mathf.Sign(sz) * 0.05f), new Vector3(0.2f, 6.3f, 0.2f), M.Trim, 1f, false);
            HBox("Wood", new Vector3(0f, 3.3f, 4.6f), new Vector3(8.5f, 0.12f, 0.1f), M.Trim, 1f, false);
            HBox("Wood", new Vector3(0f, 3.3f, -4.6f), new Vector3(8.5f, 0.12f, 0.1f), M.Trim, 1f, false);
            HBox("Wood", new Vector3(4.15f, 3.3f, 0f), new Vector3(0.1f, 0.12f, 9.2f), M.Trim, 1f, false);
            HBox("Wood", new Vector3(-9.15f, 1.6f, 1.5f), new Vector3(0.2f, 2.8f, 0.2f), M.Trim, 1f, false);
            HBox("Wood", new Vector3(-9.15f, 1.6f, 4.6f), new Vector3(0.2f, 2.8f, 0.2f), M.Trim, 1f, false);

            // A step up to the front door and a porch light.
            HBox("Masonry", new Vector3(-6.3f, 0.05f, 5.1f), new Vector3(1.8f, 0.1f, 0.7f), M.Brick, 1f);
            Vector3 lampPos = new Vector3(-5.35f, 2.5f, 4.75f);
            HPrim(PrimitiveType.Sphere, "Wood", lampPos, Vector3.one * 0.16f, M.LedWhite, false);
            AddLight(lampPos + new Vector3(0f, -0.1f, 0.3f), 9f, 1.3f);
        }

        private static void BuildRoof(Material siding)
        {
            const float wallTop = 6.4f, rise = 2.6f, halfW = 4.125f, overhang = 0.6f, depth = 9f;
            float angle = Mathf.Atan2(rise, halfW);
            float sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
            float length = (halfW + overhang) / cos;
            var ridge = new Vector2(0f, wallTop + rise);
            Vector2 dirR = new Vector2(cos, -sin), perp = new Vector2(sin, cos);

            foreach (float side in new[] { 1f, -1f })
            {
                Vector2 d = new Vector2(dirR.x * side, dirR.y);
                Vector2 c = ridge + d * (length * 0.5f) - new Vector2(perp.x * side, perp.y) * 0.11f;
                HBox("Wood", new Vector3(c.x, c.y, 0f), new Vector3(length, 0.22f, depth + 1.2f), M.Shingle, 1.5f, true,
                    Quaternion.Euler(0f, 0f, -side * angle * Mathf.Rad2Deg));
            }
            HBox("Wood", new Vector3(0f, wallTop + rise + 0.05f, 0f), new Vector3(0.4f, 0.14f, depth + 1.3f), M.Shingle, 1f, false);

            // Gable ends, with the two round attic vents on the front.
            foreach (float z in new[] { 4.5f, -4.5f })
            {
                Vector3 centre = HL(0f, wallTop, z);
                var mesh = MeshKit.TrianglePrism(centre, halfW * 2f + 0.3f, rise, WT, 2f);
                var go = new GameObject("Gable");
                go.transform.SetParent(HG("Wood"), false);
                go.transform.position = centre;
                go.transform.rotation = _h.root.rotation;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = siding;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
                mc.convex = true;
            }
            foreach (float vx in new[] { -0.55f, 0.55f })
            {
                var vent = HPrim(PrimitiveType.Cylinder, "Wood", new Vector3(vx, wallTop + 1.15f, 4.66f), new Vector3(0.22f, 0.02f, 0.22f), M.Rack, false);
                vent.transform.rotation = _h.root.rotation * Quaternion.Euler(90f, 0f, 0f);
            }

            // Chimney, and the wing's low shed roof.
            HBox("Masonry", new Vector3(2.4f, 8.0f, -1.5f), new Vector3(0.9f, 3.2f, 0.9f), M.Brick, 1f);
            HBox("Wood", new Vector3(2.4f, 9.65f, -1.5f), new Vector3(1.1f, 0.12f, 1.1f), M.TowerWhite, 1f, false);
            HBox("Wood", new Vector3(-6.7f, 3.3f, 1.5f), new Vector3(5.9f, 0.2f, 6.9f), M.Shingle, 1.5f, true,
                Quaternion.Euler(0f, 0f, 4.4f));
        }

        // ---------------------------------------------------------------- interior

        private static void AddLight(Vector3 localPos, float range, float intensity)
        {
            var go = new GameObject("NightLight");
            go.transform.SetParent(HG("Wood"), false);
            go.transform.position = HL(localPos);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = range;
            l.color = new Color(1f, 0.82f, 0.5f);
            l.shadows = LightShadows.None;
            l.enabled = false;
            var nl = go.AddComponent<NightLight>();
            nl.lamp = l;
            nl.intensity = intensity;
        }

        private static void CeilingLamp(Vector3 localPos)
        {
            HPrim(PrimitiveType.Cylinder, "Wood", localPos + new Vector3(0f, 0.2f, 0f), new Vector3(0.02f, 0.2f, 0.02f), M.Rack, false);
            HPrim(PrimitiveType.Sphere, "Wood", localPos, Vector3.one * 0.22f, M.LedWhite, false);
            AddLight(localPos + new Vector3(0f, -0.2f, 0f), 10f, 1.5f);
        }

        private static void BuildBed(Vector3 pos, float yawDeg, Color blanket)
        {
            Quaternion q = Quaternion.Euler(0f, yawDeg, 0f);
            Vector3 P(float x, float y, float z) => pos + q * new Vector3(x, y, z);
            HBox("Wood", P(0f, 0.2f, 0f), new Vector3(1.1f, 0.4f, 2.1f), M.WoodFloor, 1f, true, q);
            HBox("Wood", P(0f, 0.65f, -1.02f), new Vector3(1.1f, 0.9f, 0.08f), M.WoodFloor, 1f, true, q);
            var mattress = HBox("Wood", P(0f, 0.5f, 0.05f), new Vector3(1.0f, 0.2f, 1.95f), Tinted(M.Fabric, new Color(0.95f, 0.95f, 0.92f)), 0.5f, true, q);
            mattress.name = "Bed";
            mattress.AddComponent<Bed>().sleepHours = 8f;
            HBox("Wood", P(0f, 0.64f, -0.72f), new Vector3(0.7f, 0.12f, 0.36f), Tinted(M.Fabric, Color.white), 0.5f, false, q);
            HBox("Wood", P(0f, 0.62f, 0.4f), new Vector3(1.04f, 0.07f, 1.3f), Tinted(M.Fabric, blanket), 0.5f, false, q);
        }

        private static void Food(Vector3 pos, int kind, float amount, float respawn)
        {
            GameObject go;
            switch (kind)
            {
                case 0: go = HPrim(PrimitiveType.Sphere, "Crates", pos, Vector3.one * 0.11f, Tinted(M.Plastic, new Color(0.8f, 0.1f, 0.08f))); break;   // apple
                case 1: go = HPrim(PrimitiveType.Cube, "Crates", pos, new Vector3(0.32f, 0.12f, 0.14f), Tinted(M.Plastic, new Color(0.82f, 0.62f, 0.3f))); break; // bread
                default: go = HPrim(PrimitiveType.Cylinder, "Crates", pos, new Vector3(0.09f, 0.055f, 0.09f), Tinted(M.Metal, new Color(0.75f, 0.2f, 0.15f))); break; // tin
            }
            go.name = "Food";
            var c = go.AddComponent<Consumable>();
            c.kind = Consumable.Kind.Food;
            c.amount = amount;
            c.respawnSeconds = respawn;
        }

        private static void WaterBottle(Vector3 pos, float amount, float respawn)
        {
            var go = HPrim(PrimitiveType.Cylinder, "Crates", pos, new Vector3(0.09f, 0.14f, 0.09f), M.JugWater);
            go.name = "Water Bottle";
            var c = go.AddComponent<Consumable>();
            c.kind = Consumable.Kind.Water;
            c.amount = amount;
            c.respawnSeconds = respawn;
        }

        private static void BuildInterior(HousePlot plot)
        {
            int i = _h.index;
            Color[] blankets = { new Color(0.75f, 0.2f, 0.2f), new Color(0.2f, 0.4f, 0.75f), new Color(0.3f, 0.6f, 0.35f), new Color(0.85f, 0.7f, 0.25f) };
            Color rugColor = new Color(0.55f + Rand(i, 1, 801) * 0.2f, 0.25f, 0.25f);

            // --- ground floor living room
            HBox("Wood", new Vector3(-1.0f, 0.45f, -3.7f), new Vector3(2.3f, 0.5f, 0.9f), Tinted(M.Fabric, new Color(0.45f, 0.5f, 0.6f)), 0.5f);
            HBox("Wood", new Vector3(-1.0f, 0.95f, -4.1f), new Vector3(2.3f, 0.6f, 0.25f), Tinted(M.Fabric, new Color(0.45f, 0.5f, 0.6f)), 0.5f);
            HBox("Wood", new Vector3(-2.25f, 0.7f, -3.7f), new Vector3(0.2f, 0.45f, 0.9f), Tinted(M.Fabric, new Color(0.4f, 0.45f, 0.55f)), 0.5f);
            HBox("Wood", new Vector3(0.25f, 0.7f, -3.7f), new Vector3(0.2f, 0.45f, 0.9f), Tinted(M.Fabric, new Color(0.4f, 0.45f, 0.55f)), 0.5f);
            HBox("Wood", new Vector3(-1.0f, 0.42f, -2.2f), new Vector3(1.1f, 0.4f, 0.6f), M.WoodFloor, 1f);
            HBox("Wood", new Vector3(-1.0f, 0.22f, -2.6f), new Vector3(3.2f, 0.02f, 2.2f), Tinted(M.Fabric, rugColor), 0.6f, false);
            HBox("Wood", new Vector3(-3.6f, 1.15f, -3.0f), new Vector3(0.35f, 1.9f, 1.4f), M.WoodFloor, 1f);
            for (int b = 0; b < 8; b++)
                HBox("Wood", new Vector3(-3.4f, 0.55f + (b / 4) * 0.7f + 0.3f, -3.55f + (b % 4) * 0.34f), new Vector3(0.18f, 0.4f, 0.2f),
                    Tinted(M.Plastic, Color.HSVToRGB(Rand(i, b, 810), 0.5f, 0.8f)), 1f, false);

            // --- a bed on the ground floor
            BuildBed(new Vector3(-2.7f, F0, 2.7f), 0f, blankets[i % blankets.Length]);
            HBox("Wood", new Vector3(-1.6f, 0.5f, 3.9f), new Vector3(0.45f, 0.6f, 0.45f), M.WoodFloor, 1f);
            WaterBottle(new Vector3(-1.6f, 0.9f, 3.9f), 0.2f, 150f);

            // --- kitchen in the wing: counters, sink and tap, fridge, table
            HBox("Wood", new Vector3(-6.5f, 0.65f, -1.05f), new Vector3(4.2f, 0.9f, 0.6f), M.Plastic, 1f);
            HBox("Wood", new Vector3(-6.5f, 1.12f, -1.05f), new Vector3(4.3f, 0.06f, 0.66f), M.WoodFloor, 1f);
            HBox("Masonry", new Vector3(-6.0f, 1.12f, -1.05f), new Vector3(0.8f, 0.04f, 0.5f), M.Metal, 1f, false);
            var tap = HPrim(PrimitiveType.Cylinder, "Metal", new Vector3(-6.0f, 1.32f, -1.3f), new Vector3(0.05f, 0.2f, 0.05f), M.Metal);
            tap.name = "Tap";
            var tc = tap.AddComponent<Consumable>();
            tc.kind = Consumable.Kind.Water;
            tc.amount = 0.35f;
            HPrim(PrimitiveType.Cylinder, "Metal", new Vector3(-6.0f, 1.45f, -1.2f), new Vector3(0.04f, 0.1f, 0.04f), M.Metal, false)
                .transform.rotation = _h.root.rotation * Quaternion.Euler(90f, 0f, 0f);
            var jug = HPrim(PrimitiveType.Cylinder, "Crates", new Vector3(-7.4f, 1.4f, -1.05f), new Vector3(0.28f, 0.28f, 0.28f), M.JugWater);
            jug.name = "Water Jug";
            var jc = jug.AddComponent<Consumable>();
            jc.kind = Consumable.Kind.Water;
            jc.amount = 0.5f;
            jc.respawnSeconds = 300f;

            HBox("Wood", new Vector3(-8.45f, 1.1f, 0.5f), new Vector3(0.8f, 1.8f, 0.85f), M.TowerWhite, 1f);
            var fridgeDoor = HBox("Wood", new Vector3(-8.0f, 1.1f, 0.5f), new Vector3(0.05f, 1.7f, 0.8f), M.TowerWhite, 1f);
            fridgeDoor.name = "Fridge";
            var fc = fridgeDoor.AddComponent<Consumable>();
            fc.kind = Consumable.Kind.Food;
            fc.amount = 0.4f;
            HBox("Metal", new Vector3(-7.96f, 1.2f, 0.82f), new Vector3(0.04f, 0.5f, 0.04f), M.Metal, 1f, false);

            HBox("Wood", new Vector3(-7.5f, 0.78f, 2.4f), new Vector3(1.3f, 0.06f, 0.9f), M.WoodFloor, 1f);
            foreach (float lx in new[] { -0.55f, 0.55f })
                foreach (float lz in new[] { -0.38f, 0.38f })
                    HBox("Wood", new Vector3(-7.5f + lx, 0.4f, 2.4f + lz), new Vector3(0.06f, 0.6f, 0.06f), M.WoodFloor, 1f, false);
            Food(new Vector3(-7.9f, 0.9f, 2.25f), 0, 0.15f, 180f);
            Food(new Vector3(-7.7f, 0.9f, 2.55f), 0, 0.15f, 180f);
            Food(new Vector3(-7.3f, 0.88f, 2.4f), 1, 0.25f, 240f);
            Food(new Vector3(-7.0f, 0.86f, 2.2f), 2, 0.2f, 240f);
            Food(new Vector3(-7.0f, 0.86f, 2.6f), 2, 0.2f, 240f);
            WaterBottle(new Vector3(-7.15f, 0.93f, 2.4f), 0.2f, 150f);
            HBox("Wood", new Vector3(-6.2f, 0.28f, 2.4f), new Vector3(0.45f, 0.08f, 0.45f), M.WoodFloor, 1f);
            HBox("Wood", new Vector3(-6.2f, 0.24f, 2.4f), new Vector3(0.06f, 0.1f, 0.06f), M.WoodFloor, 1f, false);

            // --- upstairs: two beds, a nightstand, a dresser, and snacks
            BuildBed(new Vector3(-2.7f, F1, -2.4f), 0f, blankets[(i + 1) % blankets.Length]);
            BuildBed(new Vector3(-2.7f, F1, 2.4f), 180f, blankets[(i + 2) % blankets.Length]);
            HBox("Wood", new Vector3(-1.5f, F1 + 0.25f, 0f), new Vector3(0.45f, 0.5f, 0.45f), M.WoodFloor, 1f);
            WaterBottle(new Vector3(-1.5f, F1 + 0.64f, 0f), 0.2f, 150f);
            Food(new Vector3(-1.5f, F1 + 0.58f, 0.15f), 0, 0.15f, 180f);
            HBox("Wood", new Vector3(3.5f, F1 + 0.5f, 3.1f), new Vector3(0.5f, 1.0f, 1.4f), M.WoodFloor, 1f);
            Food(new Vector3(3.5f, F1 + 1.06f, 3.2f), 1, 0.25f, 240f);
            HBox("Wood", new Vector3(-1.0f, F1 + 0.01f, 0.2f), new Vector3(2.4f, 0.02f, 1.6f), Tinted(M.Fabric, rugColor * 0.8f), 0.6f, false);

            // --- lamps (they switch on at night)
            CeilingLamp(new Vector3(0f, 2.95f, 0f));
            CeilingLamp(new Vector3(-6.5f, 2.75f, 1.5f));
            CeilingLamp(new Vector3(0f, 6.15f, 0f));
        }
    }
}
