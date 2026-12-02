using System.Collections;
using Monk.Audio;
using Monk.Cosmetics;
using Monk.Locomotion;
using UnityEngine;
using UnityEngine.XR;

namespace Monk.Gameplay
{
    /// <summary>
    /// Your guns. The current one sits in your right glove. Right trigger fires, B reloads, A switches to the next gun you
    /// own. In unlimited mode the spare ammo never runs out (you still reload); in survival it is finite and you find more.
    /// </summary>
    public class Gun : MonoBehaviour
    {
        public static Gun Instance { get; private set; }

        public UpperBodyAvatar avatar;
        public Material metal;

        public int Current { get; private set; }
        public int[] mag, reserve;
        public bool Reloading => _reloading;

        private GameObject[] _models;
        private TextMesh _hud;
        private LineRenderer _tracer;
        private float _next, _reloadEnd;
        private bool _reloading, _trigHeld, _aHeld, _bHeld, _ready;

        private void Awake()
        {
            Instance = this;
            int n = GunDefs.All.Length;
            mag = new int[n]; reserve = new int[n];
            for (int i = 0; i < n; i++) mag[i] = GunDefs.All[i].mag;
            ResetAmmo(true);
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>A fresh start: full magazines, and a little spare ammo for survival.</summary>
        public void ResetAmmo(bool survivalSupply)
        {
            for (int i = 0; i < mag.Length; i++)
            {
                mag[i] = GunDefs.All[i].mag;
                reserve[i] = i == 0 ? GunDefs.All[0].mag * 2 : GunDefs.All[i].mag;
            }
            _reloading = false;
            if (!GunDefs.Owned(Current)) Current = 0;
        }

        public void AddAmmo(float magazines)
        {
            for (int i = 0; i < reserve.Length; i++)
                if (GunDefs.Owned(i)) reserve[i] += Mathf.CeilToInt(GunDefs.All[i].mag * magazines);
        }

        public void Select(int i)
        {
            if (i < 0 || i >= GunDefs.All.Length || !GunDefs.Owned(i)) return;
            Current = i;
            _reloading = false;
            ShowModel();
        }

        private IEnumerator Start()
        {
            while (avatar == null || avatar.rightGlove == null) yield return null;
            var m = metal != null ? new Material(metal) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.mainTexture = null;
            _models = new GameObject[GunDefs.All.Length];
            for (int i = 0; i < _models.Length; i++)
            {
                var d = GunDefs.All[i];
                var mat = new Material(m) { color = d.colour };
                var root = new GameObject(d.name);
                root.transform.SetParent(avatar.rightGlove, false);
                HazmatModel.Prim(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.01f, d.body.z * 0.5f + 0.04f), d.body, mat, 2);
                HazmatModel.Prim(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.02f, d.body.z + 0.04f + d.barrel * 0.5f), new Vector3(0.025f, d.barrel * 0.5f, 0.025f), mat, 2, new Vector3(90f, 0f, 0f));
                HazmatModel.Prim(PrimitiveType.Cube, root.transform, new Vector3(0f, -0.07f, 0.1f), new Vector3(0.045f, 0.12f, 0.06f), mat, 2, new Vector3(-15f, 0f, 0f));
                _models[i] = root;
            }
            var hud = new GameObject("Gun HUD");
            hud.transform.SetParent(transform, false);
            _hud = hud.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _hud.font = font;
            hud.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            _hud.fontSize = 64;
            _hud.characterSize = 0.0045f;
            _hud.anchor = TextAnchor.LowerCenter;
            _hud.alignment = TextAlignment.Center;
            _hud.color = new Color(1f, 0.92f, 0.5f);

            var tr = new GameObject("Tracer");
            tr.transform.SetParent(transform, false);
            _tracer = tr.AddComponent<LineRenderer>();
            _tracer.positionCount = 2;
            _tracer.widthMultiplier = 0.02f;
            _tracer.material = new Material(Shader.Find("Sprites/Default"));
            _tracer.startColor = _tracer.endColor = new Color(1f, 0.9f, 0.4f);
            _tracer.enabled = false;
            _ready = true;
            ShowModel();
        }

