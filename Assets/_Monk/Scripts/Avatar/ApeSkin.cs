using System.Collections.Generic;
using Monk.Core;
using UnityEngine;

namespace Monk.Avatar
{
    /// <summary>
    /// Builds the player's body from the imported gorilla model (Resources/PlayerModel/ape.fbx, one skinned mesh with an arm and finger skeleton).
    /// Everything is fitted at run time from the model itself, so it does not depend on the FBX's units or axes: the model is scaled so its arm
    /// (shoulder to wrist) matches the player's reach, turned to face forward, and set so its head sits on the headset. The arms are driven by the
    /// same two-bone IK as the procedural ape; the head follows the body, which hangs from the headset.
    /// </summary>
    public static class ApeSkin
    {
        public const float ArmReach = 0.96f;                   // shoulder to wrist, metres (the old ape's upper arm + forearm)
        // shoulder, elbow, wrist bones (left then right) for the models we know; the first set found in the model is used
        private static readonly string[][] ArmNames =
        {
            new[] { "Bone_004_L", "Bone_005_L", "Bone_006_L", "Bone_004_R", "Bone_005_R", "Bone_006_R" },
            new[] { "Bone.005.L", "Bone.006.L", "Bone.007.L", "Bone.005.R", "Bone.006.R", "Bone.007.R" },
            new[] { "UpperArm_L", "LowerArm_L", "Hand_L", "UpperArm_R", "LowerArm_R", "Hand_R" },      // Gorilla_rigged_v4.glb
        };
        [System.ThreadStatic] private static Renderer HeadRenderer;      // set by SplitHead for the rig being built
        private static readonly string[] HeadNames = { "Bone_002", "Head", "head", "Bone.002" };
        private static readonly Vector3 FaceTarget = new Vector3(0f, 0.47f, 0.12f);      // where the middle of the face ends up, in body space

