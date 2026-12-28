// Toto 快跑 V2.4 - PoliceActivityController: 83_PolicePatrolActivity scene coordinator (Fictional Tactical Training Precinct, Officer Toto, Stun-Blaster action, AI pursuit, Arrest & Return-to-Walk).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class PoliceActivityController : MonoBehaviour
    {
        private sealed class ActiveBolt
        {
            public GameObject Go;
            public Transform Tr;
            public Vector3 Vel;
            public bool IsPlayerBolt;
            public float Life;
        }

        private sealed class WaypointMarkerVisual
        {
            public PatrolWaypoint Waypoint;
            public GameObject Root;
            public Transform RingTr;
            public Transform BeaconTr;
            public Material RingMat;
            public Material BeaconMat;
        }

        private sealed class EvidenceMarkerVisual
        {
            public EvidenceClue Clue;
            public GameObject Root;
            public Transform PropTr;
            public Transform RingTr;
        }

        public const float WalkSpeed = 6.2f;
        public const float SprintSpeed = 10.6f;
        public const float BlasterCooldown = 0.28f;
        public const float PlayerBoltSpeed = 44.0f;
        public const float SuspectBoltSpeed = 14.5f;
        public const float PlayerBoltResolveDamage = 28.0f;
        public const float SuspectBoltHpDamage = 14.0f;

        public PoliceMissionManager Missions { get; private set; }
        public List<SuspectNPCController> Suspects { get; private set; }
        public List<SuspectNPCController> Civilians { get; private set; }
        public ArrestInteraction Arrest { get; private set; }
        public PoliceHUD HUD { get; private set; }
        public TotoCareerSystem Career { get; private set; }
        public Transform PlayerTransform { get { return _playerRoot != null ? _playerRoot.transform : null; } }
        public bool IsPaused { get; private set; }

        private GameSession _session;
        private Camera _cam;
        private TotoVfxSystem _vfx;
        private GameObject _playerRoot;
        private TotoRigRefs _playerRig;
        private GameObject _missionDynamicRoot;
        private GameObject _hqReturnBeacon;
        private Transform _hqSirenL;
        private Transform _hqSirenR;

        // Tactical 3rd-person camera & feel
        private float _camYaw;
        private float _camPitch = 14f;
        private Vector3 _camSmoothPos;
        private bool _camInitialized;
        private float _hitStopTimer;
        private float _shakeTimer;
        private float _shakeDuration;
        private float _shakeIntensity;
        private float _recoilKick;

        // Player state
        private Vector3 _playerVel;
        private float _blasterCooldownTimer;
        private PoliceAnimState _actionAnimOverride = PoliceAnimState.PatrolIdle;
        private float _actionAnimTimer;
        private float _footstepAccum;
        private bool _footstepAlt;
        private bool _settlementHandled;
        private float _clock;

        // Dynamic mission props & projectiles
        private readonly List<WaypointMarkerVisual> _waypointMarkers = new List<WaypointMarkerVisual>(8);
        private readonly List<EvidenceMarkerVisual> _evidenceMarkers = new List<EvidenceMarkerVisual>(8);
        private readonly List<ActiveBolt> _bolts = new List<ActiveBolt>(24);
        private readonly List<Mesh> _ownedMeshes = new List<Mesh>(16);
        private readonly List<Material> _ownedMats = new List<Material>(24);

        private Mesh _playerBoltMesh;
        private Material _playerBoltMat;
        private Mesh _suspectBoltMesh;
        private Material _suspectBoltMat;

        private void Awake()
        {
            Suspects = new List<SuspectNPCController>(4);
            Civilians = new List<SuspectNPCController>(4);
        }

        private void Start()
        {
            _session = GameSession.EnsureExists();

            // 1. Setup Main Camera + Bright Cartoon Daylight
            _cam = Camera.main;
            if (_cam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                _cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            CampusLight.Day(_cam);
            _cam.fieldOfView = 56f;

            // 2. VFX System & Shared Projectile Assets
            _vfx = TotoVfxSystem.Create("PoliceVfx");
            BuildProjectileAssets();

            // 3. Build Fictional Police Tactical Training Precinct
            BuildTrainingPrecinctWorld();

            // 4. Spawn Toto & Bind TotoCareerSystem (PoliceOfficer Uniform + Cap + Badge Belt + Tactical Blaster!)
            SpawnOfficerToto();

            // 5. Core Mission Sim + ArrestInteraction + Tactical HUD
            Missions = new PoliceMissionManager();
            Arrest = gameObject.GetComponent<ArrestInteraction>() ?? gameObject.AddComponent<ArrestInteraction>();

            bool hasReturnWalk = _session.CampusActivities != null && _session.CampusActivities.HasReturnToWalk;
            var hudGo = new GameObject("PoliceHUDRoot");
            HUD = hudGo.AddComponent<PoliceHUD>();
            HUD.Initialize(
                TogglePause,
                ResumePatrol,
                RestartMission,
                SwitchMission,
                StartNextMission,
                ReturnToCampusWalk,
                ReturnToMenu,
                hasReturnWalk);

            // 6. Launch Selected Mission (default Full Police Drill F, or whichever A..F user chose!)
            int initialIdx = _session.CampusActivities != null ? _session.CampusActivities.SelectedPoliceMissionIndex : 5;
            SwitchMission(initialIdx);
        }

        public void SwitchMission(int idx)
        {
            int clamped = Mathf.Clamp(idx, 0, PoliceMissionManager.AllMissions.Length - 1);
            if (_session != null && _session.CampusActivities != null)
                _session.CampusActivities.SelectedPoliceMissionIndex = clamped;

            IsPaused = false;
            _settlementHandled = false;
            _hitStopTimer = 0f;
            _shakeTimer = 0f;
            _recoilKick = 0f;
            _blasterCooldownTimer = 0f;
            _actionAnimTimer = 0f;
            _actionAnimOverride = PoliceAnimState.PatrolIdle;
            _playerVel = Vector3.zero;
            Time.timeScale = 1f;

            string originMap = (_session != null && _session.CampusActivities != null)
                ? _session.CampusActivities.OriginMapId
                : "GuangdongPoliceCollege_Jiahe";

            Missions.StartMission(clamped, originMap);

            // Position Toto right in front of Police Training Center HQ facing +Z down Central Avenue
            if (_playerRoot != null)
            {
                _playerRoot.transform.position = new Vector3(0f, 0f, -43.5f);
                _playerRoot.transform.rotation = Quaternion.identity;
            }
            if (Career != null)
            {
                Career.SwitchCareer(CareerRole.PoliceOfficer, true);
            }

            _camYaw = 0f;
            _camPitch = 14f;
            _camInitialized = false;

            RebuildMissionEntities();
            UpdateTacticalCamera(0.016f);

            if (HUD != null)
            {
                HUD.ShowActive(clamped);
                HUD.ShowToast(
                    string.Format("★ {0}：{1}", Missions.Descriptor.Title, Missions.Descriptor.Subtitle),
                    new Color(1.0f, 0.90f, 0.34f), 3.2f);
            }

            if (_session != null && _session.Audio != null)
            {
                _session.Audio.SetBgmPaused(false);
                _session.Audio.PlayBgm("bgm_police_loop");
                _session.Audio.PlaySfx("sfx_police_siren", 0.55f);
            }
        }

        public void RestartMission()
        {
            SwitchMission((int)Missions.ActiveKind);
        }

        public void StartNextMission()
        {
            int next = ((int)Missions.ActiveKind + 1) % PoliceMissionManager.AllMissions.Length;
            SwitchMission(next);
        }

        public void TogglePause()
        {
            if (Missions == null || Missions.IsFinished) return;
            if (IsPaused) ResumePatrol();
            else
            {
                IsPaused = true;
                Time.timeScale = 0f;
                if (_session != null && _session.Audio != null) _session.Audio.SetBgmPaused(true);
                if (HUD != null) HUD.ShowPaused((int)Missions.ActiveKind);
            }
        }

        public void ResumePatrol()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            if (_session != null && _session.Audio != null) _session.Audio.SetBgmPaused(false);
            if (HUD != null) HUD.ShowActive((int)Missions.ActiveKind);
        }

        public void ReturnToCampusWalk()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            if (Career != null) Career.RestoreCampusDefault();
            if (_session != null && _session.CampusActivities != null && _session.CampusActivities.ReturnToCampusWalk(_session.Audio))
                return;
            ReturnToMenu();
        }

        public void ReturnToMenu()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            if (Career != null) Career.RestoreCampusDefault();
            if (_session != null)
            {
                if (_session.Audio != null) _session.Audio.SetBgmPaused(false);
                _session.LoadMainMenu();
            }
        }

        /// <summary>Fires Toto's stylized cartoon Tactical Stun-Blaster with muzzle flash, tracer bolt & soft forward-cone target assist.</summary>
        public bool FireTacticalBlaster()
        {
            if (IsPaused || Missions == null || !Missions.IsActive || _playerRoot == null) return false;
            if (_blasterCooldownTimer > 0f) return false;

            _blasterCooldownTimer = BlasterCooldown;
            _actionAnimOverride = PoliceAnimState.AimFire;
            _actionAnimTimer = 0.28f;
            _recoilKick = 0.22f;

            Vector3 muzzlePos = GetPlayerMuzzlePosition();
            Vector3 aimDir = ComputeBlasterAimDirection(muzzlePos);

            // Snap Toto smoothly toward firing direction
            Vector3 flatAim = new Vector3(aimDir.x, 0f, aimDir.z);
            if (flatAim.sqrMagnitude > 0.001f)
                _playerRoot.transform.rotation = Quaternion.LookRotation(flatAim.normalized, Vector3.up);

            SpawnBolt(muzzlePos, aimDir * PlayerBoltSpeed, true);

            if (_vfx != null)
            {
                _vfx.SpawnHitSparks(muzzlePos, new Color(0.32f, 1.55f, 1.95f, 1f), 6, 5.2f, 0.16f);
                _vfx.SpawnShockwave(muzzlePos, new Color(0.42f, 1.65f, 1.95f, 0.9f), 0.12f, 0.65f, 0.14f,
                    Quaternion.LookRotation(aimDir) * Quaternion.Euler(90f, 0f, 0f));
            }
            PlaySfx("sfx_police_blaster", 0.88f);
            TriggerShake(0.06f, 0.045f);
            return true;
        }

        /// <summary>Executes [F] interaction via ArrestInteraction (Clues, Arrest, Zero-False-Arrest Protection, HQ Report).</summary>
        public ArrestResult TriggerInteract()
        {
            if (IsPaused || Missions == null || Arrest == null || _playerRoot == null)
                return new ArrestResult { Outcome = ArrestOutcome.None, Message = "" };

            ArrestResult res = Arrest.TryInteract(_playerRoot.transform.position, Missions, Suspects, Civilians);
            switch (res.Outcome)
            {
                case ArrestOutcome.EvidenceCollected:
                    _actionAnimOverride = PoliceAnimState.Investigate;
                    _actionAnimTimer = 0.68f;
                    PlaySfx("sfx_police_clue", 0.95f);
                    if (_vfx != null && res.CollectedClue != null)
                    {
                        Vector3 p = new Vector3(res.CollectedClue.X, 0.9f, res.CollectedClue.Z);
                        _vfx.SpawnHitSparks(p, new Color(1.75f, 1.42f, 0.25f, 1f), 14, 6.5f, 0.36f);
                        _vfx.SpawnShockwave(new Vector3(p.x, 0.12f, p.z), new Color(1.6f, 1.35f, 0.28f, 0.95f), 0.4f, 3.2f, 0.34f);
                    }
                    RefreshEvidenceVisuals();
                    if (res.NewlyIdentifiedSuspect)
                    {
                        PlaySfx("sfx_police_siren", 0.85f);
                        if (HUD != null)
                            HUD.ShowToast("★ 线索锁定！已确认虚构演练目标身份，立即追缉压制！", new Color(0.42f, 1.0f, 0.72f), 3.2f, new Color(0.08f, 0.28f, 0.20f, 0.95f));
                    }
                    else if (HUD != null)
                    {
                        HUD.ShowToast(res.Message, new Color(1.0f, 0.92f, 0.38f), 2.8f);
                    }
                    break;

                case ArrestOutcome.Success:
                    _actionAnimOverride = PoliceAnimState.TackleArrest;
                    _actionAnimTimer = 0.88f;
                    PlaySfx("sfx_police_cuff", 1.0f);
                    TriggerHitStop(0.065f);
                    TriggerShake(0.20f, 0.16f);
                    if (_vfx != null && res.TargetNpc != null)
                    {
                        _vfx.SpawnHitSparks(res.TargetNpc.ChestPos, new Color(1.85f, 1.48f, 0.24f, 1f), 20, 8.2f, 0.42f);
                        _vfx.SpawnShockwave(res.TargetNpc.WorldPos + Vector3.up * 0.15f, new Color(0.28f, 1.52f, 1.95f, 1f), 0.4f, 4.4f, 0.40f);
                    }
                    if (HUD != null)
                    {
                        string msg = Missions.Stage == PoliceMissionStage.ReturnToHQ
                            ? "★ 战术逮捕成功！目标已戴上手铐，请返回警务训练中心 HQ 报到！"
                            : res.Message;
                        HUD.ShowToast(msg, new Color(0.45f, 1.0f, 0.72f), 3.4f, new Color(0.06f, 0.30f, 0.20f, 0.96f));
                    }
                    break;

                case ArrestOutcome.WrongCivilian:
                    PlaySfx("sfx_police_wrong", 1.0f);
                    TriggerShake(0.14f, 0.10f);
                    if (HUD != null)
                        HUD.ShowToast(res.Message, new Color(1.0f, 0.86f, 0.82f), 3.0f, new Color(0.58f, 0.12f, 0.12f, 0.96f));
                    break;

                case ArrestOutcome.NotYetIdentified:
                    PlaySfx("sfx_police_wrong", 0.78f);
                    if (HUD != null)
                        HUD.ShowToast(res.Message, new Color(1.0f, 0.88f, 0.42f), 2.8f, new Color(0.36f, 0.24f, 0.08f, 0.95f));
                    break;

                case ArrestOutcome.NeedStunFirst:
                    PlaySfx("sfx_ui_click", 0.85f);
                    if (HUD != null)
                        HUD.ShowToast(res.Message, new Color(1.0f, 0.82f, 0.34f), 2.6f, new Color(0.34f, 0.20f, 0.08f, 0.95f));
                    break;

                case ArrestOutcome.HqReported:
                    _actionAnimOverride = PoliceAnimState.Salute;
                    _actionAnimTimer = 0.95f;
                    if (HUD != null)
                        HUD.ShowToast(res.Message, new Color(0.45f, 1.0f, 0.72f), 3.0f);
                    break;
            }

            if (Missions.IsFinished && !_settlementHandled)
                HandleMissionFinished();

            return res;
        }

        private void Update()
        {
            if (Missions == null || _playerRoot == null) return;

            if (ReadKeyDown(KeyCode.Escape))
            {
                TogglePause();
                return;
            }

            if (IsPaused) return;

            float unscaledDt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            _clock += unscaledDt;
            AnimatePrecinctDecor(unscaledDt);

            if (_hitStopTimer > 0f)
            {
                _hitStopTimer -= unscaledDt;
                UpdateTacticalCamera(unscaledDt);
                return;
            }

            float dt = Mathf.Min(0.05f, Time.deltaTime);

            if (_blasterCooldownTimer > 0f) _blasterCooldownTimer = Mathf.Max(0f, _blasterCooldownTimer - dt);
            if (_actionAnimTimer > 0f)
            {
                _actionAnimTimer = Mathf.Max(0f, _actionAnimTimer - dt);
                if (_actionAnimTimer <= 0f) _actionAnimOverride = PoliceAnimState.PatrolIdle;
            }

            if (Missions.IsActive)
            {
                TickPlayerMovementAndInput(dt);
                TickMissionAndNpcs(dt);
                TickProjectiles(dt);
            }
            else
            {
                if (!_settlementHandled) HandleMissionFinished();
                if (Career != null && Career.CareerAnim != null)
                {
                    PoliceAnimState endPose = Missions.Stage == PoliceMissionStage.Completed
                        ? PoliceAnimState.Victory
                        : PoliceAnimState.PatrolIdle;
                    Career.CareerAnim.UpdatePolice(endPose, 0f, 0f, dt, false, false);
                }
            }

            UpdateTacticalCamera(dt);
            UpdateHudState(dt);
        }

        private void TickPlayerMovementAndInput(float dt)
        {
            // Camera look (RMB drag or Q/E keys)
            Vector2 look = ReadCameraOrbitInput();
            float sens = (_session != null && _session.Save != null) ? _session.Save.Data.Settings.MouseSensitivity : 1.0f;
            _camYaw += look.x * 0.24f * sens + ReadKeyboardYaw() * 105f * dt;
            _camPitch = Mathf.Clamp(_camPitch - look.y * 0.16f * sens, 4f, 38f);

            // Movement (WASD / Arrow keys relative to tactical camera)
            Vector2 moveAxis = ReadMoveAxes();
            if (moveAxis.sqrMagnitude > 1f) moveAxis.Normalize();
            bool moving = moveAxis.sqrMagnitude > 0.01f;
            bool wantSprint = moving && (ReadKeyHeld(KeyCode.LeftShift) || ReadKeyHeld(KeyCode.RightShift)) && Missions.PlayerStamina > 2f;

            Vector3 camFwd = Quaternion.Euler(0f, _camYaw, 0f) * Vector3.forward;
            Vector3 camRight = new Vector3(camFwd.z, 0f, -camFwd.x);
            Vector3 moveDir = (camFwd * moveAxis.y + camRight * moveAxis.x);
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

            float targetSpd = moving ? (wantSprint ? SprintSpeed : WalkSpeed) : 0f;
            Vector3 targetVel = moveDir * targetSpd;
            float rate = moving ? 26f : 30f;
            _playerVel = Vector3.MoveTowards(_playerVel, targetVel, rate * dt);

            Vector3 prevPos = _playerRoot.transform.position;
            Vector3 nextPos = prevPos + _playerVel * dt;
            if (PatrolRouteData.IsPointWalkable(nextPos.x, nextPos.z, 0.72f))
            {
                _playerRoot.transform.position = nextPos;
            }
            else
            {
                Vector3 tryX = new Vector3(nextPos.x, 0f, prevPos.z);
                Vector3 tryZ = new Vector3(prevPos.x, 0f, nextPos.z);
                if (PatrolRouteData.IsPointWalkable(tryX.x, tryX.z, 0.72f))
                    _playerRoot.transform.position = tryX;
                else if (PatrolRouteData.IsPointWalkable(tryZ.x, tryZ.z, 0.72f))
                    _playerRoot.transform.position = tryZ;
                else
                    _playerVel = Vector3.zero;
            }

            float curSpd = _playerVel.magnitude;
            if (curSpd > 0.25f && _actionAnimTimer <= 0f)
            {
                Quaternion targetRot = Quaternion.LookRotation(_playerVel.normalized, Vector3.up);
                _playerRoot.transform.rotation = Quaternion.Slerp(_playerRoot.transform.rotation, targetRot, 1f - Mathf.Exp(-14f * dt));
            }

            // Footstep audio cadence
            if (curSpd > 0.6f)
            {
                _footstepAccum += dt * (curSpd * 0.42f);
                if (_footstepAccum >= 1f)
                {
                    _footstepAccum -= 1f;
                    _footstepAlt = !_footstepAlt;
                    if (_session != null && _session.Audio != null) _session.Audio.PlayFootstep(_footstepAlt);
                }
            }

            // Fire Blaster: J key or Left Mouse Button (strictly ignored when clicking UI!)
            bool firePressed = ReadKeyDown(KeyCode.J) || (ReadLeftMouseDown() && !IsPointerOverUi());
            if (firePressed) FireTacticalBlaster();

            // Interact / Investigate / Arrest: F key
            if (ReadKeyDown(KeyCode.F)) TriggerInteract();

            // Drive Police Career Animation State smoothly on Toto's existing Animator
            if (Career != null && Career.CareerAnim != null)
            {
                float speedRatio = Mathf.Clamp01(curSpd / SprintSpeed);
                PoliceAnimState pose = _actionAnimTimer > 0f ? _actionAnimOverride : PoliceAnimState.PatrolIdle;
                Career.CareerAnim.UpdatePolice(pose, speedRatio, 0f, dt, curSpd > 0.25f, wantSprint);
            }
        }

        private void TickMissionAndNpcs(float dt)
        {
            Vector3 pPos = _playerRoot.transform.position;
            bool moving = _playerVel.sqrMagnitude > 0.09f;
            bool sprinting = moving && (ReadKeyHeld(KeyCode.LeftShift) || ReadKeyHeld(KeyCode.RightShift)) && Missions.PlayerStamina > 1f;

            bool stageChanged = Missions.Tick(dt, pPos.x, pPos.z, sprinting, moving, out PatrolWaypoint visitedWp);
            if (visitedWp != null)
            {
                PlaySfx("sfx_police_clue", 0.85f);
                if (_vfx != null)
                    _vfx.SpawnShockwave(new Vector3(visitedWp.X, 0.14f, visitedWp.Z), new Color(0.22f, 1.55f, 0.82f, 1f), 0.6f, 5.2f, 0.42f);
                if (HUD != null)
                {
                    string toast = Missions.Stage == PoliceMissionStage.ReturnToHQ
                        ? string.Format("★ 完成【{0}】巡查！全部哨点已打卡，请返回警务训练中心 HQ 报到！", visitedWp.Label)
                        : (Missions.Stage == PoliceMissionStage.Investigating
                            ? string.Format("★ 完成【{0}】巡查！现在进入勘察取证阶段，收集发光物证线索！", visitedWp.Label)
                            : string.Format("★ 已完成巡逻哨点：【{0}】({1}/{2})", visitedWp.Label, Missions.ActivePatrol.VisitedCount, Missions.ActivePatrol.TotalCount));
                    HUD.ShowToast(toast, new Color(0.45f, 1.0f, 0.76f), 2.8f);
                }
            }
            if (stageChanged && Missions.IsFinished && !_settlementHandled)
            {
                HandleMissionFinished();
                return;
            }

            // Tick all Suspect & Civilian NPCs
            bool identified = Missions.Evidence == null || Missions.Evidence.IsSuspectIdentified;
            for (int i = 0; i < Suspects.Count; i++)
            {
                if (Suspects[i] != null)
                    Suspects[i].TickNpc(dt, pPos, identified, Missions.IsActive);
            }
            for (int i = 0; i < Civilians.Count; i++)
            {
                if (Civilians[i] != null)
                    Civilians[i].TickNpc(dt, pPos, false, Missions.IsActive);
            }
        }

        private void TickProjectiles(float dt)
        {
            Vector3 playerChest = _playerRoot.transform.position + Vector3.up * 1.05f;

            for (int i = _bolts.Count - 1; i >= 0; i--)
            {
                ActiveBolt bolt = _bolts[i];
                bolt.Life -= dt;
                if (bolt.Life <= 0f || bolt.Go == null)
                {
                    if (bolt.IsPlayerBolt) Missions.RecordBlasterShot(false);
                    if (bolt.Go != null) Destroy(bolt.Go);
                    _bolts.RemoveAt(i);
                    continue;
                }

                bolt.Tr.position += bolt.Vel * dt;
                Vector3 pos = bolt.Tr.position;

                // Building / perimeter collision
                if (!PatrolRouteData.IsPointWalkable(pos.x, pos.z, 0.25f))
                {
                    if (_vfx != null) _vfx.SpawnHitSparks(pos, new Color(1.4f, 0.85f, 0.28f, 1f), 5, 4.5f, 0.18f);
                    if (bolt.IsPlayerBolt) Missions.RecordBlasterShot(false);
                    Destroy(bolt.Go);
                    _bolts.RemoveAt(i);
                    continue;
                }

                if (bolt.IsPlayerBolt)
                {
                    bool hitAny = false;
                    for (int s = 0; s < Suspects.Count; s++)
                    {
                        var susp = Suspects[s];
                        if (susp == null || susp.IsArrested) continue;
                        if (Vector3.Distance(pos, susp.ChestPos) <= 1.15f)
                        {
                            hitAny = true;
                            if (susp.ApplyBlasterHit(PlayerBoltResolveDamage, bolt.Vel.normalized))
                            {
                                Missions.RecordBlasterShot(true);
                                PlaySfx("sfx_police_hit", 0.95f);
                                if (HUD != null) HUD.ShowHitMarker();
                                if (_vfx != null)
                                {
                                    _vfx.SpawnHitSparks(pos, new Color(1.95f, 0.42f, 0.18f, 1f), 14, 7.6f, 0.28f);
                                    _vfx.SpawnShockwave(pos, new Color(1.95f, 0.72f, 0.20f, 0.95f), 0.2f, 1.65f, 0.22f);
                                }
                                TriggerShake(0.08f, 0.065f);
                                if (susp.IsSurrendering)
                                    OnSuspectSurrenderedCallback(susp);
                            }
                            else
                            {
                                Missions.RecordBlasterShot(false);
                            }
                            break;
                        }
                    }

                    if (hitAny)
                    {
                        Destroy(bolt.Go);
                        _bolts.RemoveAt(i);
                    }
                }
                else
                {
                    // Suspect return dart bolt -> dodgeable cartoon hit against Toto
                    if (Vector3.Distance(pos, playerChest) <= 0.88f)
                    {
                        Missions.ApplyPlayerDamage(SuspectBoltHpDamage);
                        PlaySfx("sfx_hit", 0.90f);
                        if (_vfx != null)
                            _vfx.SpawnHitSparks(playerChest, new Color(1.90f, 0.40f, 0.16f, 1f), 12, 6.8f, 0.26f);
                        if (HUD != null) HUD.TriggerDamageFlash();
                        TriggerShake(0.15f, 0.12f);

                        Destroy(bolt.Go);
                        _bolts.RemoveAt(i);

                        if (Missions.IsFinished && !_settlementHandled)
                            HandleMissionFinished();
                    }
                }
            }
        }

        private void OnSuspectFireBolt(SuspectNPCController suspect, Vector3 muzzlePos, Vector3 dir)
        {
            if (IsPaused || !Missions.IsActive) return;
            SpawnBolt(muzzlePos, dir * SuspectBoltSpeed, false);
            PlaySfx("sfx_police_blaster", 0.55f);
            if (_vfx != null)
                _vfx.SpawnHitSparks(muzzlePos, new Color(1.9f, 0.55f, 0.15f, 1f), 5, 4.2f, 0.16f);
        }

        private void OnSuspectAlerted(SuspectNPCController suspect)
        {
            PlaySfx("sfx_police_siren", 0.75f);
            if (HUD != null && suspect != null)
            {
                string warn = suspect.IsArmed
                    ? string.Format("⚠ 警报：【{0}】发现警官并开始持械逃窜！注意走位躲避弹丸并射击压制！", suspect.Profile.DisplayName)
                    : string.Format("⚠ 发现演练目标【{0}】！按 [J/左键] 战术压制发射阻止其逃窜！", suspect.Profile.DisplayName);
                HUD.ShowToast(warn, new Color(1.0f, 0.82f, 0.34f), 3.0f, new Color(0.42f, 0.16f, 0.08f, 0.95f));
            }
        }

        private void OnSuspectSurrenderedCallback(SuspectNPCController suspect)
        {
            Missions.OnSuspectSurrendered();
            PlaySfx("sfx_police_siren", 0.65f);
            if (_vfx != null && suspect != null)
                _vfx.SpawnShockwave(suspect.HeadPos, new Color(1.85f, 1.50f, 0.22f, 1f), 0.3f, 2.5f, 0.35f);
            if (HUD != null)
                HUD.ShowToast("★ 目标压制值耗尽已举手投降！靠近按 [F] 立即战术逮捕！", new Color(0.42f, 1.0f, 0.72f), 3.2f, new Color(0.06f, 0.32f, 0.20f, 0.96f));
        }

        private void HandleMissionFinished()
        {
            if (_settlementHandled) return;
            _settlementHandled = true;

            bool succeeded = Missions.Stage == PoliceMissionStage.Completed;
            if (succeeded)
            {
                PlaySfx("sfx_crowd_cheer", 0.92f);
                PlaySfx("sfx_badge", 0.95f);
                if (_vfx != null && _playerRoot != null)
                    _vfx.SpawnVictoryBurst(_playerRoot.transform.position);
            }
            else
            {
                PlaySfx("sfx_police_wrong", 0.92f);
            }

            List<string> newUnlocks = new List<string>();
            if (_session != null && _session.Save != null)
            {
                _session.Save.RecordPoliceMission(
                    Missions.Descriptor.MissionId,
                    succeeded,
                    Missions.SuccessfulArrests,
                    Missions.Score,
                    Missions.ZeroFalseArrests,
                    Missions.CherryReward,
                    newUnlocks);
            }

            if (_session != null && _session.CampusActivities != null)
            {
                string toast = succeeded
                    ? string.Format("★ 完成警务特训【{0}】（{1} 级）！车厘子 +{2}，已恢复校园默认外观", Missions.Descriptor.Title, Missions.Rank, Missions.CherryReward)
                    : "已从警务特训返回校园漫步，随时可再次挑战！";
                _session.CampusActivities.SetReturnToast(toast, false);
            }

            if (HUD != null)
                HUD.ShowSettlement(Missions, newUnlocks);
        }

        private void UpdateHudState(float dt)
        {
            if (HUD == null || Missions == null || _playerRoot == null) return;

            SuspectNPCController primarySuspect = null;
            for (int i = 0; i < Suspects.Count; i++)
            {
                if (Suspects[i] != null && !Suspects[i].IsArrested)
                {
                    primarySuspect = Suspects[i];
                    break;
                }
            }

            InteractPromptInfo prompt = Arrest != null
                ? Arrest.EvaluatePrompt(_playerRoot.transform.position, Missions, Suspects, Civilians)
                : null;

            Vector3 camFwd = _cam != null ? _cam.transform.forward : Vector3.forward;
            HUD.UpdateHud(Missions, _playerRoot.transform.position, camFwd, primarySuspect, prompt, _blasterCooldownTimer <= 0.01f, dt);
        }

        private void UpdateTacticalCamera(float dt)
        {
            if (_cam == null || _playerRoot == null) return;

            _recoilKick = Mathf.MoveTowards(_recoilKick, 0f, dt * 1.8f);
            Quaternion rot = Quaternion.Euler(_camPitch, _camYaw, 0f);

            // Crisp 3rd-person over-the-shoulder tactical framing
            Vector3 anchor = _playerRoot.transform.position + Vector3.up * 1.68f;
            Vector3 shoulder = rot * new Vector3(0.55f, 0.35f, -(4.95f + _recoilKick));
            Vector3 desiredPos = anchor + shoulder;
            if (desiredPos.y < 0.85f) desiredPos.y = 0.85f;

            // Keep camera cleanly outside precinct perimeter wall
            desiredPos.x = Mathf.Clamp(desiredPos.x, -62.5f, 62.5f);
            desiredPos.z = Mathf.Clamp(desiredPos.z, -62.5f, 62.5f);

            if (!_camInitialized)
            {
                _camSmoothPos = desiredPos;
                _camInitialized = true;
            }
            else
            {
                float smooth = 1f - Mathf.Exp(-12f * Mathf.Max(0.001f, dt));
                _camSmoothPos = Vector3.Lerp(_camSmoothPos, desiredPos, smooth);
            }

            Vector3 finalPos = _camSmoothPos;
            bool shakeAllowed = _session == null || _session.Save == null || _session.Save.Data.Settings.CameraShakeEnabled;
            if (_shakeTimer > 0f && shakeAllowed)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
                float ratio = _shakeDuration > 0.001f ? (_shakeTimer / _shakeDuration) : 0f;
                float amp = _shakeIntensity * ratio;
                finalPos += new Vector3(Mathf.Sin(Time.unscaledTime * 70f) * amp, Mathf.Cos(Time.unscaledTime * 84f) * amp * 0.7f, 0f);
            }

            _cam.transform.position = finalPos;
            Vector3 lookTarget = anchor + rot * new Vector3(0.42f, -0.05f, 12f);
            _cam.transform.LookAt(lookTarget, Vector3.up);
        }

        private Vector3 GetPlayerMuzzlePosition()
        {
            if (Career != null && Career.Costume != null && Career.Costume.ActiveHandProp != null)
                return Career.Costume.ActiveHandProp.transform.position + _playerRoot.transform.forward * 0.25f;
            if (_playerRig != null && _playerRig.rightHand != null)
                return _playerRig.rightHand.position + _playerRoot.transform.forward * 0.30f;
            return _playerRoot.transform.position + Vector3.up * 1.16f + _playerRoot.transform.forward * 0.58f + _playerRoot.transform.right * 0.22f;
        }

        private Vector3 ComputeBlasterAimDirection(Vector3 muzzlePos)
        {
            Vector3 camFwd = _cam != null ? _cam.transform.forward : _playerRoot.transform.forward;
            Vector3 flatFwd = new Vector3(camFwd.x, 0f, camFwd.z);
            if (flatFwd.sqrMagnitude < 0.001f) flatFwd = _playerRoot.transform.forward;
            flatFwd.Normalize();

            // Heroic soft-assist lock within a forward 28-deg cone onto the nearest unarrested suspect (<= 34 m)
            SuspectNPCController bestTarget = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < Suspects.Count; i++)
            {
                var s = Suspects[i];
                if (s == null || s.IsArrested || s.IsSurrendering) continue;
                Vector3 toSus = s.ChestPos - muzzlePos;
                float dist = toSus.magnitude;
                if (dist < 0.5f || dist > 34f) continue;
                Vector3 flatTo = new Vector3(toSus.x, 0f, toSus.z).normalized;
                float angle = Vector3.Angle(flatFwd, flatTo);
                if (angle <= 28f)
                {
                    float score = angle * 1.2f + dist * 0.45f;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestTarget = s;
                    }
                }
            }

            if (bestTarget != null)
                return (bestTarget.ChestPos - muzzlePos).normalized;

            Vector3 fallbackPoint = _cam != null ? (_cam.transform.position + _cam.transform.forward * 28f) : (muzzlePos + flatFwd * 28f);
            if (fallbackPoint.y < 0.9f) fallbackPoint.y = 1.05f;
            return (fallbackPoint - muzzlePos).normalized;
        }

        private void SpawnBolt(Vector3 pos, Vector3 velocity, bool isPlayerBolt)
        {
            var go = new GameObject(isPlayerBolt ? "PoliceStunBolt" : "SuspectDartBolt");
            go.transform.position = pos;
            if (velocity.sqrMagnitude > 0.01f)
                go.transform.rotation = Quaternion.LookRotation(velocity.normalized, Vector3.up);
            go.AddComponent<MeshFilter>().sharedMesh = isPlayerBolt ? _playerBoltMesh : _suspectBoltMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = isPlayerBolt ? _playerBoltMat : _suspectBoltMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            _bolts.Add(new ActiveBolt
            {
                Go = go,
                Tr = go.transform,
                Vel = velocity,
                IsPlayerBolt = isPlayerBolt,
                Life = isPlayerBolt ? 1.15f : 2.8f,
            });
        }

        private void SpawnOfficerToto()
        {
            _playerRoot = new GameObject("PoliceOfficerToto");
            _playerRoot.transform.position = new Vector3(0f, 0f, -43.5f);

            string skinId = (_session != null && _session.Save != null) ? _session.Save.Data.SelectedCharacter : "toto_classic";
            if (Resources.Load<TotoRigRefs>("Art/Toto") != null)
            {
                _playerRig = TotoCharacterBuilder.BuildToto(_playerRoot.transform, skinId);
                Career = _playerRoot.AddComponent<TotoCareerSystem>();
                Career.BindToToto(_playerRig, CareerRole.PoliceOfficer, true);
            }
            else
            {
                // Graceful procedural officer fallback for minimal unit-test environments without Art/Toto
                var navy = MakeOwnedToonMat(new Color(0.11f, 0.24f, 0.48f), 0.34f);
                var gold = MakeOwnedToonMat(new Color(1.00f, 0.84f, 0.20f), 0.65f, 0.5f);
                Mesh bodyM = ProceduralMeshUtil.CreateBoxMesh("OfficerFallbackBody", new Vector3(0.56f, 1.38f, 0.38f));
                Mesh starM = ProceduralMeshUtil.CreateStarMesh("OfficerFallbackStar", 0.12f, 0.05f, 0.04f);
                _ownedMeshes.Add(bodyM); _ownedMeshes.Add(starM);
                ProceduralMeshUtil.CreatePart(_playerRoot.transform, "OfficerBody", bodyM, navy, new Vector3(0f, 0.72f, 0f), Vector3.zero);
                ProceduralMeshUtil.CreatePart(_playerRoot.transform, "OfficerStar", starM, gold, new Vector3(0f, 1.05f, 0.21f), Vector3.zero);
                Career = _playerRoot.AddComponent<TotoCareerSystem>();
                TotoCareerSystem.SetActiveCareer(CareerRole.PoliceOfficer);
            }
        }

        private void RebuildMissionEntities()
        {
            // Clean up previous mission NPCs, markers & bolts
            for (int i = 0; i < _bolts.Count; i++)
                if (_bolts[i].Go != null) Destroy(_bolts[i].Go);
            _bolts.Clear();
            Suspects.Clear();
            Civilians.Clear();
            _waypointMarkers.Clear();
            _evidenceMarkers.Clear();

            if (_missionDynamicRoot != null) Destroy(_missionDynamicRoot);
            _missionDynamicRoot = new GameObject("PoliceMissionEntities");

            // 1. Spawn 3 Innocent Civilians
            for (int i = 0; i < Missions.CivilianProfiles.Count; i++)
            {
                var prof = Missions.CivilianProfiles[i];
                var cgo = new GameObject("Civilian_" + prof.NpcId);
                cgo.transform.SetParent(_missionDynamicRoot.transform, false);
                var ctrl = cgo.AddComponent<SuspectNPCController>();
                ctrl.Initialize(prof);
                Civilians.Add(ctrl);
            }

            // 2. Spawn Mission Suspects
            for (int i = 0; i < Missions.SuspectProfiles.Count; i++)
            {
                var prof = Missions.SuspectProfiles[i];
                var sgo = new GameObject("Suspect_" + prof.NpcId);
                sgo.transform.SetParent(_missionDynamicRoot.transform, false);
                var ctrl = sgo.AddComponent<SuspectNPCController>();
                ctrl.Initialize(prof, OnSuspectFireBolt, OnSuspectAlerted, OnSuspectSurrenderedCallback);
                Suspects.Add(ctrl);
            }

            // 3. Spawn Patrol Waypoint Rings
            if (Missions.ActivePatrol != null && Missions.ActivePatrol.Waypoints != null)
            {
                Mesh ringM = CreateFlatRingMesh("PatrolWpRing", 2.2f, 2.75f, 32);
                Mesh beaconM = ProceduralMeshUtil.CreateStarMesh("PatrolWpStar", 0.55f, 0.25f, 0.14f);
                _ownedMeshes.Add(ringM); _ownedMeshes.Add(beaconM);

                for (int i = 0; i < Missions.ActivePatrol.Waypoints.Count; i++)
                {
                    var wp = Missions.ActivePatrol.Waypoints[i];
                    var root = new GameObject("PatrolWaypoint_" + wp.Id);
                    root.transform.SetParent(_missionDynamicRoot.transform, false);
                    root.transform.position = new Vector3(wp.X, 0f, wp.Z);

                    Material rMat = MakeOwnedUnlitMat(new Color(0.18f, 0.88f, 1.0f, 0.85f), true);
                    Material bMat = MakeOwnedUnlitMat(new Color(1.0f, 0.84f, 0.18f, 1f));

                    var ringGo = ProceduralMeshUtil.CreatePart(root.transform, "Ring", ringM, rMat, new Vector3(0f, 0.08f, 0f), Vector3.zero);
                    var bcnGo = ProceduralMeshUtil.CreatePart(root.transform, "StarBeacon", beaconM, bMat, new Vector3(0f, 2.4f, 0f), Vector3.zero);

                    _waypointMarkers.Add(new WaypointMarkerVisual
                    {
                        Waypoint = wp,
                        Root = root,
                        RingTr = ringGo.transform,
                        BeaconTr = bcnGo.transform,
                        RingMat = rMat,
                        BeaconMat = bMat,
                    });
                }
            }

            // 4. Spawn Evidence Clue Props (Prop_EvidenceBriefcase / Prop_EvidenceClue + golden scan ring)
            if (Missions.Evidence != null && Missions.Evidence.Clues != null)
            {
                Mesh clueRingM = CreateFlatRingMesh("EvidenceRing", 1.15f, 1.50f, 28);
                _ownedMeshes.Add(clueRingM);
                Material clueRingMat = MakeOwnedUnlitMat(new Color(1.0f, 0.80f, 0.16f, 0.86f), true);

                for (int i = 0; i < Missions.Evidence.Clues.Count; i++)
                {
                    var clue = Missions.Evidence.Clues[i];
                    var root = new GameObject("Evidence_" + clue.ClueId);
                    root.transform.SetParent(_missionDynamicRoot.transform, false);
                    root.transform.position = new Vector3(clue.X, 0f, clue.Z);

                    var ringGo = ProceduralMeshUtil.CreatePart(root.transform, "ClueRing", clueRingM, clueRingMat, new Vector3(0f, 0.08f, 0f), Vector3.zero);
                    GameObject propGo = SpawnEvidencePropVisual(clue, root.transform);
                    propGo.transform.localPosition = new Vector3(0f, 0.72f, 0f);

                    _evidenceMarkers.Add(new EvidenceMarkerVisual
                    {
                        Clue = clue,
                        Root = root,
                        PropTr = propGo.transform,
                        RingTr = ringGo.transform,
                    });
                }
            }
        }

        private GameObject SpawnEvidencePropVisual(EvidenceClue clue, Transform parent)
        {
            string key = clue.IsBriefcase ? "Prop_EvidenceBriefcase" : "Prop_EvidenceClue";
            var prefab = Resources.Load<GameObject>("Art/" + key);
            if (prefab != null)
            {
                var inst = Instantiate(prefab, parent, false);
                inst.name = key;
                return inst;
            }

            var root = new GameObject("Fallback_" + key);
            root.transform.SetParent(parent, false);
            if (clue.IsBriefcase)
            {
                Material caseMat = MakeOwnedToonMat(new Color(0.14f, 0.24f, 0.44f), 0.48f, 0.25f);
                Material trimMat = MakeOwnedToonMat(new Color(1.00f, 0.82f, 0.18f), 0.72f, 0.65f);
                Mesh bodyM = ProceduralMeshUtil.CreateBoxMesh("BriefcaseBody", new Vector3(0.68f, 0.46f, 0.22f));
                Mesh handleM = ProceduralMeshUtil.CreateBoxMesh("BriefcaseHandle", new Vector3(0.24f, 0.09f, 0.08f));
                Mesh claspM = ProceduralMeshUtil.CreateBoxMesh("BriefcaseClasp", new Vector3(0.12f, 0.09f, 0.25f));
                _ownedMeshes.Add(bodyM); _ownedMeshes.Add(handleM); _ownedMeshes.Add(claspM);
                ProceduralMeshUtil.CreatePart(root.transform, "Body", bodyM, caseMat, Vector3.zero, Vector3.zero);
                ProceduralMeshUtil.CreatePart(root.transform, "Handle", handleM, trimMat, new Vector3(0f, 0.28f, 0f), Vector3.zero);
                ProceduralMeshUtil.CreatePart(root.transform, "Clasp", claspM, trimMat, new Vector3(0f, 0.08f, 0f), Vector3.zero);
            }
            else
            {
                Material folderMat = MakeOwnedToonMat(new Color(1.00f, 0.78f, 0.18f), 0.45f);
                Material glassMat = MakeOwnedUnlitMat(new Color(0.32f, 0.96f, 1.0f, 1f));
                Mesh baseM = ProceduralMeshUtil.CreateBoxMesh("ClueFolder", new Vector3(0.46f, 0.08f, 0.36f));
                Mesh lensM = ProceduralMeshUtil.CreateCylinderMesh("ClueLens", 0.20f, 0.20f, 0.06f, 14);
                _ownedMeshes.Add(baseM); _ownedMeshes.Add(lensM);
                ProceduralMeshUtil.CreatePart(root.transform, "Folder", baseM, folderMat, Vector3.zero, new Vector3(12f, 0f, 0f));
                ProceduralMeshUtil.CreatePart(root.transform, "Lens", lensM, glassMat, new Vector3(0f, 0.26f, 0f), new Vector3(90f, 0f, 0f));
            }
            return root;
        }

        private void RefreshEvidenceVisuals()
        {
            for (int i = 0; i < _evidenceMarkers.Count; i++)
            {
                var em = _evidenceMarkers[i];
                if (em.Root != null && em.Clue != null)
                    em.Root.SetActive(!em.Clue.Collected);
            }
        }

        private void AnimatePrecinctDecor(float dt)
        {
            // Spin Police HQ cartoon roof beacon lights
            if (_hqSirenL != null) _hqSirenL.Rotate(0f, 240f * dt, 0f, Space.Self);
            if (_hqSirenR != null) _hqSirenR.Rotate(0f, -240f * dt, 0f, Space.Self);

            // Pulse HQ return pad beacon when Stage == ReturnToHQ
            if (_hqReturnBeacon != null)
            {
                bool needHq = Missions != null && Missions.Stage == PoliceMissionStage.ReturnToHQ;
                if (_hqReturnBeacon.activeSelf != needHq) _hqReturnBeacon.SetActive(needHq);
                if (needHq)
                {
                    float s = 1.0f + Mathf.Sin(_clock * 6f) * 0.08f;
                    _hqReturnBeacon.transform.localScale = new Vector3(s, 1f, s);
                    _hqReturnBeacon.transform.Rotate(0f, 70f * dt, 0f, Space.Self);
                }
            }

            // Animate Patrol Waypoint rings
            for (int i = 0; i < _waypointMarkers.Count; i++)
            {
                var wm = _waypointMarkers[i];
                if (wm.Root == null || wm.Waypoint == null) continue;
                bool activeStage = Missions != null && Missions.Stage == PoliceMissionStage.Patrolling;
                if (wm.Root.activeSelf != activeStage) wm.Root.SetActive(activeStage);
                if (!activeStage) continue;

                bool visited = wm.Waypoint.Visited;
                if (wm.BeaconTr != null)
                {
                    wm.BeaconTr.gameObject.SetActive(!visited);
                    if (!visited)
                    {
                        wm.BeaconTr.localPosition = new Vector3(0f, 2.35f + Mathf.Sin(_clock * 4f + i) * 0.25f, 0f);
                        wm.BeaconTr.Rotate(0f, 115f * dt, 0f, Space.Self);
                    }
                }
                if (wm.RingTr != null)
                {
                    wm.RingTr.Rotate(0f, (visited ? 20f : 75f) * dt, 0f, Space.Self);
                    Color c = visited ? new Color(0.22f, 0.85f, 0.50f, 0.36f) : new Color(0.20f, 0.90f, 1.0f, 0.88f);
                    if (wm.RingMat != null) { wm.RingMat.SetColor("_BaseColor", c); wm.RingMat.color = c; }
                }
            }

            // Animate uncollected Evidence Clue props
            for (int i = 0; i < _evidenceMarkers.Count; i++)
            {
                var em = _evidenceMarkers[i];
                if (em.Root == null || em.Clue == null) continue;
                bool vis = !em.Clue.Collected;
                if (em.Root.activeSelf != vis) em.Root.SetActive(vis);
                if (!vis) continue;

                if (em.PropTr != null)
                {
                    em.PropTr.localPosition = new Vector3(0f, 0.78f + Mathf.Sin(_clock * 3.8f + i) * 0.14f, 0f);
                    em.PropTr.Rotate(0f, 88f * dt, 0f, Space.Self);
                }
                if (em.RingTr != null)
                {
                    em.RingTr.Rotate(0f, -65f * dt, 0f, Space.Self);
                }
            }
        }

        private void BuildTrainingPrecinctWorld()
        {
            var world = new GameObject("PoliceTrainingPrecinctWorld");

            Material plazaMat = ProceduralMeshUtil.GetMaterial("Ground_PolicePlaza", new Color(0.76f, 0.80f, 0.85f), 0.22f);
            Material roadMat = ProceduralMeshUtil.GetMaterial("Road_PoliceAvenue", new Color(0.26f, 0.31f, 0.39f), 0.26f);
            Material stripeMat = ProceduralMeshUtil.GetMaterial("Police_LineGold", new Color(0.96f, 0.82f, 0.24f), 0.30f);
            Material lawnMat = ProceduralMeshUtil.GetMaterial("Area_PoliceLawn", new Color(0.32f, 0.68f, 0.38f), 0.18f);
            Material navyMat = ProceduralMeshUtil.GetMaterial("Police_HQNavy", new Color(0.11f, 0.24f, 0.48f), 0.36f);
            Material whiteMat = ProceduralMeshUtil.GetMaterial("Police_WallCream", new Color(0.94f, 0.95f, 0.98f), 0.24f);
            Material goldMat = ProceduralMeshUtil.GetMaterial("Police_GoldCrest", new Color(0.98f, 0.80f, 0.18f), 0.68f, 0.55f);
            Material hedgeMat = ProceduralMeshUtil.GetMaterial("Police_Hedge", new Color(0.20f, 0.52f, 0.28f), 0.20f);
            Material roofMat = ProceduralMeshUtil.GetMaterial("Police_RoofBlue", new Color(0.18f, 0.36f, 0.58f), 0.34f);

            // 1. Base Precinct Ground (150 x 150 m)
            Mesh groundM = ProceduralMeshUtil.CreateBoxMesh("PrecinctGround", new Vector3(150f, 0.4f, 150f));
            _ownedMeshes.Add(groundM);
            ProceduralMeshUtil.CreatePart(world.transform, "GroundBase", groundM, plazaMat, new Vector3(0f, -0.2f, 0f), Vector3.zero);

            // Outer scenic greenery border
            Mesh lawnBandX = ProceduralMeshUtil.CreateBoxMesh("LawnBandX", new Vector3(150f, 0.04f, 14f));
            Mesh lawnBandZ = ProceduralMeshUtil.CreateBoxMesh("LawnBandZ", new Vector3(14f, 0.04f, 150f));
            _ownedMeshes.Add(lawnBandX); _ownedMeshes.Add(lawnBandZ);
            ProceduralMeshUtil.CreatePart(world.transform, "LawnN", lawnBandX, lawnMat, new Vector3(0f, 0.01f, 68f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(world.transform, "LawnS", lawnBandX, lawnMat, new Vector3(0f, 0.01f, -68f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(world.transform, "LawnE", lawnBandZ, lawnMat, new Vector3(68f, 0.01f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(world.transform, "LawnW", lawnBandZ, lawnMat, new Vector3(-68f, 0.01f, 0f), Vector3.zero);

            // 2. Clean Obstacle-Free Tactical Avenues (Central N-S, Cross E-W, Outer Ring)
            Mesh nsRoadM = ProceduralMeshUtil.CreateBoxMesh("RoadNS", new Vector3(12f, 0.03f, 98f));
            Mesh ewRoadM = ProceduralMeshUtil.CreateBoxMesh("RoadEW", new Vector3(98f, 0.03f, 12f));
            Mesh ringBarX = ProceduralMeshUtil.CreateBoxMesh("RingRoadX", new Vector3(92f, 0.03f, 10f));
            Mesh ringBarZ = ProceduralMeshUtil.CreateBoxMesh("RingRoadZ", new Vector3(10f, 0.03f, 92f));
            _ownedMeshes.Add(nsRoadM); _ownedMeshes.Add(ewRoadM); _ownedMeshes.Add(ringBarX); _ownedMeshes.Add(ringBarZ);
            ProceduralMeshUtil.CreatePart(world.transform, "CentralAvenue", nsRoadM, roadMat, new Vector3(0f, 0.015f, -2f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(world.transform, "CrossBoulevard", ewRoadM, roadMat, new Vector3(0f, 0.015f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(world.transform, "RingNorth", ringBarX, roadMat, new Vector3(0f, 0.015f, 40f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(world.transform, "RingSouth", ringBarX, roadMat, new Vector3(0f, 0.015f, -38f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(world.transform, "RingEast", ringBarZ, roadMat, new Vector3(40f, 0.015f, 1f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(world.transform, "RingWest", ringBarZ, roadMat, new Vector3(-40f, 0.015f, 1f), Vector3.zero);

            // Central Plaza Decorative Gold Star Emblem (flush on ground — zero obstacle!)
            Mesh centerDisc = ProceduralMeshUtil.CreateCylinderMesh("CentralPlazaDisc", 11.5f, 11.5f, 0.04f, 24);
            Mesh centerStar = ProceduralMeshUtil.CreateStarMesh("CentralPlazaStar", 5.2f, 2.2f, 0.03f);
            _ownedMeshes.Add(centerDisc); _ownedMeshes.Add(centerStar);
            ProceduralMeshUtil.CreatePart(world.transform, "CentralPlazaDisc", centerDisc, navyMat, new Vector3(0f, 0.02f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(world.transform, "CentralPlazaStar", centerStar, stripeMat, new Vector3(0f, 0.05f, 0f), new Vector3(90f, 0f, 0f));

            // 3. Police Training Center HQ Arch at (0, -54) + Check-In Pad at (0, -48)
            BuildPoliceHqArch(world.transform, navyMat, whiteMat, goldMat);

            // 4. Four Stylized Quadrant Training Buildings (100% synced with PatrolRouteData.GetTrainingPrecinctObstacles!)
            List<PrecinctObstacleRect> blocks = PatrolRouteData.GetTrainingPrecinctObstacles();
            Color[] wallTints =
            {
                new Color(0.92f, 0.94f, 0.97f),
                new Color(0.88f, 0.93f, 0.98f),
                new Color(0.95f, 0.92f, 0.88f),
                new Color(0.90f, 0.95f, 0.94f),
            };
            for (int i = 0; i < blocks.Count; i++)
            {
                BuildQuadrantBuilding(world.transform, blocks[i], wallTints[i % wallTints.Length], roofMat, navyMat, goldMat);
            }

            // 5. Perimeter Low-Poly Hedge Wall & Scenic Trees outside walkable boundary (±64.5 m)
            BuildPerimeterScenery(world.transform, hedgeMat, whiteMat);
        }

        private void BuildPoliceHqArch(Transform parent, Material navyMat, Material whiteMat, Material goldMat)
        {
            var hq = new GameObject("PoliceTrainingCenterHQ");
            hq.transform.SetParent(parent, false);
            hq.transform.position = new Vector3(0f, 0f, -55f);

            Mesh pillarM = ProceduralMeshUtil.CreateBoxMesh("HqPillar", new Vector3(2.8f, 8.2f, 3.0f));
            Mesh beamM = ProceduralMeshUtil.CreateBoxMesh("HqBeam", new Vector3(22f, 2.6f, 3.6f));
            Mesh roofTrimM = ProceduralMeshUtil.CreateBoxMesh("HqTrim", new Vector3(23.2f, 0.55f, 4.0f));
            Mesh crestM = ProceduralMeshUtil.CreateStarMesh("HqGoldStar", 1.35f, 0.58f, 0.22f);
            Mesh padM = ProceduralMeshUtil.CreateCylinderMesh("HqPad", 5.8f, 5.8f, 0.05f, 24);
            Mesh sirenBaseM = ProceduralMeshUtil.CreateBoxMesh("HqSirenBar", new Vector3(0.75f, 0.48f, 0.75f));
            _ownedMeshes.Add(pillarM); _ownedMeshes.Add(beamM); _ownedMeshes.Add(roofTrimM);
            _ownedMeshes.Add(crestM); _ownedMeshes.Add(padM); _ownedMeshes.Add(sirenBaseM);

            ProceduralMeshUtil.CreatePart(hq.transform, "PillarL", pillarM, whiteMat, new Vector3(-8.8f, 4.1f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(hq.transform, "PillarR", pillarM, whiteMat, new Vector3(8.8f, 4.1f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(hq.transform, "TopBeam", beamM, navyMat, new Vector3(0f, 8.6f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(hq.transform, "GoldTrim", roofTrimM, goldMat, new Vector3(0f, 10.1f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(hq.transform, "StarCrest", crestM, goldMat, new Vector3(0f, 8.7f, 1.9f), Vector3.zero);

            Material sirenRed = MakeOwnedUnlitMat(new Color(1.7f, 0.22f, 0.20f, 1f));
            Material sirenBlue = MakeOwnedUnlitMat(new Color(0.22f, 0.68f, 1.85f, 1f));
            _hqSirenL = ProceduralMeshUtil.CreatePart(hq.transform, "SirenL", sirenBaseM, sirenRed, new Vector3(-6.2f, 10.6f, 0f), Vector3.zero).transform;
            _hqSirenR = ProceduralMeshUtil.CreatePart(hq.transform, "SirenR", sirenBaseM, sirenBlue, new Vector3(6.2f, 10.6f, 0f), Vector3.zero).transform;

            // HQ Reporting Pad right at (0, -48)
            ProceduralMeshUtil.CreatePart(parent, "HqPlazaPad", padM, navyMat, new Vector3(PatrolRouteData.HqX, 0.025f, PatrolRouteData.HqZ), Vector3.zero);

            Mesh hqRingM = CreateFlatRingMesh("HqReturnRing", 4.4f, 5.6f, 36);
            _ownedMeshes.Add(hqRingM);
            Material hqRingMat = MakeOwnedUnlitMat(new Color(0.20f, 1.45f, 0.85f, 0.88f), true);
            _hqReturnBeacon = ProceduralMeshUtil.CreatePart(parent, "HqReturnBeacon", hqRingM, hqRingMat,
                new Vector3(PatrolRouteData.HqX, 0.09f, PatrolRouteData.HqZ), Vector3.zero);
            _hqReturnBeacon.SetActive(false);
        }

        private void BuildQuadrantBuilding(Transform parent, PrecinctObstacleRect rect, Color wallColor, Material roofMat, Material trimMat, Material accentMat)
        {
            float cx = (rect.MinX + rect.MaxX) * 0.5f;
            float cz = (rect.MinZ + rect.MaxZ) * 0.5f;
            float sx = rect.MaxX - rect.MinX;
            float sz = rect.MaxZ - rect.MinZ;

            var bGo = new GameObject(rect.Id);
            bGo.transform.SetParent(parent, false);
            bGo.transform.position = new Vector3(cx, 0f, cz);

            Material wallMat = MakeOwnedToonMat(wallColor, 0.24f);
            Material winMat = MakeOwnedToonMat(new Color(0.26f, 0.52f, 0.78f), 0.65f, 0.2f);

            Mesh bodyM = ProceduralMeshUtil.CreateBoxMesh(rect.Id + "_Body", new Vector3(sx, rect.Height, sz));
            Mesh roofM = ProceduralMeshUtil.CreateBoxMesh(rect.Id + "_Roof", new Vector3(sx + 0.9f, 0.75f, sz + 0.9f));
            Mesh bandM = ProceduralMeshUtil.CreateBoxMesh(rect.Id + "_Band", new Vector3(sx + 0.25f, 0.65f, sz + 0.25f));
            Mesh winM = ProceduralMeshUtil.CreateBoxMesh(rect.Id + "_Win", new Vector3(2.2f, 1.5f, 0.16f));
            _ownedMeshes.Add(bodyM); _ownedMeshes.Add(roofM); _ownedMeshes.Add(bandM); _ownedMeshes.Add(winM);

            ProceduralMeshUtil.CreatePart(bGo.transform, "MainBody", bodyM, wallMat, new Vector3(0f, rect.Height * 0.5f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(bGo.transform, "RoofCap", roofM, roofMat, new Vector3(0f, rect.Height + 0.35f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(bGo.transform, "NavyBand", bandM, trimMat, new Vector3(0f, rect.Height * 0.52f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(bGo.transform, "AccentStripe", bandM, accentMat, new Vector3(0f, rect.Height - 0.55f, 0f), Vector3.zero);

            // Stylized window rows on front/back faces
            for (int r = 0; r < 2; r++)
            {
                float wy = 2.6f + r * 3.8f;
                for (int c = -1; c <= 1; c++)
                {
                    float wx = c * 4.4f;
                    ProceduralMeshUtil.CreatePart(bGo.transform, "WinF_" + r + "_" + c, winM, winMat, new Vector3(wx, wy, sz * 0.5f + 0.05f), Vector3.zero);
                    ProceduralMeshUtil.CreatePart(bGo.transform, "WinB_" + r + "_" + c, winM, winMat, new Vector3(wx, wy, -sz * 0.5f - 0.05f), Vector3.zero);
                }
            }
        }

        private void BuildPerimeterScenery(Transform parent, Material hedgeMat, Material postMat)
        {
            Mesh wallX = ProceduralMeshUtil.CreateBoxMesh("PerimWallX", new Vector3(132f, 2.0f, 1.2f));
            Mesh wallZ = ProceduralMeshUtil.CreateBoxMesh("PerimWallZ", new Vector3(1.2f, 2.0f, 132f));
            _ownedMeshes.Add(wallX); _ownedMeshes.Add(wallZ);

            ProceduralMeshUtil.CreatePart(parent, "PerimN", wallX, hedgeMat, new Vector3(0f, 1.0f, 65.2f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(parent, "PerimS", wallX, hedgeMat, new Vector3(0f, 1.0f, -65.2f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(parent, "PerimE", wallZ, hedgeMat, new Vector3(65.2f, 1.0f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(parent, "PerimW", wallZ, hedgeMat, new Vector3(-65.2f, 1.0f, 0f), Vector3.zero);

            // Spawn baked campus trees (Campus_Tree0..3) around the outer park perimeter if available, else stylized low-poly trees
            bool hasTreePrefab = Resources.Load<GameObject>("Art/Campus_Tree0") != null;
            Mesh trunkM = null, crownM = null;
            Material trunkMat = null, leafMat = null;
            if (!hasTreePrefab)
            {
                trunkM = ProceduralMeshUtil.CreateCylinderMesh("PrecinctTrunk", 0.30f, 0.22f, 2.2f, 8);
                crownM = ProceduralMeshUtil.CreateFacetedSphere("PrecinctCrown", new Vector3(1.65f, 1.85f, 1.65f), 8, 5);
                _ownedMeshes.Add(trunkM); _ownedMeshes.Add(crownM);
                trunkMat = MakeOwnedToonMat(new Color(0.45f, 0.30f, 0.18f), 0.2f);
                leafMat = MakeOwnedToonMat(new Color(0.22f, 0.62f, 0.30f), 0.22f);
            }

            for (int i = -54; i <= 54; i += 18)
            {
                Vector3[] spots =
                {
                    new Vector3(i, 0f, 60.5f),
                    new Vector3(i, 0f, -60.5f),
                    new Vector3(60.5f, 0f, i),
                    new Vector3(-60.5f, 0f, i),
                };
                for (int k = 0; k < spots.Length; k++)
                {
                    Vector3 s = spots[k];
                    // Keep HQ rear arch clear
                    if (s.z < -55f && Mathf.Abs(s.x) < 16f) continue;

                    if (hasTreePrefab)
                    {
                        string key = "Campus_Tree" + (Mathf.Abs(i + k * 7) % 4);
                        var tree = CampusArt.Spawn(key, parent);
                        tree.transform.position = s;
                        tree.transform.rotation = Quaternion.Euler(0f, (i * 37 + k * 91) % 360, 0f);
                        tree.transform.localScale = Vector3.one * 1.15f;
                    }
                    else
                    {
                        var tree = new GameObject("PrecinctTree");
                        tree.transform.SetParent(parent, false);
                        tree.transform.position = s;
                        ProceduralMeshUtil.CreatePart(tree.transform, "Trunk", trunkM, trunkMat, new Vector3(0f, 1.1f, 0f), Vector3.zero);
                        ProceduralMeshUtil.CreatePart(tree.transform, "Crown", crownM, leafMat, new Vector3(0f, 3.0f, 0f), Vector3.zero);
                    }
                }
            }

            // Street lamp posts along safe corners of quadrant sidewalks
            bool hasLamp = Resources.Load<GameObject>("Art/Campus_Lamp") != null;
            Vector3[] lampSpots =
            {
                new Vector3(-13.8f, 0f, 13.8f), new Vector3(13.8f, 0f, 13.8f),
                new Vector3(-13.8f, 0f, -13.8f), new Vector3(13.8f, 0f, -13.8f),
                new Vector3(-33.5f, 0f, 33.5f), new Vector3(33.5f, 0f, 33.5f),
                new Vector3(-33.5f, 0f, -33.5f), new Vector3(33.5f, 0f, -33.5f),
            };
            Mesh lampPostM = hasLamp ? null : ProceduralMeshUtil.CreateCylinderMesh("LampPost", 0.12f, 0.09f, 4.6f, 8);
            if (lampPostM != null) _ownedMeshes.Add(lampPostM);
            for (int i = 0; i < lampSpots.Length; i++)
            {
                if (hasLamp)
                {
                    var lamp = CampusArt.Spawn("Campus_Lamp", parent);
                    lamp.transform.position = lampSpots[i];
                }
                else
                {
                    ProceduralMeshUtil.CreatePart(parent, "Lamp_" + i, lampPostM, postMat, lampSpots[i] + Vector3.up * 2.3f, Vector3.zero);
                }
            }
        }

        private void BuildProjectileAssets()
        {
            _playerBoltMesh = ProceduralMeshUtil.CreateBoxMesh("PoliceBoltMesh", new Vector3(0.14f, 0.14f, 0.72f));
            _suspectBoltMesh = ProceduralMeshUtil.CreateFacetedSphere("SuspectDartMesh", new Vector3(0.24f, 0.24f, 0.38f), 8, 5);
            _ownedMeshes.Add(_playerBoltMesh);
            _ownedMeshes.Add(_suspectBoltMesh);

            _playerBoltMat = MakeOwnedUnlitMat(new Color(0.32f, 1.65f, 2.0f, 1f));
            _suspectBoltMat = MakeOwnedUnlitMat(new Color(2.0f, 0.48f, 0.14f, 1f));
        }

        private Material MakeOwnedToonMat(Color color, float smoothness = 0.28f, float metallic = 0f)
        {
            Shader s = Shader.Find("Toto/ToonLit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(s);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            _ownedMats.Add(m);
            return m;
        }

        private Material MakeOwnedUnlitMat(Color color, bool transparent = false)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Standard");
            var m = new Material(s);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            m.color = color;
            if (transparent)
            {
                if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_Cull", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = 3055;
            }
            _ownedMats.Add(m);
            return m;
        }

        private static Mesh CreateFlatRingMesh(string name, float rIn, float rOut, int segs)
        {
            var verts = new Vector3[segs * 2];
            var tris = new int[segs * 6];
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                verts[i * 2] = new Vector3(c * rIn, 0f, s * rIn);
                verts[i * 2 + 1] = new Vector3(c * rOut, 0f, s * rOut);
                int ni = (i + 1) % segs;
                int t = i * 6;
                tris[t] = i * 2; tris[t + 1] = ni * 2 + 1; tris[t + 2] = i * 2 + 1;
                tris[t + 3] = i * 2; tris[t + 4] = ni * 2; tris[t + 5] = ni * 2 + 1;
            }
            var mesh = new Mesh { name = name, vertices = verts, triangles = tris };
            mesh.RecalculateNormals();
            return mesh;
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

        private static bool IsPointerOverUi()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        private static Vector2 ReadMoveAxes()
        {
            float x = 0f, y = 0f;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
                return new Vector2(x, y);
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
#endif
            return new Vector2(x, y);
        }

        private static Vector2 ReadCameraOrbitInput()
        {
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (m != null && (Cursor.lockState == CursorLockMode.Locked || m.rightButton.isPressed))
                return m.delta.ReadValue();
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Cursor.lockState == CursorLockMode.Locked || Input.GetMouseButton(1))
                return new Vector2(Input.GetAxis("Mouse X") * 12f, Input.GetAxis("Mouse Y") * 12f);
#endif
            return Vector2.zero;
        }

        private static float ReadKeyboardYaw()
        {
            float v = 0f;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.qKey.isPressed) v -= 1f;
                if (kb.eKey.isPressed) v += 1f;
                return v;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKey(KeyCode.Q)) v -= 1f;
            if (Input.GetKey(KeyCode.E)) v += 1f;
#endif
            return v;
        }

        private static bool ReadLeftMouseDown()
        {
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (m != null) return m.leftButton.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(0);
#else
            return false;
#endif
        }

        private static bool ReadKeyDown(KeyCode code)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                switch (code)
                {
                    case KeyCode.Escape: return kb.escapeKey.wasPressedThisFrame;
                    case KeyCode.F: return kb.fKey.wasPressedThisFrame;
                    case KeyCode.J: return kb.jKey.wasPressedThisFrame;
                }
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(code);
#else
            return false;
#endif
        }

        private static bool ReadKeyHeld(KeyCode code)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                switch (code)
                {
                    case KeyCode.LeftShift: return kb.leftShiftKey.isPressed;
                    case KeyCode.RightShift: return kb.rightShiftKey.isPressed;
                }
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKey(code);
#else
            return false;
#endif
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            for (int i = 0; i < _bolts.Count; i++)
                if (_bolts[i].Go != null) Destroy(_bolts[i].Go);
            _bolts.Clear();
            for (int i = 0; i < _ownedMeshes.Count; i++)
                if (_ownedMeshes[i] != null) Destroy(_ownedMeshes[i]);
            for (int i = 0; i < _ownedMats.Count; i++)
                if (_ownedMats[i] != null) Destroy(_ownedMats[i]);
        }
    }
}
