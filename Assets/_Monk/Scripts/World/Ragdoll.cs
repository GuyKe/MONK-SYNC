using Monk.Avatar;
using Monk.Core;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>Physics ragdolls built from the ape's shapes: a whole body when you die, two bloody halves when you are cut in half, and a severed arm.</summary>
    public static class Ragdoll
    {
        private const int Layer = 2;   // Ignore Raycast: hands never grab or push a corpse

        private static Rigidbody Piece(string name, Vector3 a, Vector3 b, float width, Material mat, float mass, Collider ignore, Transform parent = null)
        {
            Vector3 d = b - a; float len = Mathf.Max(0.05f, d.magnitude);
            var go = new GameObject(name) { layer = Layer };
            go.transform.SetPositionAndRotation((a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, len > 0.06f ? d / len : Vector3.down));
            Shapes.Part(go.transform, Shapes.Sphere(8, 6), mat, Vector3.zero, new Vector3(width, len * 1.08f, width), null, Layer, name + " Mesh");
            var cap = go.AddComponent<CapsuleCollider>(); cap.direction = 1; cap.height = len * 1.1f; cap.radius = width * 0.45f;
            var rb = go.AddComponent<Rigidbody>(); rb.mass = mass; rb.angularDrag = 0.6f; rb.drag = 0.05f;
            if (ignore != null) Physics.IgnoreCollision(cap, ignore);
            Object.Destroy(go, 120f);
            return rb;
        }

        private static void Join(Rigidbody child, Rigidbody parent, Vector3 anchor, float swing = 60f, float twist = 30f)
        {
            var cj = child.gameObject.AddComponent<CharacterJoint>();
            cj.connectedBody = parent;
            cj.anchor = child.transform.InverseTransformPoint(anchor);
            cj.lowTwistLimit = new SoftJointLimit { limit = -twist };
            cj.highTwistLimit = new SoftJointLimit { limit = twist };
            cj.swing1Limit = new SoftJointLimit { limit = swing };
            cj.swing2Limit = new SoftJointLimit { limit = swing };
            // don't let the two linked pieces fight each other
            foreach (var c1 in child.GetComponents<Collider>()) foreach (var c2 in parent.GetComponents<Collider>()) Physics.IgnoreCollision(c1, c2);
        }

        /// <summary>An arm hanging from a shoulder: upper arm, forearm and hand, jointed together (and to 'torso' if given).</summary>
        private static Rigidbody[] Arm(Vector3 shoulder, Vector3 elbow, Vector3 hand, Material fur, Collider ignore, Rigidbody torso)
        {
            var up = Piece("Upper Arm", shoulder, elbow, 0.15f, fur, 2f, ignore);
            var fo = Piece("Forearm", elbow, hand, 0.2f, fur, 2.5f, ignore);
            var hd = Piece("Hand", hand, hand + (hand - elbow).normalized * 0.12f, 0.17f, fur, 1f, ignore);
            if (torso != null) Join(up, torso, shoulder, 80f, 40f);
            Join(fo, up, elbow, 70f, 10f);
            Join(hd, fo, hand, 60f, 30f);
            return new[] { up, fo, hd };
        }

        private static void Bleed(Rigidbody rb, float rate) { Gore.MakeDrip(rb.transform, rate, 0.3f); }
        private static Material Fur(ApeAvatar av) => av != null && av.Materials != null ? av.Materials.fur : Gore.Meat;

        /// <summary>A whole body collapsing where you died, thrown along 'velocity'.</summary>
        public static void SpawnBody(ApeAvatar av, Vector3 centre, Vector3 head, Vector3 velocity, Collider ignore)
        {
            var fur = Fur(av);
            Vector3 fwd = Vector3.ProjectOnPlane(av.locomotion.head.forward, Vector3.up); if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd.normalized);
            var torso = Piece("Torso", centre + Vector3.up * 0.3f, centre - Vector3.up * 0.25f, 0.5f, fur, 14f, ignore);
            var hd = Piece("Head", head - Vector3.up * 0.1f, head + Vector3.up * 0.15f, 0.34f, fur, 4f, ignore);
            Join(hd, torso, centre + Vector3.up * 0.32f, 50f, 40f);
            var all = new System.Collections.Generic.List<Rigidbody> { torso, hd };
            foreach (int s in new[] { -1, 1 })
            {
                if (av.IsArmLost(s < 0 ? HandSide.Left : HandSide.Right)) continue;
                Vector3 sh = centre + right * s * 0.29f + Vector3.up * 0.18f;
                all.AddRange(Arm(sh, sh + Vector3.down * 0.34f + right * s * 0.05f, sh + Vector3.down * 0.66f + right * s * 0.1f, fur, ignore, torso));
            }
            foreach (var rb in all) { rb.velocity = velocity * 0.6f + Random.insideUnitSphere * 0.4f; rb.angularVelocity = Random.insideUnitSphere * 2f; }
        }

        /// <summary>The body in two halves flung apart along 'side', each with its own arm and a bloody, bony cut face.</summary>
        public static void SpawnHalves(ApeAvatar av, Vector3 centre, Vector3 head, Vector3 side, Collider ignore)
        {
            var fur = Fur(av);
            var sph = Shapes.Sphere(8, 6); var cyl = Shapes.Cylinder(6);
            for (int h = 0; h < 2; h++)
            {
                float sgn = h == 0 ? -1f : 1f;
                var half = Piece("Body Half", centre + Vector3.up * 0.3f, centre - Vector3.up * 0.25f, 0.44f, fur, 9f, ignore);
                half.transform.position = centre + side * sgn * 0.12f;
                // the cut face, turned toward the other half
                Quaternion toward = Quaternion.LookRotation(-side * sgn, Vector3.up);
                Vector3 cutPos = half.position - side * sgn * 0.0f;
                Shapes.Part(half.transform, cyl, Gore.Meat, half.transform.InverseTransformPoint(centre + side * sgn * 0.03f), new Vector3(0.5f, 0.02f, 0.46f), half.transform.InverseTransformDirection(side) * 0f + new Vector3(90f, 0f, 0f), Layer, "Cut Face").transform.rotation = toward;
                var spine = Shapes.Part(half.transform, cyl, Gore.Bone, Vector3.zero, new Vector3(0.07f, 0.05f, 0.07f), null, Layer, "Spine");
                spine.transform.SetPositionAndRotation(centre + side * sgn * 0.05f + Vector3.up * 0.02f - Vector3.Cross(side, Vector3.up) * 0.06f, toward);
                spine.transform.Rotate(90f, 0f, 0f, Space.Self);
                var gut = Shapes.Part(half.transform, sph, Gore.Meat, Vector3.zero, new Vector3(0.14f, 0.1f, 0.12f), null, Layer, "Gut");
                gut.transform.position = centre + side * sgn * 0.08f - Vector3.up * 0.1f;
                Bleed(half, 25f);
                var all = new System.Collections.Generic.List<Rigidbody> { half };
                if (h == 0)
                {
                    var hd = Piece("Head", head - Vector3.up * 0.1f, head + Vector3.up * 0.15f, 0.34f, fur, 4f, ignore);
                    Join(hd, half, centre + Vector3.up * 0.32f, 50f, 40f); all.Add(hd);
                }
                Vector3 sh = centre + side * sgn * 0.29f + Vector3.up * 0.18f;
                all.AddRange(Arm(sh, sh + Vector3.down * 0.34f, sh + Vector3.down * 0.66f + side * sgn * 0.05f, fur, ignore, half));
                foreach (var rb in all) { rb.velocity = side * sgn * 1.8f + Vector3.up * 1.4f + Random.insideUnitSphere * 0.3f; rb.angularVelocity = new Vector3(Random.Range(-2f, 2f), Random.Range(-2f, 2f), sgn * 2.5f); }
            }
        }

        /// <summary>The part of an arm beyond the crush point, as a loose bloody limb tumbling away (with its ragged end and a bone).</summary>
        public static void SpawnSeveredArm(ApeAvatar av, Vector3 shoulder, Vector3 elbow, Vector3 hand, float keep, Vector3 velocity, Collider ignore)
        {
            var fur = Fur(av);
            float l1 = (elbow - shoulder).magnitude, l2 = (hand - elbow).magnitude, d = Mathf.Clamp01(keep) * (l1 + l2);
            Rigidbody first, fore = null, hd;
            Vector3 cut;
            if (d <= l1)
            {
                Vector3 dir = (elbow - shoulder) / Mathf.Max(0.001f, l1); cut = shoulder + dir * d;
                var up = Piece("Upper Arm", cut, elbow, 0.15f, fur, 2f, ignore);
                fore = Piece("Forearm", elbow, hand, 0.2f, fur, 2.5f, ignore);
                hd = Piece("Hand", hand, hand + (hand - elbow).normalized * 0.12f, 0.17f, fur, 1f, ignore);
                Join(fore, up, elbow, 70f, 10f); Join(hd, fore, hand, 60f, 30f); first = up;
            }
            else
            {
                Vector3 dir = (hand - elbow) / Mathf.Max(0.001f, l2); cut = elbow + dir * (d - l1);
                first = Piece("Forearm", cut, hand, 0.2f, fur, 2.5f, ignore);
                hd = Piece("Hand", hand, hand + dir * 0.12f, 0.17f, fur, 1f, ignore);
                Join(hd, first, hand, 60f, 30f);
            }
            // the ragged end: torn flesh and a bone sticking out
            Vector3 outDir = -(first.transform.up) * 0f + (cut - first.worldCenterOfMass).normalized;
            var capMeat = Shapes.Part(first.transform, Shapes.Sphere(8, 6), Gore.Meat, Vector3.zero, new Vector3(0.17f, 0.07f, 0.17f), null, Layer, "Torn End");
            capMeat.transform.position = cut; capMeat.transform.rotation = Quaternion.FromToRotation(Vector3.up, outDir);
            var bone = Shapes.Part(first.transform, Shapes.Cylinder(6), Gore.Bone, Vector3.zero, new Vector3(0.045f, 0.12f, 0.045f), null, Layer, "Bone");
            bone.transform.position = cut + outDir * 0.05f; bone.transform.rotation = Quaternion.FromToRotation(Vector3.up, outDir);
            Bleed(first, 30f);
            foreach (var rb in new[] { first, fore, hd }) if (rb != null) { rb.velocity = velocity + Random.insideUnitSphere * 0.3f; rb.angularVelocity = Random.insideUnitSphere * 5f; }
        }
    }
}