        /// <summary>Returns the rig, or null when the model does not have the bones we need (the caller then builds the procedural ape).</summary>
        public static ApeRig Build(Transform parent, ApeMaterials m, GameObject prefab)
        {
            var rig = new ApeRig();
            var body = new GameObject("Ape Body") { layer = ApeModel.BodyLayer }.transform;
            body.SetParent(parent, false);
            var holder = new GameObject("Player Model") { layer = ApeModel.BodyLayer }.transform;
            holder.SetParent(body, false);
            var model = Object.Instantiate(prefab, holder, false);
            model.name = "Gorilla";
            foreach (var a in model.GetComponentsInChildren<Animator>(true)) a.enabled = false;      // we pose the bones ourselves

            // the body mesh is the skinned renderer with the most materials (a model may also have separate arm meshes)
            var smrs = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            SkinnedMeshRenderer smr = null;
            foreach (var r in smrs)
                if (r.sharedMesh != null && r.sharedMesh.isReadable && (smr == null || r.sharedMesh.subMeshCount > smr.sharedMesh.subMeshCount || (r.sharedMesh.subMeshCount == smr.sharedMesh.subMeshCount && r.sharedMesh.vertexCount > smr.sharedMesh.vertexCount))) smr = r;
            Transform u0 = null, f0 = null, h0 = null, u1 = null, f1 = null, h1 = null;
            foreach (var set in ArmNames)
            {
                u0 = Find(model.transform, set[0]); f0 = Find(model.transform, set[1]); h0 = Find(model.transform, set[2]);
                u1 = Find(model.transform, set[3]); f1 = Find(model.transform, set[4]); h1 = Find(model.transform, set[5]);
                if (u0 != null && f0 != null && h0 != null && u1 != null && f1 != null && h1 != null) break;
            }
            if (smr == null || u0 == null || f0 == null || h0 == null || u1 == null || f1 == null || h1 == null)
            {
                Object.DestroyImmediate(body.gameObject);
                return null;
            }
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = ApeModel.BodyLayer;

            // 0. the FBX's bones are saved in a pose (bent forward ~40 degrees, head tipped down): put every bone back in the bind pose
            //    the mesh was modelled in (upright, arms out), so the body does not lean and the head sits straight on top
            ResetToBindPose(smrs);
            Transform headBone = null;
            foreach (var n in HeadNames) if ((headBone = Find(model.transform, n)) != null) break;

            // 1. size: scale so shoulder-to-wrist is the player's reach
            float raw = (body.InverseTransformPoint(f0.position) - body.InverseTransformPoint(u0.position)).magnitude
                      + (body.InverseTransformPoint(h0.position) - body.InverseTransformPoint(f0.position)).magnitude;
            if (raw < 1e-5f) { Object.DestroyImmediate(body.gameObject); return null; }
            holder.localScale = Vector3.one * (ArmReach / raw);

            // 2. materials, and finding the face (the textured patch on the head)
            var mesh = smr.sharedMesh;
            var verts = mesh.vertices;
            int subs = Mathf.Max(1, mesh.subMeshCount);
            var centre = new Vector3[subs];
            var count = new int[subs];
            Vector3 all = Vector3.zero;
            foreach (var v in verts) all += v;
            all /= Mathf.Max(1, verts.Length);
            for (int i = 0; i < subs; i++)
            {
                var tri = mesh.GetTriangles(i);
                count[i] = tri.Length;
                Vector3 c = Vector3.zero;
                foreach (int ix in tri) c += verts[ix];
                centre[i] = tri.Length > 0 ? c / tri.Length : all;
            }
            int furSub = 0;
            for (int i = 1; i < subs; i++) if (count[i] > count[furSub]) furSub = i;
            int faceSub = -1, chestSub = -1;
            var named = smr.sharedMaterials;
            for (int i = 0; i < subs && i < named.Length; i++)
            {
                string n = named[i] != null ? named[i].name.ToLowerInvariant() : "";
                if (n.Contains("face")) faceSub = i;
                else if (n.Contains("chest") || n.Contains("patch") || n.EndsWith("_1")) chestSub = i;
            }
            if (faceSub < 0)        // unnamed materials: the face is the highest of the small patches
            {
                chestSub = -1;
                for (int i = 0; i < subs; i++)
                {
                    if (i == furSub) continue;
                    float y = body.InverseTransformPoint(smr.transform.TransformPoint(centre[i])).y;
                    if (faceSub < 0 || y > body.InverseTransformPoint(smr.transform.TransformPoint(centre[faceSub])).y) { chestSub = faceSub; faceSub = i; }
                    else chestSub = i;
                }
            }
            // a model that brings its own textured face (Gorilla_rigged_v4.glb) keeps its own materials and look
            bool ownLook = faceSub >= 0 && faceSub < named.Length && named[faceSub] != null && named[faceSub].mainTexture != null;
            if (!ownLook)
            {
                BuildMaterials(m);
                var mats = new Material[subs];
                for (int i = 0; i < subs; i++) mats[i] = i == chestSub ? m.chest : m.fur;      // the face patch is left plain: this player has no face
                smr.sharedMaterials = mats;
            }
            foreach (var r in smrs)
            {
                if (!ownLook && r != smr && r.sharedMesh != null)
                {
                    var plain = new Material[Mathf.Max(1, r.sharedMesh.subMeshCount)];
                    for (int i = 0; i < plain.Length; i++) plain[i] = m.fur;
                    r.sharedMaterials = plain;
                }
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.updateWhenOffscreen = true;                  // the arms reach far outside the bind-pose bounds
            }

            // 3. turn the face to +Z, then put the face where the headset is
            Vector3 faceDir = Vector3.forward;
            if (faceSub >= 0)
            {
                Vector3 d = body.InverseTransformPoint(smr.transform.TransformPoint(centre[faceSub])) - body.InverseTransformPoint(smr.transform.TransformPoint(all));
                d.y = 0f;
                if (d.sqrMagnitude > (ownLook ? 0.0025f : 1e-8f)) faceDir = d.normalized;      // glTF models face +Z already; trust the centroid only when it is clear
            }
            holder.localRotation = Quaternion.FromToRotation(faceDir, Vector3.forward);
            if (faceSub >= 0)
            {
                Vector3 faceNow = body.InverseTransformPoint(smr.transform.TransformPoint(centre[faceSub]));
                holder.localPosition += FaceTarget - faceNow;
            }

            HeadRenderer = null;
            bool haveEye = SplitHead(smr, body, FaceTarget.y - 0.1f, 0.2f, new[] { u0, u1 }, headBone, out Vector3 eyeAt);

            // 4. skeleton: which arm is on which side is read from where the bones are, not from their names
            bool swap = body.InverseTransformPoint(u0.position).x > body.InverseTransformPoint(u1.position).x;
            Transform ul = swap ? u1 : u0, fl = swap ? f1 : f0, hl = swap ? h1 : h0;
            Transform ur = swap ? u0 : u1, fr = swap ? f0 : f1, hr = swap ? h0 : h1;
            rig.bodyRoot = body;
            if (HeadRenderer != null) rig.headRenderers = new[] { HeadRenderer };
            if (headBone != null && haveEye)
            {
                // the eyes: inside the head, a little in front of its centre. The marker rides the head bone, which the avatar turns with your headset.
                rig.eyeMarker = Socket(headBone, "Eye Marker", Vector3.zero, ApeModel.BodyLayer);
                rig.eyeMarker.position = body.TransformPoint(eyeAt);
                rig.headBone = headBone;
                rig.headBoneOffset = Quaternion.Inverse(body.rotation) * headBone.rotation;
            }
            else rig.eyeMarker = Socket(body, "Eye Marker", FaceTarget + new Vector3(0f, 0.02f, -0.09f), ApeModel.BodyLayer);
            rig.upright = true;                                 // this body does not hunch or lean
            rig.neckOffset = new Vector3(0f, -0.17f, -0.14f);   // the eyes (middle of the face) sit exactly on the headset
            rig.shoulderL = body.InverseTransformPoint(ul.position);
            rig.shoulderR = body.InverseTransformPoint(ur.position);
            rig.armL = MakeArm(body, ul, fl, hl);
            rig.armR = MakeArm(body, ur, fr, hr);

            // 5. the head: its own (empty) root that rides the headset, carrying the hat and face sockets
            rig.headRoot = new GameObject("Ape Head") { layer = ApeModel.HiddenLayer }.transform;
            rig.headRoot.SetParent(parent, false);
            rig.socketHead = Socket(rig.headRoot, "Socket Head", new Vector3(0f, 0.13f, -0.01f), ApeModel.HiddenLayer);
            rig.socketFace = Socket(rig.headRoot, "Socket Face", new Vector3(0f, 0.0f, 0.12f), ApeModel.HiddenLayer);
            rig.eyeLenses = new Renderer[0];
            rig.jaw = null;
            rig.socketChest = Socket(body, "Socket Chest", new Vector3(0f, 0.2f, 0.1f), ApeModel.BodyLayer);
            rig.socketTorso = Socket(body, "Socket Torso", new Vector3(0f, 0.15f, 0f), ApeModel.BodyLayer);

            // 6. hands: the controllers drive these; the model's hand bones follow them
            rig.handL = Hand(parent, true, out rig.socketWristL);
            rig.handR = Hand(parent, false, out rig.socketWristR);
            rig.socketFingerL = Socket(rig.handL, "Socket Fingertip L", new Vector3(0.025f, 0f, 0.2f), ApeModel.BodyLayer);
            rig.socketFingerR = Socket(rig.handR, "Socket Fingertip R", new Vector3(-0.025f, 0f, 0.2f), ApeModel.BodyLayer);
            return rig;
        }

