using System.Collections;
using Monk.Audio;
using Monk.Cosmetics;
using Monk.Locomotion;
using UnityEngine;
using UnityEngine.XR;

namespace Monk.Gameplay
{
    /// <summary>
    /// The gun for 'Backrooms with a gun'. It sits in your right glove and fires when you pull the right trigger. Bullets
    /// are hitscan: they hit the first monster in line, unless a wall is in the way.
    /// </summary>
    public class Gun : MonoBehaviour
    {
        public UpperBodyAvatar avatar;
        public Material metal;
        public float range = 80f, cooldown = 0.16f;
        public int damage = 1;

        private GameObject _model;
        private LineRenderer _tracer;
        private float _next;
        private bool _held;

        private IEnumerator Start()
        {
            while (avatar == null || avatar.rightGlove == null) yield return null;
            _model = new GameObject("Gun");
            _model.transform.SetParent(avatar.rightGlove, false);
            var m = metal != null ? new Material(metal) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.color = new Color(0.1f, 0.1f, 0.12f);
            m.mainTexture = null;
            int layer = 2;
            HazmatModel.Prim(PrimitiveType.Cube, _model.transform, new Vector3(0f, 0.01f, 0.2f), new Vector3(0.05f, 0.08f, 0.24f), m, layer);
            HazmatModel.Prim(PrimitiveType.Cylinder, _model.transform, new Vector3(0f, 0.02f, 0.38f), new Vector3(0.025f, 0.1f, 0.025f), m, layer, new Vector3(90f, 0f, 0f));
            HazmatModel.Prim(PrimitiveType.Cube, _model.transform, new Vector3(0f, -0.07f, 0.12f), new Vector3(0.045f, 0.12f, 0.06f), m, layer, new Vector3(-15f, 0f, 0f));

            var go = new GameObject("Tracer");
            go.transform.SetParent(transform, false);
            _tracer = go.AddComponent<LineRenderer>();
            _tracer.positionCount = 2;
            _tracer.widthMultiplier = 0.02f;
            _tracer.material = new Material(Shader.Find("Sprites/Default"));
            _tracer.startColor = _tracer.endColor = new Color(1f, 0.9f, 0.4f);
            _tracer.enabled = false;
        }

        private void Update()
        {
            if (_model == null) return;
            _model.SetActive(GameFlow.Armed);
            if (!GameFlow.Armed) return;

            bool pulled = false;
            var dev = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            if (dev.isValid) dev.TryGetFeatureValue(CommonUsages.triggerButton, out pulled);
            if (pulled && !_held && Time.time >= _next) Fire();
            _held = pulled;
        }

        private void Fire()
        {
            _next = Time.time + cooldown;
            Transform g = avatar.rightGlove;
            Vector3 origin = g.position + g.forward * 0.4f, dir = g.forward;
            float wall = range;
            if (Physics.Raycast(origin, dir, out var wh, range, ~(1 << 2), QueryTriggerInteraction.Ignore)) wall = wh.distance;

            IShootable best = null;
            float bestT = wall;
            foreach (var s in Shootables.All)
            {
                if (!s.Alive) continue;
                for (int i = 0; i < s.HitPoints; i++)
                {
                    Vector3 oc = s.HitPoint(i) - origin;
                    float t = Vector3.Dot(oc, dir);
                    if (t < 0f || t > bestT) continue;
                    if ((oc - dir * t).sqrMagnitude < s.HitRadius * s.HitRadius) { best = s; bestT = t; }
                }
            }
            best?.Hit(damage);

            AudioSource.PlayClipAtPoint(ProceduralAudio.Gunshot(), origin, 0.7f);
            HapticFeedback.Pulse(0.7f, 0.08f);
            StopAllCoroutines();
            StartCoroutine(Flash(origin, origin + dir * bestT));
        }

        private IEnumerator Flash(Vector3 a, Vector3 b)
        {
            _tracer.SetPosition(0, a);
            _tracer.SetPosition(1, b);
            _tracer.enabled = true;
            yield return new WaitForSeconds(0.04f);
            _tracer.enabled = false;
        }
    }
}