        private void ShowModel()
        {
            if (_models == null) return;
            for (int i = 0; i < _models.Length; i++) _models[i].SetActive(i == Current);
        }

        private void Update()
        {
            if (!_ready) return;
            bool armed = GameFlow.Armed && !MainMenu2D.IsOpen;
            _models[Current].SetActive(armed);
            _hud.gameObject.SetActive(armed);
            if (!armed) return;

            var def = GunDefs.All[Current];
            bool inf = GameFlow.InfiniteAmmo;

            var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            bool trig = false, a = false, b = false;
            if (right.isValid)
            {
                right.TryGetFeatureValue(CommonUsages.triggerButton, out trig);
                right.TryGetFeatureValue(CommonUsages.primaryButton, out a);
                right.TryGetFeatureValue(CommonUsages.secondaryButton, out b);
            }

            if (_reloading && Time.time >= _reloadEnd) FinishReload();

            if (a && !_aHeld) NextGun();
            if (b && !_bHeld) StartReload();
            bool canFire = !LaserPointer.Active && !_reloading && Time.time >= _next;
            if (trig && canFire && (def.auto || !_trigHeld))
            {
                if (mag[Current] > 0) Fire(def);
                else { StartReload(); _next = Time.time + 0.3f; }
            }
            _aHeld = a; _bHeld = b; _trigHeld = trig;

            // A small readout floating above the gun.
            Transform g = avatar.rightGlove;
            _hud.transform.position = g.position + Vector3.up * 0.13f;
            var cam = Camera.main;
            if (cam != null) _hud.transform.rotation = Quaternion.LookRotation(_hud.transform.position - cam.transform.position);
            _hud.text = def.name + "\n" + (_reloading ? "RELOADING" : mag[Current] + " / " + (inf ? "INF" : reserve[Current].ToString()));
        }

        private void NextGun()
        {
            int n = GunDefs.All.Length;
            for (int k = 1; k <= n; k++)
            {
                int i = (Current + k) % n;
                if (GunDefs.Owned(i)) { Select(i); return; }
            }
        }

        private void StartReload()
        {
            var def = GunDefs.All[Current];
            if (_reloading || mag[Current] >= def.mag) return;
            if (!GameFlow.InfiniteAmmo && reserve[Current] <= 0) return;
            _reloading = true;
            _reloadEnd = Time.time + def.reload;
            AudioSource.PlayClipAtPoint(ProceduralAudio.Click(), avatar.rightGlove.position, 0.6f);
        }

        private void FinishReload()
        {
            var def = GunDefs.All[Current];
            int need = def.mag - mag[Current];
            if (GameFlow.InfiniteAmmo) mag[Current] = def.mag;
            else { int take = Mathf.Min(need, reserve[Current]); mag[Current] += take; reserve[Current] -= take; }
            _reloading = false;
        }

        private void Fire(GunDef def)
        {
            _next = Time.time + def.cooldown;
            mag[Current]--;
            Transform g = avatar.rightGlove;
            Vector3 origin = g.position + g.forward * (def.body.z + def.barrel + 0.05f);
            Vector3 end = origin + g.forward * 5f;
            for (int p = 0; p < def.pellets; p++)
            {
                Vector3 dir = g.forward;
                if (def.spread > 0f) dir = (dir + Random.insideUnitSphere * def.spread).normalized;
                float t = Trace(origin, dir, def);
                if (p == 0) end = origin + dir * t;
            }
            AudioSource.PlayClipAtPoint(ProceduralAudio.Gunshot(), origin, 0.7f);
            HapticFeedback.Pulse(0.7f, 0.08f);
            StopAllCoroutines();
            StartCoroutine(Flash(origin, end));
        }

        /// <summary>One bullet: hits the first monster in line, unless a wall is nearer. Returns how far it went.</summary>
        private float Trace(Vector3 origin, Vector3 dir, GunDef def)
        {
            float wall = def.range;
            if (Physics.Raycast(origin, dir, out var wh, def.range, ~(1 << 2), QueryTriggerInteraction.Ignore)) wall = wh.distance;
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
            best?.Hit(def.damage);
            return bestT;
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
