// Toto 快跑 V2.1 - Hong Quan Challenge scene coordinator (凌云幻想演武场): arena, lock-on action camera, hit-stop, VFX/SFX & lifecycle.
using System.Collections.Generic;
using UnityEngine;
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class HongQuanSceneController : MonoBehaviour
    {
        private sealed class FloatingEmber
        {
            public Transform Tr;
            public Vector3 Origin;
            public float Speed;
            public float SwayPhase;
            public float SwayAmp;
            public float MaxHeight;
            public float Age;
        }

        public HongQuanCombatSim Sim { get; private set; }
        public HongQuanPlayerController Player { get; private set; }
        public MinotaurBossController Boss { get; private set; }
        public HongQuanUIController UI { get; private set; }
        public bool IsPaused { get; private set; }

        private GameSession _session;
        private Camera _cam;
        private TotoVfxSystem _vfx;
        private bool _settlementHandled;
        private CheckpointDefinition _activeCheckpoint;
        private BossEncounterConfig _activeBossCfg;

        // Action Camera & Feel
        private Vector3 _camVelocity;
        private Vector3 _camLookPoint;
        private bool _camInitialized;
        private float _hitStopTimer;
        private float _shakeTimer;
        private float _shakeDuration;
        private float _shakeIntensity;
        private float _endOrbitAngle;

        // Ambient golden dojo embers
        private readonly List<FloatingEmber> _embers = new List<FloatingEmber>(32);
        private Mesh _emberMesh;
        private Material _emberMat;

        private void Start()
        {
            _session = GameSession.EnsureExists();

            // 1. Build 凌云幻想演武场 (Fantasy Martial Arts Arena)
            BuildArenaWorld();

            // 2. Setup Main Camera + Golden-hour HongQuanDojo lighting
            _cam = Camera.main;
            if (_cam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                _cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            CampusLight.HongQuanDojo(_cam);
            _cam.fieldOfView = 50f;

            // 3. VFX System + Warm Golden Ambient Embers
            _vfx = TotoVfxSystem.Create("HongQuanVfx");
            SpawnAmbientEmbers();

            // 4. Combat Simulation + Per-Checkpoint Boss Encounter Configuration
            _activeCheckpoint = (_session.CampusActivities != null) ? _session.CampusActivities.ActiveBossCheckpoint : null;
            _activeBossCfg = _activeCheckpoint != null ? _activeCheckpoint.Boss : null;
            Sim = new HongQuanCombatSim(ComputeSeed());
            if (_activeBossCfg != null) Sim.ApplyBossConfig(_activeBossCfg);

            // 5. Player Toto & Minotaur Boss Controllers
            string skinId = _session.Save != null ? _session.Save.Data.SelectedCharacter : "toto_classic";
            var playerGo = new GameObject("HongQuanPlayer");
            Player = playerGo.AddComponent<HongQuanPlayerController>();
            Player.Initialize(skinId, new Vector3(Sim.PlayerX, 0f, Sim.PlayerZ), 0f);

            var bossGo = new GameObject("MinotaurBoss");
            Boss = bossGo.AddComponent<MinotaurBossController>();
            Boss.Initialize(new Vector3(Sim.BossX, 0f, Sim.BossZ), 180f);
            if (_activeBossCfg != null) Boss.ApplyVisualVariant(_activeBossCfg.VisualVariant);

            // 6. Martial Arts HUD & Settlement UI (with seamless Return to Campus Walk!)
            bool hasReturnToWalk = _session.CampusActivities != null && _session.CampusActivities.HasReturnToWalk;
            string bossHeader = _activeBossCfg != null
                ? string.Format("{0} · {1}", _activeBossCfg.BossName, BossEncounterConfig.TierDisplayName(_activeBossCfg.Tier))
                : "蛮角牛头人 · 演武霸主";
            var uiGo = new GameObject("HongQuanUI");
            UI = uiGo.AddComponent<HongQuanUIController>();
            UI.Initialize(_session, TogglePause, ResumeBattle, RestartBattle, ReturnToCampusWalk, ReturnToMenu, hasReturnToWalk, bossHeader);

            // 7. Start Hong Quan BGM & snap camera cleanly
            RestartBattle();
        }

        private int ComputeSeed()
        {
            return ArtReview.Enabled ? 20260501 : System.Environment.TickCount ^ System.Guid.NewGuid().GetHashCode();
        }

        public void TogglePause()
        {
            if (Sim == null || Sim.BattleState == HQBattleState.Victory || Sim.BattleState == HQBattleState.Defeat)
                return;

            if (IsPaused) ResumeBattle();
            else
            {
                IsPaused = true;
                Sim.Pause();
                Time.timeScale = 0f;
                if (_session != null && _session.Audio != null) _session.Audio.SetBgmPaused(true);
                if (UI != null) UI.ShowPaused();
            }
        }

        public void ResumeBattle()
        {
            IsPaused = false;
            if (Sim != null) Sim.Resume();
            Time.timeScale = 1f;
            if (_session != null && _session.Audio != null) _session.Audio.SetBgmPaused(false);
            if (UI != null) UI.ShowFighting();
        }

        public void RestartBattle()
        {
            IsPaused = false;
            _settlementHandled = false;
            _hitStopTimer = 0f;
            _shakeTimer = 0f;
            _endOrbitAngle = 0f;
            Time.timeScale = 1f;

            if (Sim == null) Sim = new HongQuanCombatSim(ComputeSeed());
            else Sim.Reset(ComputeSeed());
            if (_activeBossCfg != null) Sim.ApplyBossConfig(_activeBossCfg);

            if (Player != null) Player.ResetVisuals(new Vector3(Sim.PlayerX, 0f, Sim.PlayerZ), 0f);
            if (Boss != null) Boss.ResetVisuals(new Vector3(Sim.BossX, 0f, Sim.BossZ), 180f);
            if (UI != null)
            {
                UI.ShowFighting();
                string intro = _activeCheckpoint != null && _activeBossCfg != null
                    ? string.Format("打卡点 Boss 战 · {0} — {1}（{2}）！", _activeCheckpoint.DisplayName, _activeBossCfg.BossName, BossEncounterConfig.TierDisplayName(_activeBossCfg.Tier))
                    : "凌云演武 · 洪拳对决蛮角牛头人！";
                UI.ShowCalloutToast(intro, new Color(1.0f, 0.88f, 0.34f), 2.5f);
            }

            _camInitialized = false;
            UpdateActionCamera(0.016f);

            if (_session != null && _session.Audio != null)
            {
                _session.Audio.SetBgmPaused(false);
                _session.Audio.PlayBgm("bgm_hongquan_loop");
            }
        }

        public void ReturnToCampusWalk()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            if (_session != null && _session.CampusActivities != null && _session.CampusActivities.ReturnToCampusWalk(_session.Audio))
                return;
            ReturnToMenu();
        }

        public void ReturnToMenu()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            if (_session != null)
            {
                if (_session.Audio != null) _session.Audio.SetBgmPaused(false);
                _session.LoadMainMenu();
            }
        }

        private void Update()
        {
            if (Sim == null || Player == null || Boss == null) return;

            bool pausePressed, retryPressed;
            HQFrameInput input = Player.PollInput(_cam, out pausePressed, out retryPressed);

            if (pausePressed)
            {
                TogglePause();
                return;
            }

            if ((Sim.BattleState == HQBattleState.Victory || Sim.BattleState == HQBattleState.Defeat) && retryPressed)
            {
                RestartBattle();
                return;
            }

            float unscaledDt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            UpdateAmbientEmbers(IsPaused ? 0f : unscaledDt);

            if (IsPaused) return;

            // Brief crisp hit-stop freeze on heavy martial impacts!
            if (_hitStopTimer > 0f)
            {
                _hitStopTimer -= unscaledDt;
                UpdateActionCamera(unscaledDt);
                return;
            }

            float dt = Mathf.Min(0.05f, Time.deltaTime);
            if (Sim.BattleState == HQBattleState.Fighting)
            {
                Sim.Step(dt, input);
                ProcessSimEvents();
            }

            Player.SyncFromSim(Sim, dt);
            Boss.SyncFromSim(Sim, dt);
            UpdateActionCamera(dt);
            if (UI != null) UI.UpdateHud(Sim, dt);
        }

        private void ProcessSimEvents()
        {
            var events = Sim.Events;
            for (int i = 0; i < events.Count; i++)
            {
                HQSimEvent ev = events[i];
                switch (ev.Kind)
                {
                    case HQSimEventKind.PlayerAttackStart:
                        HandlePlayerAttackStart(ev);
                        break;
                    case HQSimEventKind.PlayerHitBoss:
                        HandlePlayerHitBoss(ev);
                        break;
                    case HQSimEventKind.PlayerComboStep:
                        if (UI != null)
                        {
                            string sub = ev.Move == HQMoveKind.ComboFinisher ? "★ 终结连击 · 破防眩晕!"
                                : (ev.Move == HQMoveKind.BlockCounter ? "★ 沉桥反击 · 眩晕破防!"
                                : (ev.Move == HQMoveKind.PalmStrike ? "★ 铁桥推掌 · 破防击退!"
                                : (ev.Flag ? "★ 连招增伤!" : "")));
                            UI.ShowMoveBanner(ev.Label, ev.Value, ev.Flag || ev.Move == HQMoveKind.ComboFinisher, sub);
                        }
                        break;
                    case HQSimEventKind.PlayerBlocked:
                        PlaySfx("sfx_hq_block", 0.85f);
                        if (_vfx != null) _vfx.SpawnBlockShield(Player.ChestWorldPos + Player.transform.forward * 0.45f, Player.transform.forward);
                        TriggerShake(0.10f, 0.09f);
                        break;
                    case HQSimEventKind.PlayerParried:
                        PlaySfx("sfx_hq_block", 1.0f);
                        PlaySfx("sfx_hq_palm", 0.85f);
                        if (_vfx != null)
                        {
                            Vector3 shieldPos = Player.ChestWorldPos + Player.transform.forward * 0.55f;
                            _vfx.SpawnBlockShield(shieldPos, Player.transform.forward);
                            _vfx.SpawnShockwave(shieldPos, new Color(1.7f, 1.35f, 0.30f, 1f), 0.35f, 3.2f, 0.32f);
                        }
                        TriggerHitStop(0.050f);
                        TriggerShake(0.14f, 0.14f);
                        if (UI != null) UI.ShowCalloutToast("★ 完美铁桥格挡！按 J/K/L 化劲反击！", new Color(1.0f, 0.92f, 0.32f), 1.8f);
                        break;
                    case HQSimEventKind.PlayerDodged:
                        PlaySfx("sfx_hq_dodge", 0.85f);
                        if (_vfx != null)
                        {
                            _vfx.SpawnDustBurst(Player.transform.position, 1.35f);
                            if (ev.Flag)
                            {
                                _vfx.SpawnShockwave(Player.ChestWorldPos, new Color(0.35f, 1.55f, 1.35f, 0.95f), 0.3f, 2.4f, 0.28f);
                            }
                        }
                        if (ev.Flag && UI != null)
                            UI.ShowCalloutToast("★ 完美梅花闪避！体力 +15！", new Color(0.45f, 0.98f, 0.88f), 1.5f);
                        break;
                    case HQSimEventKind.PlayerDamaged:
                        PlaySfx("sfx_hit", 0.92f);
                        Player.TriggerHitFlash();
                        if (_vfx != null)
                            _vfx.SpawnHitSparks(Player.ChestWorldPos, new Color(1.7f, 0.32f, 0.24f, 1f), ev.Flag ? 14 : 9, 6.8f, 0.30f);
                        TriggerShake(ev.Flag ? 0.20f : 0.12f, ev.Flag ? 0.18f : 0.11f);
                        break;
                    case HQSimEventKind.BossPhaseChanged:
                        PlaySfx("sfx_boss_roar", 1.0f);
                        if (_vfx != null)
                        {
                            Color phaseCol = ev.Value >= 3 ? new Color(1.8f, 0.22f, 0.26f, 1f) : new Color(1.8f, 0.72f, 0.18f, 1f);
                            _vfx.SpawnShockwave(Boss.transform.position + Vector3.up * 0.25f, phaseCol, 0.8f, 6.2f, 0.50f);
                            _vfx.SpawnDustBurst(Boss.transform.position, 3.0f);
                        }
                        TriggerShake(0.26f, 0.20f);
                        if (UI != null)
                            UI.ShowCalloutToast("蛮角牛头人进入 " + ev.Label + "！", new Color(1.0f, 0.56f, 0.22f), 2.5f);
                        break;
                    case HQSimEventKind.BossWarningStart:
                        if (ev.BossAttack == BossAttackKind.Charge || ev.BossAttack == BossAttackKind.Stomp || ev.BossAttack == BossAttackKind.HeavySlam)
                            PlaySfx("sfx_boss_roar", 0.78f);
                        else
                            PlaySfx("sfx_hq_whoosh", 0.65f);
                        break;
                    case HQSimEventKind.BossAttackExecute:
                        HandleBossAttackExecute(ev);
                        break;
                    case HQSimEventKind.BossStunned:
                        PlaySfx("sfx_hq_palm", 0.95f);
                        if (_vfx != null)
                            _vfx.SpawnShockwave(Boss.HeadWorldPos, new Color(1.8f, 1.45f, 0.25f, 1f), 0.35f, 2.8f, 0.36f);
                        TriggerHitStop(0.050f);
                        TriggerShake(0.16f, 0.15f);
                        if (UI != null)
                            UI.ShowCalloutToast("★ 蛮角牛头人眩晕破防！全力输出！", new Color(1.0f, 0.90f, 0.26f), 2.0f);
                        break;
                    case HQSimEventKind.BossDefeated:
                        HandleBattleEnded(true);
                        break;
                    case HQSimEventKind.PlayerDefeated:
                        HandleBattleEnded(false);
                        break;
                }
            }
        }

        private void HandlePlayerAttackStart(HQSimEvent ev)
        {
            PlaySfx("sfx_hq_whoosh", ev.Move == HQMoveKind.ComboFinisher ? 0.95f : 0.72f);
            if (_vfx == null) return;

            Vector3 handPos = (ev.Move == HQMoveKind.LightPunch2 || ev.Move == HQMoveKind.PalmStrike)
                ? Player.LeftHandWorldPos
                : Player.RightHandWorldPos;
            Quaternion rot = Quaternion.LookRotation(new Vector3(ev.DirX, 0f, ev.DirZ).normalized, Vector3.up);

            switch (ev.Move)
            {
                case HQMoveKind.LightPunch1:
                case HQMoveKind.LightPunch2:
                    _vfx.SpawnSlashArc(handPos, rot * Quaternion.Euler(0f, 0f, ev.Move == HQMoveKind.LightPunch2 ? -18f : 14f),
                        new Color(1.65f, 1.18f, 0.28f, 0.95f), 1.15f, 0.18f);
                    break;
                case HQMoveKind.HeavyPunch:
                    _vfx.SpawnSlashArc(handPos, rot, new Color(1.9f, 0.78f, 0.18f, 1f), 1.65f, 0.24f);
                    break;
                case HQMoveKind.PalmStrike:
                    _vfx.SpawnSlashArc(Player.ChestWorldPos + Player.transform.forward * 0.5f, rot,
                        new Color(0.35f, 1.65f, 1.25f, 1f), 1.70f, 0.24f);
                    break;
                case HQMoveKind.BlockCounter:
                    _vfx.SpawnSlashArc(handPos, rot, new Color(1.95f, 1.50f, 0.28f, 1f), 1.85f, 0.26f);
                    _vfx.SpawnDustBurst(Player.transform.position, 1.4f);
                    break;
                case HQMoveKind.DodgeCounter:
                    _vfx.SpawnSlashArc(handPos, rot, new Color(0.45f, 1.65f, 1.90f, 1f), 1.55f, 0.22f);
                    _vfx.SpawnDustBurst(Player.transform.position, 1.5f);
                    break;
                case HQMoveKind.ComboFinisher:
                    _vfx.SpawnSlashArc(handPos, rot * Quaternion.Euler(0f, 0f, 22f), new Color(2.0f, 0.92f, 0.18f, 1f), 2.10f, 0.30f);
                    _vfx.SpawnSlashArc(Player.LeftHandWorldPos, rot * Quaternion.Euler(0f, 0f, -22f), new Color(1.9f, 0.32f, 0.22f, 1f), 2.00f, 0.30f);
                    _vfx.SpawnDustBurst(Player.transform.position, 2.0f);
                    break;
            }
        }

        private void HandlePlayerHitBoss(HQSimEvent ev)
        {
            bool heavy = (ev.Move == HQMoveKind.HeavyPunch || ev.Move == HQMoveKind.PalmStrike ||
                          ev.Move == HQMoveKind.BlockCounter || ev.Move == HQMoveKind.DodgeCounter ||
                          ev.Move == HQMoveKind.ComboFinisher);
            Boss.TriggerHitFlash(heavy);

            Vector3 hitPos = new Vector3(ev.PosX, Boss.ChestWorldPos.y, ev.PosZ);

            switch (ev.Move)
            {
                case HQMoveKind.LightPunch1:
                case HQMoveKind.LightPunch2:
                    PlaySfx("sfx_hq_punch_light", 0.85f);
                    if (_vfx != null) _vfx.SpawnHitSparks(hitPos, new Color(1.75f, 1.25f, 0.32f, 1f), 10, 7.0f, 0.26f);
                    TriggerShake(0.07f, 0.06f);
                    break;
                case HQMoveKind.HeavyPunch:
                    PlaySfx("sfx_hq_punch_heavy", 0.96f);
                    if (_vfx != null)
                    {
                        _vfx.SpawnHitSparks(hitPos, new Color(1.95f, 0.85f, 0.22f, 1f), 16, 8.8f, 0.32f);
                        _vfx.SpawnShockwave(hitPos, new Color(1.85f, 1.05f, 0.25f, 0.95f), 0.3f, 2.4f, 0.28f);
                    }
                    TriggerHitStop(0.045f);
                    TriggerShake(0.15f, 0.15f);
                    break;
                case HQMoveKind.PalmStrike:
                    PlaySfx("sfx_hq_palm", 0.96f);
                    if (_vfx != null)
                    {
                        _vfx.SpawnHitSparks(hitPos, new Color(0.35f, 1.75f, 1.28f, 1f), 16, 9.2f, 0.34f);
                        _vfx.SpawnShockwave(hitPos, new Color(0.40f, 1.65f, 1.25f, 0.95f), 0.35f, 3.0f, 0.30f,
                            Quaternion.LookRotation(new Vector3(ev.DirX, 0f, ev.DirZ).normalized) * Quaternion.Euler(90f, 0f, 0f));
                    }
                    TriggerHitStop(0.045f);
                    TriggerShake(0.16f, 0.15f);
                    break;
                case HQMoveKind.BlockCounter:
                    PlaySfx("sfx_hq_punch_heavy", 1.0f);
                    PlaySfx("sfx_hq_palm", 0.92f);
                    if (_vfx != null)
                    {
                        _vfx.SpawnHitSparks(hitPos, new Color(2.0f, 1.52f, 0.28f, 1f), 20, 9.8f, 0.36f);
                        _vfx.SpawnShockwave(hitPos, new Color(1.95f, 1.40f, 0.25f, 1f), 0.4f, 3.6f, 0.34f);
                    }
                    TriggerHitStop(0.055f);
                    TriggerShake(0.18f, 0.19f);
                    break;
                case HQMoveKind.DodgeCounter:
                    PlaySfx("sfx_hq_punch_heavy", 0.90f);
                    if (_vfx != null)
                        _vfx.SpawnHitSparks(hitPos, new Color(0.45f, 1.75f, 1.95f, 1f), 15, 8.6f, 0.30f);
                    TriggerHitStop(0.040f);
                    TriggerShake(0.12f, 0.12f);
                    break;
                case HQMoveKind.ComboFinisher:
                    PlaySfx("sfx_hq_punch_heavy", 1.0f);
                    PlaySfx("sfx_hq_palm", 1.0f);
                    if (_vfx != null)
                    {
                        _vfx.SpawnHitSparks(hitPos, new Color(2.0f, 0.96f, 0.20f, 1f), 24, 11.0f, 0.40f);
                        _vfx.SpawnShockwave(hitPos, new Color(2.0f, 0.56f, 0.18f, 1f), 0.4f, 4.4f, 0.38f);
                        _vfx.SpawnDustBurst(Boss.transform.position, 2.8f);
                    }
                    TriggerHitStop(0.060f);
                    TriggerShake(0.24f, 0.23f);
                    break;
            }
        }

        private void HandleBossAttackExecute(HQSimEvent ev)
        {
            Vector3 pos = new Vector3(ev.PosX, 0.10f, ev.PosZ);
            Vector3 dir = new Vector3(ev.DirX, 0f, ev.DirZ);
            Quaternion rot = dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir.normalized, Vector3.up) : Boss.transform.rotation;

            switch (ev.BossAttack)
            {
                case BossAttackKind.Swipe:
                case BossAttackKind.Combo:
                    PlaySfx("sfx_hq_whoosh", 0.92f);
                    if (_vfx != null)
                        _vfx.SpawnSlashArc(Boss.ChestWorldPos, rot * Quaternion.Euler(0f, 0f, ev.Flag ? -14f : 12f),
                            new Color(1.85f, 0.38f, 0.18f, 0.95f), 2.5f, 0.24f);
                    break;
                case BossAttackKind.HeavySlam:
                    PlaySfx("sfx_boss_stomp", 0.98f);
                    if (_vfx != null)
                    {
                        _vfx.SpawnShockwave(pos, new Color(1.9f, 0.48f, 0.16f, 1f), 0.5f, 3.6f, 0.38f);
                        _vfx.SpawnDustBurst(pos, 2.6f);
                    }
                    TriggerShake(0.20f, 0.18f);
                    break;
                case BossAttackKind.Charge:
                    PlaySfx("sfx_boss_roar", 0.95f);
                    if (_vfx != null) _vfx.SpawnDustBurst(Boss.transform.position, 2.2f);
                    TriggerShake(0.14f, 0.11f);
                    break;
                case BossAttackKind.Stomp:
                    PlaySfx("sfx_boss_stomp", 1.0f);
                    if (_vfx != null)
                    {
                        _vfx.SpawnShockwave(Boss.transform.position + Vector3.up * 0.12f, new Color(1.95f, 0.34f, 0.14f, 1f), 0.6f, 5.0f, 0.46f);
                        _vfx.SpawnDustBurst(Boss.transform.position, 3.6f);
                    }
                    TriggerShake(0.26f, 0.22f);
                    break;
            }
        }

        private void HandleBattleEnded(bool defeatedBoss)
        {
            if (_settlementHandled) return;
            _settlementHandled = true;

            if (defeatedBoss)
            {
                PlaySfx("sfx_boss_defeat", 1.0f);
                TriggerHitStop(0.075f);
                TriggerShake(0.28f, 0.20f);
                if (_vfx != null)
                {
                    _vfx.SpawnVictoryBurst(Player.transform.position);
                    _vfx.SpawnVictoryBurst(Boss.transform.position);
                }
            }
            else
            {
                PlaySfx("sfx_hit", 0.95f);
            }

            List<string> newAch = new List<string>();
            bool unlockedOutfit = false;
            bool isFirstClear = false;
            bool campusCompletedNow = false;
            int cherryReward = 0;

            if (_session != null && _session.Save != null)
            {
                var ctx = _session.CampusActivities != null ? _session.CampusActivities.ReturnContext : null;
                if (_activeCheckpoint != null && ctx != null && ctx.HasContext)
                {
                    string bossId = _activeBossCfg != null ? _activeBossCfg.BossId : _activeCheckpoint.CheckpointId;
                    string bossName = _activeBossCfg != null ? _activeBossCfg.BossName : "蛮角牛头人";
                    _session.Save.RecordCheckpointBossBattle(
                        ctx.MapId, _activeCheckpoint.CheckpointId, bossId, bossName,
                        defeatedBoss, Sim.Score, Sim.Rank, Sim.MaxCombo, Sim.Parries,
                        _activeCheckpoint.FirstClearReward, _activeCheckpoint.RepeatReward,
                        ctx.TotalCheckpointsOnMap,
                        out isFirstClear, out campusCompletedNow, out cherryReward,
                        newAch, out unlockedOutfit);

                    if (defeatedBoss)
                    {
                        string toast = string.Format("★ 击败【{0}】！{1}车厘子 +{2}",
                            bossName, isFirstClear ? "首通奖励 " : "切磋奖励 ", cherryReward);
                        _session.CampusActivities.SetReturnToast(toast, campusCompletedNow);
                    }
                    else
                    {
                        _session.CampusActivities.SetReturnToast("已返回打卡点：" + _activeCheckpoint.DisplayName + "，随时可再次挑战！", false);
                    }
                }
                else if (_session.Activities != null)
                {
                    cherryReward = _session.Activities.GrantHongQuanRewards(
                        _session.Save, defeatedBoss, Sim.Score, Sim.Rank, Sim.MaxCombo, Sim.Parries,
                        out newAch, out unlockedOutfit);
                    isFirstClear = defeatedBoss;
                }
            }

            if (UI != null)
                UI.ShowSettlement(Sim, cherryReward, newAch, unlockedOutfit, isFirstClear, campusCompletedNow);
        }

        private void UpdateActionCamera(float dt)
        {
            if (_cam == null || Sim == null) return;

            Vector3 pPos = new Vector3(Sim.PlayerX, 1.05f, Sim.PlayerZ);
            Vector3 bPos = new Vector3(Sim.BossX, 1.55f, Sim.BossZ);
            Vector3 toBoss = bPos - pPos;
            toBoss.y = 0f;
            float sep = toBoss.magnitude;
            Vector3 fwd = sep > 0.1f ? (toBoss / sep) : Vector3.forward;
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);

            Vector3 desiredPos;
            Vector3 desiredLook;

            if (Sim.BattleState == HQBattleState.Victory || Sim.BattleState == HQBattleState.Defeat)
            {
                _endOrbitAngle += dt * 18f;
                Quaternion orbit = Quaternion.Euler(0f, _endOrbitAngle, 0f);
                Vector3 focus = Sim.BattleState == HQBattleState.Victory ? pPos : (pPos * 0.5f + bPos * 0.5f);
                desiredPos = focus + orbit * new Vector3(0f, 2.2f, -5.8f);
                desiredLook = focus + Vector3.up * 0.25f;
            }
            else
            {
                // Smooth lock-on framing keeping BOTH Toto and the Minotaur cleanly visible!
                Vector3 mid = Vector3.Lerp(pPos, bPos, 0.42f);
                float backDist = Mathf.Clamp(6.2f + sep * 0.52f, 6.8f, 11.4f);
                float height = Mathf.Clamp(3.15f + sep * 0.15f, 3.25f, 4.75f);
                float shoulderOffset = 1.65f;

                desiredPos = pPos - fwd * backDist + right * shoulderOffset;
                desiredPos.y = height;

                // Keep camera comfortably inside the pagoda sightline ring
                float camR = new Vector2(desiredPos.x, desiredPos.z).magnitude;
                if (camR > 16.8f)
                {
                    float scale = 16.8f / camR;
                    desiredPos.x *= scale;
                    desiredPos.z *= scale;
                }
                desiredLook = mid + Vector3.up * 0.18f;
            }

            if (!_camInitialized)
            {
                _cam.transform.position = desiredPos;
                _camLookPoint = desiredLook;
                _cam.transform.LookAt(_camLookPoint, Vector3.up);
                _camInitialized = true;
            }
            else
            {
                float smooth = 1f - Mathf.Exp(-7.5f * Mathf.Max(0.001f, dt));
                _cam.transform.position = Vector3.SmoothDamp(_cam.transform.position, desiredPos, ref _camVelocity, 0.15f, 45f, dt);
                _camLookPoint = Vector3.Lerp(_camLookPoint, desiredLook, smooth);
                _cam.transform.LookAt(_camLookPoint, Vector3.up);
            }

            // Tasteful camera shake (strictly respecting Save.Data.Settings.CameraShakeEnabled!)
            bool shakeAllowed = _session == null || _session.Save == null || _session.Save.Data.Settings.CameraShakeEnabled;
            if (_shakeTimer > 0f && shakeAllowed)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
                float ratio = _shakeDuration > 0.001f ? (_shakeTimer / _shakeDuration) : 0f;
                float amp = _shakeIntensity * ratio;
                _cam.transform.position += new Vector3(
                    Mathf.Sin(Time.unscaledTime * 72f) * amp,
                    Mathf.Cos(Time.unscaledTime * 86f) * amp * 0.72f,
                    0f);
            }
            else if (!shakeAllowed)
            {
                _shakeTimer = 0f;
            }
        }

        private void BuildArenaWorld()
        {
            var worldRoot = new GameObject("HongQuanArenaWorld");

            // Spawn baked fantasy martial arts dojo assets via CampusArt.Spawn
            bool hasPlatform = TrySpawnArt("HQ_ArenaPlatform", worldRoot.transform);
            TrySpawnArt("HQ_PerimeterRing", worldRoot.transform);
            TrySpawnArt("HQ_PagodaBackdrop", worldRoot.transform);

            // Graceful fallback only if art prefabs have not been baked yet in a unit test project
            if (!hasPlatform)
            {
                Debug.LogWarning("[HongQuan] HQ_ArenaPlatform prefab not found; creating procedural octagonal stone arena fallback.");
                BuildFallbackArena(worldRoot.transform);
            }
        }

        private static bool TrySpawnArt(string key, Transform parent)
        {
            if (Resources.Load<GameObject>("Art/" + key) == null) return false;
            CampusArt.Spawn(key, parent);
            return true;
        }

        private static void BuildFallbackArena(Transform parent)
        {
            var stoneMat = ProceduralMeshUtil.GetMaterial("HQStoneFallback", new Color(0.76f, 0.70f, 0.60f), 0.25f);
            var trimMat = ProceduralMeshUtil.GetMaterial("HQTrimFallback", new Color(0.68f, 0.18f, 0.16f), 0.30f);
            var pillarMat = ProceduralMeshUtil.GetMaterial("HQPillarFallback", new Color(0.58f, 0.14f, 0.14f), 0.30f);

            ProceduralMeshUtil.CreatePart(parent, "FallbackPlatform",
                ProceduralMeshUtil.CreateCylinderMesh("HQOctPlatform", 14.8f, 14.5f, 0.8f, 8),
                stoneMat, new Vector3(0f, -0.4f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(parent, "FallbackRim",
                ProceduralMeshUtil.CreateCylinderMesh("HQOctRim", 13.0f, 13.0f, 0.06f, 8),
                trimMat, new Vector3(0f, 0.01f, 0f), Vector3.zero);

            for (int i = 0; i < 8; i++)
            {
                float a = (i * 45f + 22.5f) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a) * 14.2f, 2.2f, Mathf.Sin(a) * 14.2f);
                ProceduralMeshUtil.CreatePart(parent, "FallbackPillar_" + i,
                    ProceduralMeshUtil.CreateCylinderMesh("HQPillar", 0.42f, 0.36f, 4.4f, 8),
                    pillarMat, p, Vector3.zero);
            }
        }

        private void SpawnAmbientEmbers()
        {
            var emberRoot = new GameObject("DojoAmbientEmbers");
            emberRoot.transform.SetParent(transform, false);

            _emberMesh = ProceduralMeshUtil.CreateFacetedSphere("HQEmber", Vector3.one * 0.09f, 6, 4);
            Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Standard");
            _emberMat = new Material(s);
            Color glow = new Color(1.85f, 1.15f, 0.28f, 0.90f);
            if (_emberMat.HasProperty("_BaseColor")) _emberMat.SetColor("_BaseColor", glow);
            _emberMat.color = glow;
            if (_emberMat.HasProperty("_Surface")) _emberMat.SetFloat("_Surface", 1f);
            _emberMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _emberMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            _emberMat.SetFloat("_ZWrite", 0f);
            _emberMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _emberMat.renderQueue = 3110;

            for (int i = 0; i < 28; i++)
            {
                float angle = (i * 137.5f) * Mathf.Deg2Rad;
                float radius = Random.Range(10.5f, 15.2f);
                Vector3 origin = new Vector3(Mathf.Cos(angle) * radius, Random.Range(0.6f, 3.2f), Mathf.Sin(angle) * radius);

                var go = new GameObject("Ember_" + i);
                go.transform.SetParent(emberRoot.transform, false);
                go.transform.position = origin;
                go.transform.localScale = Vector3.one * Random.Range(0.65f, 1.35f);
                go.AddComponent<MeshFilter>().sharedMesh = _emberMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _emberMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;

                _embers.Add(new FloatingEmber
                {
                    Tr = go.transform,
                    Origin = origin,
                    Speed = Random.Range(0.55f, 1.35f),
                    SwayPhase = Random.Range(0f, Mathf.PI * 2f),
                    SwayAmp = Random.Range(0.25f, 0.65f),
                    MaxHeight = Random.Range(5.5f, 9.5f),
                    Age = Random.Range(0f, 5f),
                });
            }
        }

        private void UpdateAmbientEmbers(float dt)
        {
            if (dt <= 0f) return;
            for (int i = 0; i < _embers.Count; i++)
            {
                var e = _embers[i];
                if (e.Tr == null) continue;
                e.Age += dt;
                float h = (e.Age * e.Speed) % e.MaxHeight;
                float sway = Mathf.Sin(e.Age * 1.9f + e.SwayPhase) * e.SwayAmp;
                e.Tr.position = new Vector3(e.Origin.x + sway, e.Origin.y + h, e.Origin.z + Mathf.Cos(e.Age * 1.5f + e.SwayPhase) * e.SwayAmp);
            }
        }

        private void TriggerHitStop(float duration)
        {
            if (duration > _hitStopTimer) _hitStopTimer = duration;
        }

        private void TriggerShake(float duration, float intensity)
        {
            if (duration > _shakeTimer)
            {
                _shakeTimer = duration;
                _shakeDuration = duration;
            }
            if (intensity > _shakeIntensity) _shakeIntensity = intensity;
        }

        private void PlaySfx(string name, float volumeScale = 1f)
        {
            if (_session != null && _session.Audio != null)
                _session.Audio.PlaySfx(name, volumeScale);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (_emberMesh != null) Destroy(_emberMesh);
            if (_emberMat != null) Destroy(_emberMat);
        }
    }
}