        /// <summary>
        /// The head is part of the one skinned mesh, so it is split off: the triangles of the head and neck go to a second renderer on the hidden layer (your own camera does not
        /// draw it, so you are not looking out from inside your own skull; the mirror and everyone else still see it), and the rest stays on the body.
        /// </summary>
        private static bool SplitHead(SkinnedMeshRenderer smr, Transform body, float minY, float halfWidth, Transform[] armRoots, Transform headBone, out Vector3 eye)
        {
            eye = Vector3.zero;
            var src = smr.sharedMesh;
            var weights = src.boneWeights;
            var bones = smr.bones;
            var armBone = new bool[bones.Length];
            for (int i = 0; i < bones.Length; i++)
                foreach (var root in armRoots) if (bones[i] != null && bones[i].IsChildOf(root)) armBone[i] = true;
            var headOf = new bool[bones.Length];
            if (headBone != null) for (int i = 0; i < bones.Length; i++) headOf[i] = bones[i] != null && bones[i].IsChildOf(headBone);
            int Dominant(int v)
            {
                if (weights == null || v >= weights.Length) return -1;
                var w = weights[v];
                int best = w.boneIndex0; float bw = w.weight0;
                if (w.weight1 > bw) { best = w.boneIndex1; bw = w.weight1; }
                if (w.weight2 > bw) { best = w.boneIndex2; bw = w.weight2; }
                if (w.weight3 > bw) { best = w.boneIndex3; }
                return best;
            }
            bool HeadVertex(int v) { int d = Dominant(v); return d >= 0 && d < headOf.Length && headOf[d]; }
            bool ArmVertex(int v)        // a vertex mostly moved by an arm bone is part of the shoulder or arm, never the head
            {
                if (weights == null || v >= weights.Length) return false;
                var w = weights[v];
                int best = w.boneIndex0; float bw = w.weight0;
                if (w.weight1 > bw) { best = w.boneIndex1; bw = w.weight1; }
                if (w.weight2 > bw) { best = w.boneIndex2; bw = w.weight2; }
                if (w.weight3 > bw) { best = w.boneIndex3; }
                return best >= 0 && best < armBone.Length && armBone[best];
            }
            var verts = src.vertices;
            var at = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++) at[i] = body.InverseTransformPoint(smr.transform.TransformPoint(verts[i]));
            var headMesh = Object.Instantiate(src); headMesh.name = src.name + " Head";
            var bodyMesh = Object.Instantiate(src); bodyMesh.name = src.name + " Body";
            int headTris = 0;
            for (int s = 0; s < src.subMeshCount; s++)
            {
                var tri = src.GetTriangles(s);
                var h = new List<int>(); var b = new List<int>();
                for (int t = 0; t + 2 < tri.Length; t += 3)
                {
                    Vector3 c = (at[tri[t]] + at[tri[t + 1]] + at[tri[t + 2]]) / 3f;
                    bool arm = ArmVertex(tri[t]) || ArmVertex(tri[t + 1]) || ArmVertex(tri[t + 2]);
                    bool isHead = headBone != null
                        ? (HeadVertex(tri[t]) ? 1 : 0) + (HeadVertex(tri[t + 1]) ? 1 : 0) + (HeadVertex(tri[t + 2]) ? 1 : 0) >= 2     // the head bone moves it: it is the head
                        : !arm && c.y > minY && Mathf.Abs(c.x) < halfWidth;                                                          // no head bone: guess by height
                    var dst = isHead ? h : b;
                    dst.Add(tri[t]); dst.Add(tri[t + 1]); dst.Add(tri[t + 2]);
                }
                headMesh.SetTriangles(h, s); bodyMesh.SetTriangles(b, s);
                headTris += h.Count / 3;
            }
            if (headTris == 0) return false;
            // the eye point: the middle of the head's box, a third of the way toward the front of the face
            var lo = Vector3.one * float.MaxValue; var hi = Vector3.one * float.MinValue;
            for (int sm = 0; sm < src.subMeshCount; sm++)
                foreach (int ix in headMesh.GetTriangles(sm)) { lo = Vector3.Min(lo, at[ix]); hi = Vector3.Max(hi, at[ix]); }
            Vector3 mid = (lo + hi) * 0.5f;
            eye = new Vector3(mid.x, mid.y + (hi.y - lo.y) * 0.05f, mid.z + (hi.z - mid.z) * 0.35f);
            smr.sharedMesh = bodyMesh;
            var go = new GameObject("Head Mesh") { layer = ApeModel.HiddenLayer };
            go.transform.SetParent(smr.transform.parent, false);
            go.transform.localPosition = smr.transform.localPosition;
            go.transform.localRotation = smr.transform.localRotation;
            go.transform.localScale = smr.transform.localScale;
            var hr = go.AddComponent<SkinnedMeshRenderer>();
            hr.sharedMesh = headMesh;
            hr.bones = smr.bones;
            hr.rootBone = smr.rootBone;
            hr.sharedMaterials = smr.sharedMaterials;
            hr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            hr.receiveShadows = false;
            hr.updateWhenOffscreen = true;
            HeadRenderer = hr;
            return true;
        }

