// Toto 快跑 V2.1 - Badminton Indoor Arena Coordinator (BWF court, stadium lighting, Player & Rival AI, shuttle trail, reticle, broadcast camera).
using System.Collections.Generic;
using UnityEngine;
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class BadmintonSceneController : MonoBehaviour
    {
        public int targetPoints = 21;

        public BadmintonMatchSim Sim { get; private set; }
        public BadmintonPlayerController Player { get; private set; }
        public BadmintonUIController UI { get; private set; }
        public TotoVfxSystem Vfx { get; private set; }
        public Transform AiTransform { get; private set; }
        public Transform ShuttleTransform { get; private set; }
        public Transform LandingReticleTransform { get; private set; }
        public bool IsPaused { get; private set; }

        private GameSession _session;
        private Camera _cam;
        private Transform _arenaRoot;

        // Rival AI visual rig
        private TotoRigRefs _aiRig;
        private TotoAnimatorDriver _aiAnim;
        private BadmintonAnimState _aiAnimState = BadmintonAnimState.Idle;
        private float _aiRecoverTimer;
        private float _aiYaw = 180f;

        // Shuttlecock visuals + dynamic trail + predicted landing reticle
        private TrailRenderer _shuttleTrail;
        private Material _trailMat;
        private Material _reticleOuterMat;
        private Material _reticleInnerMat;
        private Transform _reticleInnerTr;
        private float _reticlePredTimer;
        private LandingPrediction _cachedReticlePred;

        // Broadcast follow camera & smash shake
        private readonly Vector3 _camBasePos = new Vector3(0f, 6.4f, -10.8f);
        private float _shakeTime;
        private float _shakeAmp;

        // Match lifecycle tracking
        private readonly List<BadmintonSimEvent> _frameEvents = new List<BadmintonSimEvent>(16);
        private BadmintonMatchState _prevState = BadmintonMatchState.WaitingServe;
        private bool _settlementRecorded;

        private void Start()
        {
            _session = GameSession.EnsureExists();
            Time.timeScale = 1f;
            IsPaused = false;
            _settlementRecorded = false;

            // 1. Setup Broadcast Camera + Championship Indoor Stadium Lighting
            _cam = Camera.main;
            if (_cam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                _cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            _cam.fieldOfView = 46f;
            _cam.transform.position = _camBasePos;
            _cam.transform.LookAt(new Vector3(0f, 1.35f, 0.8f));
            CampusLight.BadmintonHall(_cam);

            // 2. Build Badminton Indoor Arena (CourtFloor, NetAssembly, StadiumHall)
            BuildArenaEnvironment();

            // 3. VFX System & Badminton BGM
            Vfx = TotoVfxSystem.Create("BadmintonVfx");
            if (_session.Audio != null)
            {
                _session.Audio.SetBgmPaused(false);
                _session.Audio.PlayBgm("bgm_badminton_loop");
            }

            // 4. Initialize Pure C# Simulation with Selected Difficulty (prioritizing Campus Walk activity entry!)
            bool hasReturnToWalk = _session.CampusActivities != null && _session.CampusActivities.HasReturnToWalk;
            int diffIdx = hasReturnToWalk
                ? Mathf.Clamp(_session.CampusActivities.SelectedBadmintonDifficulty, 0, 3)
                : ((_session.Activities != null)
                    ? Mathf.Clamp(_session.Activities.SelectedBadmintonDifficulty, 0, 3)
                    : (int)BadmintonDifficulty.Normal);
            Sim = new BadmintonMatchSim();
            Sim.StartMatch((BadmintonDifficulty)diffIdx, targetPoints, System.Environment.TickCount & 0x7FFFFFFF);
            _prevState = Sim.State;

            // 5. Spawn Player Toto (South Court) & Rival AI Opponent (North Court)
            string playerSkin = (_session.Save != null && !string.IsNullOrEmpty(_session.Save.Data.SelectedCharacter))
                ? _session.Save.Data.SelectedCharacter
                : "toto_classic";
            var playerGo = new GameObject("TotoBadmintonPlayer");
            Player = playerGo.AddComponent<BadmintonPlayerController>();
            Player.Initialize(_session, Sim, Vfx, _cam, playerSkin, OnPlayerShotCallback);

            BuildRivalAi();

            // 6. Spawn Shuttlecock + Dynamic Glow Trail + Ground Landing Reticle
            BuildShuttlecock();
            BuildLandingReticle();
            SyncShuttleVisuals(0.016f, true);

            // 7. Broadcast Championship HUD, Pause, Custom Keybinds & Settlement UI (with Return to Campus Walk!)
            var uiGo = new GameObject("BadmintonUI");
            UI = uiGo.AddComponent<BadmintonUIController>();
            UI.Initialize(_session, TogglePause, ResumeMatch, RestartMatch, SetDifficulty, ReturnToCampusWalk, ReturnToMenu, hasReturnToWalk);
            UI.ShowCallout(hasReturnToWalk ? "校园体育羽毛球活动 · 发球准备!" : "发球准备 · 比赛开始!", new Color(0.08f, 0.44f, 0.56f, 0.94f), 1.6f);
        }

        private void BuildArenaEnvironment()
        {
            _arenaRoot = new GameObject("BadmintonArenaRoot").transform;

            if (Resources.Load<GameObject>("Art/Badm_CourtFloor") != null)
                CampusArt.Spawn("Badm_CourtFloor", _arenaRoot);
            else
                BuildFallbackCourtFloor(_arenaRoot);

            if (Resources.Load<GameObject>("Art/Badm_NetAssembly") != null)
                CampusArt.Spawn("Badm_NetAssembly", _arenaRoot);
            else
                BuildFallbackNetAssembly(_arenaRoot);

            if (Resources.Load<GameObject>("Art/Badm_StadiumHall") != null)
                CampusArt.Spawn("Badm_StadiumHall", _arenaRoot);
            else
                BuildFallbackStadiumHall(_arenaRoot);
        }

        private void BuildRivalAi()
        {
            var aiGo = new GameObject("RivalBadmintonAI");
            AiTransform = aiGo.transform;
            AiTransform.position = new Vector3(Sim.Ai.X, 0f, Sim.Ai.Z);
            AiTransform.rotation = Quaternion.Euler(0f, 180f, 0f);

            _aiRig = TotoCharacterBuilder.BuildToto(AiTransform, "rival_badminton");
            _aiAnim = aiGo.AddComponent<TotoAnimatorDriver>();
            _aiAnim.Initialize(_aiRig);
            BadmintonPlayerController.AttachBadmintonRacket(_aiRig);
        }

        private void BuildShuttlecock()
        {
            GameObject shuttleGo;
            if (Resources.Load<GameObject>("Art/Badm_Shuttlecock") != null)
            {
                shuttleGo = CampusArt.Spawn("Badm_Shuttlecock", null);
            }
            else
            {
                shuttleGo = BuildFallbackShuttlecock();
            }
            ShuttleTransform = shuttleGo.transform;

            // Attach dynamic glowing TrailRenderer
            _shuttleTrail = shuttleGo.AddComponent<TrailRenderer>();
            _shuttleTrail.time = 0.24f;
            _shuttleTrail.minVertexDistance = 0.06f;
            _shuttleTrail.startWidth = 0.11f;
            _shuttleTrail.endWidth = 0.01f;
            _shuttleTrail.numCapVertices = 4;
            _shuttleTrail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _shuttleTrail.receiveShadows = false;

            Shader trShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Standard");
            _trailMat = new Material(trShader);
            _trailMat.SetFloat("_Surface", 1f);
            _trailMat.SetFloat("_Blend", 1f);
            _trailMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _trailMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            _trailMat.SetFloat("_ZWrite", 0f);
            _trailMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _trailMat.SetOverrideTag("RenderType", "Transparent");
            _trailMat.renderQueue = 3110;
            _shuttleTrail.sharedMaterial = _trailMat;

            ApplyTrailStyle(ShotKind.Normal);
        }

        private void BuildLandingReticle()
        {
            var root = new GameObject("Badm_LandingReticle");
            LandingReticleTransform = root.transform;
            LandingReticleTransform.position = new Vector3(0f, 0.03f, -3.5f);

            Shader fxShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Standard");
            _reticleOuterMat = MakeAdditiveMat(fxShader, new Color(1.0f, 0.86f, 0.22f, 0.90f));
            _reticleInnerMat = MakeAdditiveMat(fxShader, new Color(0.25f, 1.15f, 1.35f, 0.85f));

            var outer = new GameObject("ReticleOuter");
            outer.transform.SetParent(LandingReticleTransform, false);
            outer.AddComponent<MeshFilter>().sharedMesh = CreateRingMesh("LandingOuter", 0.34f, 0.46f, 28);
            var or = outer.AddComponent<MeshRenderer>();
            or.sharedMaterial = _reticleOuterMat;
            or.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            or.receiveShadows = false;

            var inner = new GameObject("ReticleInner");
            inner.transform.SetParent(LandingReticleTransform, false);
            inner.AddComponent<MeshFilter>().sharedMesh = CreateRingMesh("LandingInner", 0.04f, 0.16f, 18);
            var ir = inner.AddComponent<MeshRenderer>();
            ir.sharedMaterial = _reticleInnerMat;
            ir.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ir.receiveShadows = false;
            _reticleInnerTr = inner.transform;

            LandingReticleTransform.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (Sim == null || Player == null) return;

            PollGlobalHotkeys();

            bool blockInput = IsPaused || (UI != null && (UI.IsPauseOpen || UI.IsKeyBindOpen || UI.IsResultOpen));
            Player.InputLocked = blockInput;

            if (!IsPaused)
            {
                float dt = Time.deltaTime;
                if (dt > 0.05f) dt = 0.05f;

                Player.TickPlayer(dt);
                Sim.Step(dt);

                // Sync player position back when rally resets automatically from PointPause -> WaitingServe
                if (_prevState != BadmintonMatchState.WaitingServe && Sim.State == BadmintonMatchState.WaitingServe)
                {
                    Player.SyncFromSim();
                    if (_shuttleTrail != null) _shuttleTrail.Clear();
                    _cachedReticlePred = new LandingPrediction();
                    if (UI != null)
                        UI.ShowCallout(Sim.ServerIsPlayer ? "轮到你发球!" : "对手发球!", new Color(0.08f, 0.42f, 0.56f, 0.92f), 1.15f);
                }
                _prevState = Sim.State;

                ProcessSimEvents();
                UpdateRivalAiVisuals(dt);
                SyncShuttleVisuals(dt, false);
                UpdateLandingReticle(dt);
                UpdateBroadcastCamera(dt);
            }

            if (UI != null) UI.UpdateUi(Sim, Player, Time.unscaledDeltaTime);
        }

        private void PollGlobalHotkeys()
        {
            if (BadmintonKeyUtil.IsEscapePressedThisFrame())
            {
                if (UI != null && UI.IsResultOpen) return;
                if (UI != null && UI.IsKeyBindOpen)
                {
                    if (UI.IsListeningForRebind) UI.CancelRebindListening();
                    else UI.CloseKeyBindModal();
                    return;
                }
                TogglePause();
            }
        }

        private void OnPlayerShotCallback(ShotResult res)
        {
            if (res.Success)
            {
                ApplyTrailStyle(res.ActualShot);
                _reticlePredTimer = 0f;
            }
            else if (!string.IsNullOrEmpty(res.CallText) && Sim.State == BadmintonMatchState.Rally && UI != null)
            {
                UI.ShowCallout(res.CallText, new Color(0.42f, 0.24f, 0.22f, 0.88f), 0.75f);
            }
        }

        private void ProcessSimEvents()
        {
            _frameEvents.Clear();
            Sim.DrainEvents(_frameEvents);

            for (int i = 0; i < _frameEvents.Count; i++)
            {
                BadmintonSimEvent ev = _frameEvents[i];
                Vector3 pos = new Vector3(ev.X, ev.Y, ev.Z);

                switch (ev.Kind)
                {
                    case ShuttleEventKind.ServeLaunched:
                        ApplyTrailStyle(ShotKind.Serve);
                        if (_shuttleTrail != null) _shuttleTrail.Clear();
                        _reticlePredTimer = 0f;
                        if (_session.Audio != null) _session.Audio.PlaySfx("sfx_racket_hit", 0.82f);
                        if (Vfx != null)
                            Vfx.SpawnSlashArc(pos, Quaternion.Euler(0f, ev.ByPlayer ? 0f : 180f, 0f), new Color(0.30f, 1.35f, 1.65f, 0.95f), 1.15f, 0.22f);
                        break;

                    case ShuttleEventKind.HitByPlayer:
                    case ShuttleEventKind.HitByAi:
                        ApplyTrailStyle(ev.Shot);
                        _reticlePredTimer = 0f;
                        SpawnHitFeedback(ev, pos);
                        break;

                    case ShuttleEventKind.NetCordGrazed:
                        if (_session.Audio != null) _session.Audio.PlaySfx("sfx_net_thud", 0.65f);
                        if (Vfx != null) Vfx.SpawnHitSparks(pos, new Color(1.4f, 1.35f, 0.85f, 0.9f), 8, 4.5f, 0.24f);
                        if (UI != null) UI.ShowCallout("滚网过球!", new Color(0.18f, 0.44f, 0.56f, 0.92f), 0.95f);
                        break;

                    case ShuttleEventKind.NetFault:
                        if (_session.Audio != null) _session.Audio.PlaySfx("sfx_net_thud", 0.95f);
                        if (Vfx != null) Vfx.SpawnHitSparks(pos, new Color(1.5f, 0.45f, 0.35f, 0.95f), 10, 5.0f, 0.28f);
                        break;

                    case ShuttleEventKind.GroundIn:
                        if (Vfx != null) Vfx.SpawnShockwave(pos + Vector3.up * 0.04f, new Color(0.35f, 1.45f, 0.85f, 0.9f), 0.15f, 0.95f, 0.35f);
                        break;

                    case ShuttleEventKind.GroundOut:
                        if (Vfx != null) Vfx.SpawnShockwave(pos + Vector3.up * 0.04f, new Color(1.65f, 0.32f, 0.28f, 0.9f), 0.15f, 1.05f, 0.38f);
                        break;

                    case ShuttleEventKind.PointAwarded:
                        HandlePointAwarded(ev);
                        break;

                    case ShuttleEventKind.MatchFinished:
                        HandleMatchFinished();
                        break;
                }
            }
        }

        private void SpawnHitFeedback(BadmintonSimEvent ev, Vector3 pos)
        {
            Quaternion arcRot = Quaternion.Euler(0f, ev.ByPlayer ? 0f : 180f, 0f);

            if (ev.Shot == ShotKind.Smash || ev.Shot == ShotKind.NetKill)
            {
                if (_session.Audio != null) _session.Audio.PlaySfx("sfx_racket_smash", 1.0f);
                if (Vfx != null)
                {
                    Color fiery = new Color(1.85f, 0.82f, 0.16f, 1.0f);
                    Vfx.SpawnHitSparks(pos, fiery, 16, 9.2f, 0.34f);
                    Vfx.SpawnShockwave(pos, new Color(1.85f, 1.25f, 0.22f, 0.95f), 0.22f, 1.55f, 0.28f,
                        Quaternion.Euler(90f, 0f, 0f));
                    Vfx.SpawnSlashArc(pos, arcRot * Quaternion.Euler(28f, 0f, 0f), fiery, 1.55f, 0.22f);
                }
                TriggerCameraShake(ev.ByPlayer ? 0.24f : 0.14f, 0.18f);

                if (ev.ByPlayer && UI != null)
                {
                    string txt = ev.Shot == ShotKind.NetKill
                        ? "★ 网前扑杀!"
                        : (ev.Timing == TimingQuality.Perfect ? "★ 完美扣杀!" : "大力扣杀!");
                    UI.ShowCallout(txt, new Color(0.84f, 0.34f, 0.08f, 0.95f), 1.15f);
                }
                else if (!ev.ByPlayer && UI != null && !string.IsNullOrEmpty(ev.Message))
                {
                    UI.ShowCallout(ev.Message, new Color(0.64f, 0.22f, 0.24f, 0.90f), 0.95f);
                }
            }
            else if (ev.Shot == ShotKind.Drop)
            {
                if (_session.Audio != null) _session.Audio.PlaySfx("sfx_racket_drop", 0.88f);
                if (Vfx != null)
                {
                    Color emerald = new Color(0.26f, 1.55f, 0.88f, 0.95f);
                    Vfx.SpawnSlashArc(pos, arcRot, emerald, 1.15f, 0.20f);
                    Vfx.SpawnHitSparks(pos, emerald, 7, 4.5f, 0.22f);
                }
                if (ev.ByPlayer && UI != null)
                    UI.ShowCallout(ev.Timing == TimingQuality.Perfect ? "★ 精准吊球!" : "轻巧吊球", new Color(0.08f, 0.48f, 0.36f, 0.92f), 0.95f);
            }
            else
            {
                if (_session.Audio != null) _session.Audio.PlaySfx("sfx_racket_hit", ev.Timing == TimingQuality.Perfect ? 0.95f : 0.82f);
                if (Vfx != null)
                {
                    Color cyan = ev.Timing == TimingQuality.Perfect
                        ? new Color(1.55f, 1.32f, 0.32f, 1.0f)
                        : new Color(0.28f, 1.38f, 1.72f, 0.95f);
                    Vfx.SpawnSlashArc(pos, arcRot, cyan, 1.25f, 0.20f);
                    Vfx.SpawnHitSparks(pos, cyan, ev.Timing == TimingQuality.Perfect ? 12 : 8, 6.2f, 0.25f);
                }
                if (ev.ByPlayer && UI != null && (ev.Timing == TimingQuality.Perfect || ev.Shot == ShotKind.Clear || ev.Shot == ShotKind.Lift))
                {
                    string lbl = ev.Shot == ShotKind.Clear ? "高远球" : (ev.Shot == ShotKind.Lift ? "低手挑球" : "★ 完美击球!");
                    UI.ShowCallout(lbl, new Color(0.08f, 0.40f, 0.62f, 0.92f), 0.90f);
                }
            }
        }

        private void HandlePointAwarded(BadmintonSimEvent ev)
        {
            if (_session.Audio != null)
            {
                _session.Audio.PlaySfx("sfx_whistle_point", 0.82f);
                if (ev.ByPlayer && (Sim.RallyCount >= 5 || ev.Shot == ShotKind.Smash || ev.Shot == ShotKind.NetKill))
                    _session.Audio.PlaySfx("sfx_crowd_cheer", 0.72f);
            }

            if (UI != null)
            {
                Color col = ev.ByPlayer
                    ? new Color(0.08f, 0.52f, 0.38f, 0.96f)
                    : new Color(0.72f, 0.20f, 0.22f, 0.96f);
                string prefix = ev.ByPlayer ? "★ " : "";
                UI.ShowCallout(prefix + ev.Message, col, 1.45f);
            }
        }

        private void HandleMatchFinished()
        {
            if (_settlementRecorded) return;
            _settlementRecorded = true;

            List<string> newAch = new List<string>();
            bool unlockedOutfit = false;
            int cherryReward = 0;

            if (_session != null && _session.Activities != null && _session.Save != null)
            {
                cherryReward = _session.Activities.GrantBadmintonRewards(
                    _session.Save, Sim.PlayerWon, Sim.PlayerScore, Sim.AiScore,
                    (int)Sim.Difficulty, Sim.Smashes, Sim.PerfectHits,
                    out newAch, out unlockedOutfit);
            }

            if (_session != null && _session.Audio != null)
            {
                _session.Audio.PlaySfx(Sim.PlayerWon ? "sfx_crowd_cheer" : "sfx_whistle_point", 0.95f);
                if (Sim.PlayerWon) _session.Audio.PlaySfx("sfx_new_record", 0.75f);
            }

            if (Sim.PlayerWon && Vfx != null && Player != null)
            {
                Vfx.SpawnVictoryBurst(Player.transform.position);
            }

            if (_session != null && _session.CampusActivities != null && _session.CampusActivities.HasReturnToWalk)
            {
                string toast = Sim.PlayerWon
                    ? string.Format("★ 羽毛球胜出（{0}:{1}）！获得 +{2} 车厘子", Sim.PlayerScore, Sim.AiScore, cherryReward)
                    : string.Format("羽毛球活动结束（{0}:{1}），已返回校园活动区", Sim.PlayerScore, Sim.AiScore);
                _session.CampusActivities.SetReturnToast(toast, false);
            }

            if (UI != null)
            {
                UI.ShowMatchResult(Sim, cherryReward, newAch, unlockedOutfit);
            }
        }

        private void UpdateRivalAiVisuals(float dt)
        {
            if (AiTransform == null || _aiAnim == null) return;
            var ai = Sim.Ai;
            AiTransform.position = new Vector3(ai.X, 0f, ai.Z);

            // Rival faces south (-Z, 180 deg) with subtle lean toward shuttle
            float desiredYaw = 180f;
            if (Sim.Shuttle != null && Sim.Shuttle.Active)
            {
                float sdx = Sim.Shuttle.X - ai.X;
                float sdz = Sim.Shuttle.Z - ai.Z;
                if (sdz < -0.2f)
                {
                    float offset = Mathf.Clamp(Mathf.Atan2(sdx, -sdz) * Mathf.Rad2Deg * 0.42f, -26f, 26f);
                    desiredYaw = 180f - offset;
                }
            }
            _aiYaw = Mathf.MoveTowardsAngle(_aiYaw, desiredYaw, 340f * dt);
            AiTransform.rotation = Quaternion.Euler(0f, _aiYaw, 0f);

            float spd = Mathf.Sqrt(ai.Vx * ai.Vx + ai.Vz * ai.Vz);
            bool celebrate = Sim.State == BadmintonMatchState.MatchOver && !Sim.PlayerWon;

            if (ai.SwingAnimTimer > 0f)
            {
                _aiAnimState = MapAiSwingAnim(ai.LastSwingShot, ai.LastSwingBackhand);
                _aiRecoverTimer = 0.22f;
            }
            else if (_aiRecoverTimer > 0f && spd < 3.0f)
            {
                _aiRecoverTimer -= dt;
                _aiAnimState = BadmintonAnimState.Recover;
            }
            else if (spd > 0.45f)
            {
                // Relative to AI facing -Z: -Z is forward, +Z is back, +X is left, -X is right
                if (Mathf.Abs(ai.Vz) >= Mathf.Abs(ai.Vx))
                    _aiAnimState = ai.Vz <= 0f ? BadmintonAnimState.MoveFwd : BadmintonAnimState.MoveBack;
                else
                    _aiAnimState = ai.Vx > 0f ? BadmintonAnimState.MoveLeft : BadmintonAnimState.MoveRight;
            }
            else
            {
                _aiAnimState = BadmintonAnimState.Idle;
            }

            float lean = Mathf.Clamp(ai.Vx * 1.4f, -9f, 9f);
            float ratio = Mathf.Clamp01(spd / Mathf.Max(0.1f, ai.MaxSpeed));
            _aiAnim.UpdateBadmintonVisuals(_aiAnimState, ratio, lean, dt, celebrate);
        }

        private static BadmintonAnimState MapAiSwingAnim(ShotKind shot, bool backhand)
        {
            switch (shot)
            {
                case ShotKind.Serve: return BadmintonAnimState.Serve;
                case ShotKind.Smash: return BadmintonAnimState.Smash;
                case ShotKind.NetKill: return BadmintonAnimState.NetKill;
                case ShotKind.Drop: return BadmintonAnimState.Drop;
                case ShotKind.Clear: return BadmintonAnimState.Clear;
                case ShotKind.Lift: return BadmintonAnimState.Lift;
                default: return backhand ? BadmintonAnimState.Backhand : BadmintonAnimState.Forehand;
            }
        }

        private void SyncShuttleVisuals(float dt, bool snap)
        {
            if (ShuttleTransform == null || Sim == null || Sim.Shuttle == null) return;
            var s = Sim.Shuttle;
            Vector3 pos = new Vector3(s.X, s.Y, s.Z);
            ShuttleTransform.position = pos;

            Vector3 vel = new Vector3(s.Vx, s.Vy, s.Vz);
            if (vel.sqrMagnitude > 0.25f)
            {
                // Cork at -Y points along +velocity; feather skirt at +Y trails behind along -velocity!
                Quaternion targetRot = Quaternion.FromToRotation(Vector3.up, -vel.normalized);
                ShuttleTransform.rotation = snap ? targetRot : Quaternion.Slerp(ShuttleTransform.rotation, targetRot, Mathf.Clamp01(dt * 26f));
            }
            else if (s.Landed)
            {
                ShuttleTransform.rotation = Quaternion.Euler(78f, 35f, 0f);
            }
            else
            {
                ShuttleTransform.rotation = Quaternion.Euler(24f, Sim.ServerIsPlayer ? 0f : 180f, 0f);
            }

            if (_shuttleTrail != null)
            {
                _shuttleTrail.emitting = s.Active && vel.sqrMagnitude > 2.0f;
            }
        }

        private void ApplyTrailStyle(ShotKind shot)
        {
            if (_shuttleTrail == null) return;
            Color head;
            Color tail;
            float width;

            if (shot == ShotKind.Smash || shot == ShotKind.NetKill)
            {
                head = new Color(1.0f, 0.56f, 0.08f, 0.98f);
                tail = new Color(1.0f, 0.16f, 0.02f, 0.0f);
                width = 0.165f;
                _shuttleTrail.time = 0.28f;
            }
            else if (shot == ShotKind.Drop)
            {
                head = new Color(0.20f, 0.96f, 0.58f, 0.92f);
                tail = new Color(0.06f, 0.72f, 0.36f, 0.0f);
                width = 0.095f;
                _shuttleTrail.time = 0.22f;
            }
            else
            {
                head = new Color(0.20f, 0.88f, 1.0f, 0.95f);
                tail = new Color(0.05f, 0.44f, 1.0f, 0.0f);
                width = 0.11f;
                _shuttleTrail.time = 0.24f;
            }

            _shuttleTrail.startWidth = width;
            _shuttleTrail.endWidth = 0.01f;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(head, 0f), new GradientColorKey(tail, 1f) },
                new[] { new GradientAlphaKey(head.a, 0f), new GradientAlphaKey(0f, 1f) });
            _shuttleTrail.colorGradient = grad;
            if (_trailMat != null)
            {
                _trailMat.SetColor("_BaseColor", head);
                _trailMat.color = head;
            }
        }

        private void UpdateLandingReticle(float dt)
        {
            if (LandingReticleTransform == null || Sim == null) return;
            bool show = Sim.State == BadmintonMatchState.Rally && Sim.Shuttle.Active;
            if (!show)
            {
                LandingReticleTransform.gameObject.SetActive(false);
                return;
            }

            _reticlePredTimer -= dt;
            if (_reticlePredTimer <= 0f || !_cachedReticlePred.Valid)
            {
                _cachedReticlePred = BadmintonPhysics.PredictLanding(Sim.Shuttle, 3.8f);
                _reticlePredTimer = 0.06f;
            }

            if (!_cachedReticlePred.Valid || _cachedReticlePred.WillHitNet)
            {
                LandingReticleTransform.gameObject.SetActive(false);
                return;
            }

            LandingReticleTransform.gameObject.SetActive(true);
            LandingReticleTransform.position = new Vector3(_cachedReticlePred.LandX, 0.032f, _cachedReticlePred.LandZ);

            float pulse = 0.92f + 0.14f * Mathf.Sin(Time.time * 8.5f);
            float urgency = Mathf.Clamp01(1f - _cachedReticlePred.TimeToLand / 1.4f);
            LandingReticleTransform.localScale = Vector3.one * Mathf.Lerp(1.18f, 0.78f, urgency) * pulse;
            if (_reticleInnerTr != null)
                _reticleInnerTr.localRotation = Quaternion.Euler(0f, -Time.time * 160f, 0f);

            Color ringCol;
            if (!_cachedReticlePred.InBounds)
                ringCol = new Color(1.65f, 0.30f, 0.28f, 0.92f);
            else if (_cachedReticlePred.LandZ < 0f)
                ringCol = new Color(1.55f, 1.25f, 0.22f, 0.95f); // Bright gold reticle on player's side!
            else
                ringCol = new Color(0.28f, 1.45f, 0.85f, 0.85f); // Crisp emerald on opponent's side

            if (_reticleOuterMat != null)
            {
                _reticleOuterMat.SetColor("_BaseColor", ringCol);
                _reticleOuterMat.color = ringCol;
            }
        }

        private void UpdateBroadcastCamera(float dt)
        {
            if (_cam == null || Sim == null) return;
            float sx = Sim.Shuttle != null ? Sim.Shuttle.X : 0f;
            float px = Player != null ? Player.transform.position.x : 0f;

            Vector3 desiredPos = new Vector3(
                Mathf.Clamp(sx * 0.16f + px * 0.20f, -1.65f, 1.65f),
                _camBasePos.y,
                _camBasePos.z);

            Vector3 shakeOffset = Vector3.zero;
            if (_shakeTime > 0f)
            {
                _shakeTime -= dt;
                bool shakeAllowed = _session == null || _session.Save == null || _session.Save.Data.Settings.CameraShakeEnabled;
                if (shakeAllowed && _shakeTime > 0f)
                {
                    float decay = Mathf.Clamp01(_shakeTime / 0.22f);
                    shakeOffset = new Vector3(
                        Mathf.Sin(Time.time * 68f) * _shakeAmp * decay,
                        Mathf.Cos(Time.time * 54f) * _shakeAmp * 0.7f * decay,
                        0f);
                }
            }

            _cam.transform.position = Vector3.Lerp(_cam.transform.position, desiredPos, Mathf.Clamp01(dt * 6.5f)) + shakeOffset;

            Vector3 lookTarget = new Vector3(
                Mathf.Clamp(sx * 0.25f, -1.6f, 1.6f),
                1.35f,
                0.8f);
            Quaternion targetRot = Quaternion.LookRotation(lookTarget - _cam.transform.position, Vector3.up);
            _cam.transform.rotation = Quaternion.Slerp(_cam.transform.rotation, targetRot, Mathf.Clamp01(dt * 8.0f));
        }

        private void TriggerCameraShake(float amplitude, float duration)
        {
            _shakeAmp = Mathf.Max(_shakeAmp, amplitude);
            _shakeTime = Mathf.Max(_shakeTime, duration);
        }

        // ---------------- Public API for UI, PlayMode Tests & ArtReview ----------------

        public ShotResult TriggerServeOrHit(ShotKind kind = ShotKind.Normal, float? aimX = null, float? aimZ = null, float powerCharge = 0.7f)
        {
            if (Player == null) return new ShotResult();
            return Player.ExecuteShot(kind, aimX, aimZ, powerCharge);
        }

        public void TogglePause()
        {
            if (Sim != null && Sim.State == BadmintonMatchState.MatchOver) return;
            if (IsPaused) ResumeMatch();
            else
            {
                IsPaused = true;
                if (_session != null && _session.Activities != null)
                    _session.Activities.SetPaused(true, _session.Audio);
                else
                    Time.timeScale = 0f;
                if (UI != null) UI.SetPauseOpen(true, Sim != null ? Sim.Difficulty : BadmintonDifficulty.Normal);
            }
        }

        public void ResumeMatch()
        {
            IsPaused = false;
            if (_session != null && _session.Activities != null)
                _session.Activities.SetPaused(false, _session.Audio);
            else
                Time.timeScale = 1f;
            if (UI != null) UI.SetPauseOpen(false, Sim != null ? Sim.Difficulty : BadmintonDifficulty.Normal);
        }

        public void SetDifficulty(BadmintonDifficulty difficulty)
        {
            if (_session != null && _session.Activities != null)
                _session.Activities.SelectedBadmintonDifficulty = (int)difficulty;
            RestartMatch(difficulty);
        }

        public void RestartMatch()
        {
            BadmintonDifficulty cur = Sim != null ? Sim.Difficulty : BadmintonDifficulty.Normal;
            RestartMatch(cur);
        }

        public void RestartMatch(BadmintonDifficulty difficulty)
        {
            ResumeMatch();
            _settlementRecorded = false;
            if (Sim != null)
            {
                Sim.StartMatch(difficulty, targetPoints, System.Environment.TickCount & 0x7FFFFFFF);
                _prevState = Sim.State;
            }
            if (Player != null) Player.SyncFromSim();
            if (_shuttleTrail != null) _shuttleTrail.Clear();
            _cachedReticlePred = new LandingPrediction();
            SyncShuttleVisuals(0.016f, true);
            if (UI != null)
            {
                UI.HideMatchResult();
                UI.RefreshDifficultyHighlights(difficulty);
                UI.ShowCallout(BadmintonMatchSim.DifficultyLabel(difficulty) + " · 比赛开始!", new Color(0.08f, 0.44f, 0.56f, 0.94f), 1.4f);
            }
            if (_session != null && _session.Audio != null) _session.Audio.PlaySfx("sfx_ui_start", 0.85f);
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
            if (_session != null) _session.LoadMainMenu();
        }

        // ---------------- Graceful Procedural Fallbacks (only used if ArtBake prefabs are absent) ----------------

        private static void BuildFallbackCourtFloor(Transform parent)
        {
            var root = new GameObject("Badm_CourtFloor");
            root.transform.SetParent(parent, false);
            var woodMat = ProceduralMeshUtil.GetMaterial("BadmWoodFloor", new Color(0.76f, 0.58f, 0.38f), 0.45f);
            var matGreen = ProceduralMeshUtil.GetMaterial("BadmCourtGreen", new Color(0.11f, 0.48f, 0.34f), 0.38f);
            var lineWhite = ProceduralMeshUtil.GetMaterial("BadmCourtLine", new Color(0.96f, 0.98f, 1.0f), 0.25f);

            ProceduralMeshUtil.CreatePart(root.transform, "ArenaFloor",
                ProceduralMeshUtil.CreateBoxMesh("ArenaFloorMesh", new Vector3(18f, 0.2f, 24f)),
                woodMat, new Vector3(0f, -0.105f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(root.transform, "CourtMat",
                ProceduralMeshUtil.CreateBoxMesh("CourtMatMesh", new Vector3(7.4f, 0.02f, 14.8f)),
                matGreen, new Vector3(0f, -0.008f, 0f), Vector3.zero);

            float lw = 0.045f;
            // Outer doubles sidelines & baselines + singles sidelines & short service lines
            CreateCourtLine(root.transform, lineWhite, 0f, BadmintonCourt.HalfLength, BadmintonCourt.DoublesHalfWidth * 2f, lw);
            CreateCourtLine(root.transform, lineWhite, 0f, -BadmintonCourt.HalfLength, BadmintonCourt.DoublesHalfWidth * 2f, lw);
            CreateCourtLine(root.transform, lineWhite, -BadmintonCourt.DoublesHalfWidth, 0f, lw, BadmintonCourt.HalfLength * 2f);
            CreateCourtLine(root.transform, lineWhite, BadmintonCourt.DoublesHalfWidth, 0f, lw, BadmintonCourt.HalfLength * 2f);
            CreateCourtLine(root.transform, lineWhite, -BadmintonCourt.SinglesHalfWidth, 0f, lw, BadmintonCourt.HalfLength * 2f);
            CreateCourtLine(root.transform, lineWhite, BadmintonCourt.SinglesHalfWidth, 0f, lw, BadmintonCourt.HalfLength * 2f);
            CreateCourtLine(root.transform, lineWhite, 0f, BadmintonCourt.ShortServiceZ, BadmintonCourt.DoublesHalfWidth * 2f, lw);
            CreateCourtLine(root.transform, lineWhite, 0f, -BadmintonCourt.ShortServiceZ, BadmintonCourt.DoublesHalfWidth * 2f, lw);
            CreateCourtLine(root.transform, lineWhite, 0f, 4.34f, lw, 4.72f);
            CreateCourtLine(root.transform, lineWhite, 0f, -4.34f, lw, 4.72f);
        }

        private static void CreateCourtLine(Transform parent, Material mat, float cx, float cz, float sx, float sz)
        {
            ProceduralMeshUtil.CreatePart(parent, "Line",
                ProceduralMeshUtil.CreateBoxMesh("CourtLine", new Vector3(sx, 0.008f, sz)),
                mat, new Vector3(cx, 0.005f, cz), Vector3.zero);
        }

        private static void BuildFallbackNetAssembly(Transform parent)
        {
            var root = new GameObject("Badm_NetAssembly");
            root.transform.SetParent(parent, false);
            var postMat = ProceduralMeshUtil.GetMaterial("BadmNetPost", new Color(0.18f, 0.24f, 0.30f), 0.55f, 0.4f);
            var tapeMat = ProceduralMeshUtil.GetMaterial("BadmNetTape", new Color(0.97f, 0.98f, 1.0f), 0.25f);
            var meshMat = ProceduralMeshUtil.GetMaterial("BadmNetMesh", new Color(0.12f, 0.16f, 0.20f, 0.65f), 0.1f, 0f, true);

            ProceduralMeshUtil.CreatePart(root.transform, "PostL",
                ProceduralMeshUtil.CreateCylinderMesh("PostMesh", 0.03f, 0.03f, BadmintonCourt.NetPostHeight, 10),
                postMat, new Vector3(-BadmintonCourt.DoublesHalfWidth - 0.05f, BadmintonCourt.NetPostHeight * 0.5f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(root.transform, "PostR",
                ProceduralMeshUtil.CreateCylinderMesh("PostMesh", 0.03f, 0.03f, BadmintonCourt.NetPostHeight, 10),
                postMat, new Vector3(BadmintonCourt.DoublesHalfWidth + 0.05f, BadmintonCourt.NetPostHeight * 0.5f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(root.transform, "NetTape",
                ProceduralMeshUtil.CreateBoxMesh("TapeMesh", new Vector3(BadmintonCourt.DoublesHalfWidth * 2f + 0.1f, 0.075f, 0.03f)),
                tapeMat, new Vector3(0f, BadmintonCourt.NetCenterHeight, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(root.transform, "NetBody",
                ProceduralMeshUtil.CreateBoxMesh("NetBodyMesh", new Vector3(BadmintonCourt.DoublesHalfWidth * 2f, 0.72f, 0.015f)),
                meshMat, new Vector3(0f, BadmintonCourt.NetCenterHeight - 0.38f, 0f), Vector3.zero);
        }

        private static void BuildFallbackStadiumHall(Transform parent)
        {
            var root = new GameObject("Badm_StadiumHall");
            root.transform.SetParent(parent, false);
            var wallMat = ProceduralMeshUtil.GetMaterial("BadmWall", new Color(0.14f, 0.26f, 0.38f), 0.25f);
            var bannerMat = ProceduralMeshUtil.GetMaterial("BadmBanner", new Color(0.08f, 0.54f, 0.76f), 0.3f);

            ProceduralMeshUtil.CreatePart(root.transform, "NorthWall",
                ProceduralMeshUtil.CreateBoxMesh("WallN", new Vector3(22f, 10f, 0.5f)),
                wallMat, new Vector3(0f, 5f, 12.2f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(root.transform, "WestWall",
                ProceduralMeshUtil.CreateBoxMesh("WallW", new Vector3(0.5f, 10f, 26f)),
                wallMat, new Vector3(-9.5f, 5f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(root.transform, "EastWall",
                ProceduralMeshUtil.CreateBoxMesh("WallE", new Vector3(0.5f, 10f, 26f)),
                wallMat, new Vector3(9.5f, 5f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(root.transform, "ScoreboardBanner",
                ProceduralMeshUtil.CreateBoxMesh("BannerN", new Vector3(11f, 1.4f, 0.2f)),
                bannerMat, new Vector3(0f, 3.6f, 11.8f), Vector3.zero);
        }

        private static GameObject BuildFallbackShuttlecock()
        {
            var root = new GameObject("Badm_Shuttlecock");
            var corkMat = ProceduralMeshUtil.GetMaterial("ShuttleCork", new Color(0.96f, 0.86f, 0.62f), 0.35f);
            var featherMat = ProceduralMeshUtil.GetMaterial("ShuttleFeather", new Color(0.98f, 0.99f, 1.0f), 0.20f, 0f, false, new Color(0.20f, 0.22f, 0.26f));

            ProceduralMeshUtil.CreatePart(root.transform, "Cork",
                ProceduralMeshUtil.CreateFacetedSphere("CorkMesh", new Vector3(0.036f, 0.036f, 0.036f), 10, 6),
                corkMat, Vector3.zero, Vector3.zero);
            ProceduralMeshUtil.CreatePart(root.transform, "Skirt",
                ProceduralMeshUtil.CreateCylinderMesh("SkirtMesh", 0.028f, 0.078f, 0.13f, 12),
                featherMat, new Vector3(0f, 0.08f, 0f), Vector3.zero);
            return root;
        }

        private static Material MakeAdditiveMat(Shader shader, Color col)
        {
            var m = new Material(shader);
            m.SetColor("_BaseColor", col);
            m.color = col;
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 1f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3090;
            return m;
        }

        private static Mesh CreateRingMesh(string name, float rInner, float rOuter, int segs)
        {
            var verts = new Vector3[segs * 2];
            var tris = new int[segs * 6];
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                verts[i * 2] = new Vector3(c * rInner, 0f, s * rInner);
                verts[i * 2 + 1] = new Vector3(c * rOuter, 0f, s * rOuter);
                int ni = (i + 1) % segs;
                int t = i * 6;
                tris[t] = i * 2; tris[t + 1] = i * 2 + 1; tris[t + 2] = ni * 2 + 1;
                tris[t + 3] = i * 2; tris[t + 4] = ni * 2 + 1; tris[t + 5] = ni * 2;
            }
            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            return mesh;
        }

        private void OnDestroy()
        {
            if (_trailMat != null) Destroy(_trailMat);
            if (_reticleOuterMat != null) Destroy(_reticleOuterMat);
            if (_reticleInnerMat != null) Destroy(_reticleInnerMat);
            if (LandingReticleTransform != null) Destroy(LandingReticleTransform.gameObject);
            if (ShuttleTransform != null) Destroy(ShuttleTransform.gameObject);
        }
    }
}
