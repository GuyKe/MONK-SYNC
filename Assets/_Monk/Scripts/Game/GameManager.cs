using System;
using System.Collections;
using System.Collections.Generic;
using Monk.Avatar;
using Monk.Core;
using Monk.Locomotion;
using Monk.Monsters;
using Monk.World;
using UnityEngine;

namespace Monk.Game
{
    /// <summary>
    /// Runs the game: where you are, getting caught and respawning in the hub, falling, noises from hard landings, the
    /// three modes (Roam &amp; Loot, Be the Monster, Infection) and notices for the wrist monitor. Built so that a shared
    /// multiplayer session can sit on top of it later.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public ArmLocomotion locomotion;
        public ApeAvatar avatar;
        public ScreenFade fade;
        public Transform outpostSpawn, atriumSpawn, labsSpawn, coolingSpawn, excavationSpawn;
        public Transform menuSpawn;          // if set, the game starts here (the main menu)
        public NavGrid labsNav, excavationNav;
        public Material sonarMaterial;
        public float outpostKillY = 10f;

        public Transform Head => locomotion.head;
        public ArmLocomotion Locomotion => locomotion;
        public bool InGame { get; private set; } = true;
        public Zone CurrentZone => ZoneAtmosphere.Current;
        public Mode CurrentMode { get; private set; } = Mode.RoamLoot;
        public bool ModeActive { get; private set; }
        public float ModeTimeLeft { get; private set; }
        public string LastNotice { get; private set; } = "";
        public float NoticeUntil { get; private set; }
        public string LastResult { get; private set; } = "";
        public bool PlayerProtected => !InGame || CurrentZone == Zone.Outpost || _grace > 0f || (ModeActive && CurrentMode == Mode.BeTheMonster);

        public event Action<string> Notified;