        /// <summary>Moves every bone used by the meshes to where it was when the mesh was bound to it (parents first).</summary>
        private static void ResetToBindPose(SkinnedMeshRenderer[] smrs)
        {
            var bind = new Dictionary<Transform, Matrix4x4>();
            foreach (var r in smrs)
            {
                if (r.sharedMesh == null) continue;
                var bp = r.sharedMesh.bindposes;
                var bs = r.bones;
                for (int i = 0; i < bs.Length && i < bp.Length; i++)
                    if (bs[i] != null && !bind.ContainsKey(bs[i])) bind[bs[i]] = r.transform.localToWorldMatrix * bp[i].inverse;
            }
            var order = new List<Transform>(bind.Keys);
            int Depth(Transform t) { int d = 0; while (t.parent != null) { t = t.parent; d++; } return d; }
            order.Sort((a, b) => Depth(a).CompareTo(Depth(b)));
            foreach (var t in order)
            {
                var m = bind[t];
                t.SetPositionAndRotation(m.GetColumn(3), m.rotation);
            }
        }

        private static ArmRig MakeArm(Transform body, Transform up, Transform fore, Transform hand)
        {
            var a = new ArmRig();
            a.upperLen = (body.InverseTransformPoint(fore.position) - body.InverseTransformPoint(up.position)).magnitude;
            a.foreLen = (body.InverseTransformPoint(hand.position) - body.InverseTransformPoint(fore.position)).magnitude;
            a.upperW = 0.2f; a.foreW = 0.24f;
            var fingers = new List<Transform>();
            foreach (Transform c in hand) if (!c.name.EndsWith("_end")) fingers.Add(c);
            float toFingers = 0.12f;
            if (fingers.Count > 0)
            {
                Vector3 c = Vector3.zero; foreach (var f in fingers) c += body.InverseTransformPoint(f.position);
                toFingers = (c / fingers.Count - body.InverseTransformPoint(hand.position)).magnitude;
            }
            a.wristBack = Mathf.Clamp(toFingers * 0.8f, 0.03f, 0.2f);       // the controller sits at the middle of the palm
            a.SetBones(up, fore, hand, fingers.ToArray(), body);
            return a;
        }

        private static void BuildMaterials(ApeMaterials m)
        {
            var furTex = Resources.Load<Texture2D>("PlayerModel/fur");
            var chestTex = Resources.Load<Texture2D>("PlayerModel/chest");
            Color furColour = m.fur.color;                      // the plain fur colour, before the texture boost
            m.texBoost = 1.55f;
            if (furTex != null) m.fur.mainTexture = furTex;
            m.chest = Ps1.Make(Color.white, 5, 0.2f, null, true);
            if (chestTex != null || furTex != null) m.chest.mainTexture = chestTex != null ? chestTex : furTex;
            m.SetFur(furColour);
        }

        private static Transform Socket(Transform parent, string name, Vector3 pos, int layer)
        {
            var t = new GameObject(name) { layer = layer }.transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        private static Transform Hand(Transform parent, bool left, out Transform wrist)
        {
            var root = new GameObject(left ? "Hand L" : "Hand R") { layer = ApeModel.BodyLayer }.transform;
            root.SetParent(parent, false);
            wrist = Socket(root, left ? "Socket Wrist L" : "Socket Wrist R", new Vector3(0f, 0.06f, -0.11f), ApeModel.BodyLayer);
            return root;
        }

        private static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var r = Find(c, name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