        private float _grace;
        private Zone _lastZone = Zone.Outpost;
        private Vector3 _prevVel;
        private readonly List<SurvivorBot> _bots = new List<SurvivorBot>();
        private PlayerMonster _monster;
        private float _modeStart;

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }
        private void Start() { _monster = GetComponent<PlayerMonster>(); var first = menuSpawn != null ? menuSpawn : outpostSpawn; locomotion.Teleport(first.position + Vector3.up * 1.3f); Notify(menuSpawn != null ? "MONK-SYNC" : "OUTPOST ZERO"); }

        public void Notify(string msg)
        {
            LastNotice = msg;
            NoticeUntil = Time.time + 3.5f;
            Notified?.Invoke(msg);
        }

        public Transform SpawnFor(Zone z)
        {
            switch (z) { case Zone.Atrium: return atriumSpawn; case Zone.Labs: return labsSpawn; case Zone.Cooling: return coolingSpawn; case Zone.Excavation: return excavationSpawn; default: return outpostSpawn; }
        }

        public NavGrid NavFor(Zone z) => z == Zone.Excavation ? excavationNav : labsNav;

        private void Update()
        {
            if (_grace > 0f) _grace -= Time.deltaTime;

            var zNow = CurrentZone;
            if (zNow != _lastZone)
            {
                if (_lastZone == Zone.Outpost && zNow == Zone.Atrium) Profile.QuestAdd(3, 1);         // took the drop-slide
                if (zNow == Zone.Excavation) Profile.QuestAdd(2, 1);                                    // made it to the deep shafts
                _lastZone = zNow;
            }

            // Falling off the canopy puts you back at the hub.
            if (InGame && CurrentZone == Zone.Outpost && Head.position.y < outpostKillY) { locomotion.Teleport(outpostSpawn.position + Vector3.up * 1.3f); Notify("BACK TO OUTPOST ZERO"); }

            // A hard landing is loud.
            Vector3 v = locomotion.Velocity;
            if (_prevVel.y < -11f && v.y > _prevVel.y + 6f)
            {
                float loud = Mathf.Clamp01(-_prevVel.y / 28f);
                Noise.Emit(locomotion.BodyPosition, loud, NoiseKind.Landing);
                Haptics.Both(loud, 0.15f);
            }
            _prevVel = v;

            if (ModeActive) TickMode();
        }

        // ------------------------------------------------------------ moving around

        public void GoTo(Zone z) { if (InGame) StartCoroutine(GoToRoutine(z, null)); }

        private IEnumerator GoToRoutine(Zone z, string message)
        {
            InGame = false;
            if (fade != null) yield return fade.To(1f, 0.5f);
            var s = SpawnFor(z);
            locomotion.Teleport(s.position + Vector3.up * 1.3f);
            _grace = 2f;
            yield return null;
            if (message != null) Notify(message);
            if (fade != null) yield return fade.To(0f, 0.6f);
            InGame = true;
        }

        public void PlayerDowned(string cause)
        {
            if (PlayerProtected) return;
            if (ModeActive && CurrentMode == Mode.Infection) { EndMode(false, "INFECTED"); return; }
            StartCoroutine(Respawn(cause));
        }

        /// <summary>Kills the player regardless of protection (a crushing door, say), after a short delay so the death can be seen.</summary>
        public void ForceDown(string cause, float delay = 0f, bool ragdoll = true)
        {
            if (!InGame) return;
            StartCoroutine(ForcedRespawn(cause, delay, ragdoll));
        }

        private IEnumerator ForcedRespawn(string cause, float delay, bool ragdoll)
        {
            InGame = false;
            Haptics.Both(1f, 0.8f);
            if (ragdoll) DropRagdoll();
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (fade != null) yield return fade.To(1f, 0.5f);
            Inventory.Instance?.Drop();
            locomotion.Teleport(outpostSpawn.position + Vector3.up * 1.3f);
            if (avatar != null) { avatar.HealArms(); avatar.SetVisible(true); }
            _grace = 3f;
            yield return new WaitForSeconds(0.6f);
            Notify(cause.ToUpperInvariant() + "  -  LOOT LOST");
            if (fade != null) yield return fade.To(0f, 0.7f);
            InGame = true;
        }

        /// <summary>Fades out, moves you to 'dest' (an elevator car, say) and fades back in. You can't be hurt for a couple of seconds after.</summary>
        public void TeleportTo(Transform dest, float fadeSeconds = 0.4f) { StartCoroutine(TeleportRoutine(dest, fadeSeconds)); }

        private IEnumerator TeleportRoutine(Transform dest, float fadeSeconds)
        {
            InGame = false;
            if (fade != null) yield return fade.To(1f, fadeSeconds);
            locomotion.Teleport(dest.position + Vector3.up * 1.3f);
            _grace = 3f;
            yield return null;
            if (fade != null) yield return fade.To(0f, fadeSeconds);
            InGame = true;
        }

        /// <summary>Your body crumples into a ragdoll where you stood.</summary>
        private void DropRagdoll()
        {
            if (avatar == null || locomotion == null) return;
            World.Ragdoll.SpawnBody(avatar, locomotion.BodyPosition, Head.position, locomotion.Velocity, locomotion.bodyCollider);
            avatar.SetVisible(false);
        }

        private IEnumerator Respawn(string cause)
        {
            InGame = false;
            Haptics.Both(1f, 0.4f);
            DropRagdoll();
            yield return new WaitForSeconds(1.0f);
            if (fade != null) yield return fade.To(1f, 0.4f);
            Inventory.Instance?.Drop();
            locomotion.Teleport(outpostSpawn.position + Vector3.up * 1.3f);
            if (avatar != null) { avatar.HealArms(); avatar.SetVisible(true); }
            _grace = 3f;
            yield return new WaitForSeconds(0.6f);
            Notify(cause.ToUpperInvariant() + "  -  LOOT LOST");
            if (fade != null) yield return fade.To(0f, 0.7f);
            InGame = true;
        }

        // ------------------------------------------------------------ modes

        public void StartMode(Mode mode, Zone zone)
        {
            if (!InGame || ModeActive) return;
            if (zone != Zone.Excavation) zone = Zone.Labs;      // the bots live on the grid floors
            StartCoroutine(StartModeRoutine(mode, zone));
        }

        private IEnumerator StartModeRoutine(Mode mode, Zone zone)
        {
            CurrentMode = mode;
            if (mode == Mode.RoamLoot) { yield return GoToRoutine(zone, "ROAM & LOOT"); yield break; }
            yield return GoToRoutine(zone, null);
            var nav = NavFor(zone);
            int survivors = mode == Mode.BeTheMonster ? 4 : 5;
            Color[] furs = { new Color(0.55f, 0.38f, 0.2f), new Color(0.2f, 0.32f, 0.5f), new Color(0.62f, 0.2f, 0.14f), new Color(0.3f, 0.45f, 0.25f), new Color(0.72f, 0.68f, 0.6f) };
            Vector3 playerPos = Head.position;
            for (int i = 0; i < survivors + (mode == Mode.Infection ? 1 : 0); i++)
            {
                if (!nav.RandomFar(playerPos, 35f, out var p)) continue;
                bool mutant = mode == Mode.Infection && i == 0;
                var bot = SurvivorBot.Create(nav, p, furs[i % furs.Length], mutant, sonarMaterial);
                _bots.Add(bot);
            }
            ModeActive = true;
            _modeStart = Time.time;
            ModeTimeLeft = mode == Mode.BeTheMonster ? 120f : 180f;
            if (mode == Mode.BeTheMonster && _monster != null) _monster.Become();
            Notify(mode == Mode.BeTheMonster ? "YOU ARE THE MONSTER" : "SURVIVE THE INFECTION");
        }

        private void TickMode()
        {
            ModeTimeLeft -= Time.deltaTime;
            int survivors = 0;
            foreach (var b in _bots) if (b != null && b.Alive && !b.Mutant) survivors++;
            Vector3 pp = locomotion.BodyPosition;

            if (CurrentMode == Mode.BeTheMonster)
            {
                foreach (var b in _bots)
                    if (b != null && b.Alive && Vector3.Distance(b.transform.position + Vector3.up, pp) < 1.8f) { b.Tag(); Notify("SURVIVOR CAUGHT"); }
                if (survivors == 0) EndMode(true, "ALL SURVIVORS CAUGHT");
                else if (ModeTimeLeft <= 0f) EndMode(false, "TIME UP");
            }
            else if (CurrentMode == Mode.Infection)
            {
                // mutants infect survivors they touch, and you
                foreach (var m in _bots)
                {
                    if (m == null || !m.Alive || !m.Mutant) continue;
                    foreach (var s in _bots)
                        if (s != null && s.Alive && !s.Mutant && Vector3.Distance(m.transform.position, s.transform.position) < 1.4f) s.Infect();
                    if (Vector3.Distance(m.transform.position + Vector3.up, pp) < 1.5f) { PlayerDowned("Infected"); return; }
                }
                if (ModeTimeLeft <= 0f) EndMode(true, "YOU SURVIVED");
            }
        }

        public void EndMode(bool win, string why)
        {
            if (!ModeActive) return;
            ModeActive = false;
            float played = Time.time - _modeStart;
            int coins = win ? (CurrentMode == Mode.BeTheMonster ? 150 : 200) : Mathf.RoundToInt(played * 0.3f);
            Profile.AddCoins(coins);
            Profile.AddXp(coins / 2);
            LastResult = (win ? "WIN" : "LOSS") + "  " + why + "  +" + coins;
            foreach (var b in _bots) if (b != null) Destroy(b.gameObject);
            _bots.Clear();
            if (_monster != null && _monster.Active) _monster.Unbecome();
            StartCoroutine(GoToRoutine(Zone.Outpost, LastResult));
        }

        public IReadOnlyList<SurvivorBot> Bots => _bots;
    }
}
