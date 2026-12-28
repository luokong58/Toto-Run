// Toto 快跑 V2.4 - Pilot Flight Experience Scene Coordinator (82_PilotFlightActivity.unity).
using System.Collections.Generic;
using UnityEngine;
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class PilotActivityController : MonoBehaviour
    {
        private sealed class WaypointVisual
        {
            public GameObject Root;
            public Transform SpinPart;
            public Renderer[] Renderers;
            public Material DynamicMat;
            public bool IsRing;
        }

        public FlightPhysicsModel Physics { get; private set; }
        public FlightMissionManager Missions { get; private set; }
        public AircraftController Aircraft { get; private set; }
        public AircraftInputRouter InputRouter { get; private set; }
        public FlightHUD HUD { get; private set; }
        public TotoCareerSystem Career { get { return Aircraft != null ? Aircraft.Career : null; } }
        public TotoVfxSystem Vfx { get; private set; }
        public bool IsPaused { get; private set; }
        public int ActiveMissionIndex { get { return Missions != null ? (int)Missions.ActiveKind : 0; } }

        private GameSession _session;
        private Camera _cam;
        private Transform _worldRoot;
        private Transform _radarDish;
        private Transform _waypointsRoot;
        private readonly List<WaypointVisual> _waypointVisuals = new List<WaypointVisual>(8);

        private bool _settlementRecorded;
        private bool _hasReturnToWalk;

        private void Start()
        {
            _session = GameSession.EnsureExists();
            Time.timeScale = 1f;
            IsPaused = false;
            _settlementRecorded = false;

            // 1. Setup Camera & Crisp Coastal Aviation Daylight Atmosphere
            _cam = Camera.main;
            if (_cam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                _cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            CampusLight.Day(_cam);
            _cam.nearClipPlane = 0.08f;
            _cam.farClipPlane = 2400f;
            _cam.fieldOfView = 58f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 420f;
            RenderSettings.fogEndDistance = 2150f;
            RenderSettings.fogColor = new Color(0.76f, 0.90f, 0.98f);

            // 2. Build SkyWing Aviation Island (imported prefab or rich stylized cartoon runway + ATC + sea + clouds)
            BuildAirportWorld();

            // 3. VFX & Pilot BGM
            Vfx = TotoVfxSystem.Create("PilotFlightVfx");
            if (_session.Audio != null)
            {
                _session.Audio.SetBgmPaused(false);
                _session.Audio.PlayBgm("bgm_pilot_loop");
            }

            // 4. Determine initial mission, assist mode & selected aircraft from CampusActivityManager
            _hasReturnToWalk = _session.CampusActivities != null && _session.CampusActivities.HasReturnToWalk;
            int missionIdx = _session.CampusActivities != null
                ? Mathf.Clamp(_session.CampusActivities.SelectedPilotMissionIndex, 0, 5)
                : 5;
            bool assistMode = _session.CampusActivities == null || _session.CampusActivities.PilotAssistMode;
            string aircraftId = (_session.CampusActivities != null && !string.IsNullOrEmpty(_session.CampusActivities.SelectedAircraftId))
                ? _session.CampusActivities.SelectedAircraftId
                : "skywing_trainer";

            // Ensure selected aircraft is actually unlocked in SaveData
            if (aircraftId == "skywing_jetliner" &&
                (_session.Save == null || !_session.Save.Data.Pilot.UnlockedAircraft.Contains("skywing_jetliner")))
            {
                aircraftId = "skywing_trainer";
            }

            // 5. Initialize Pure C# Flight Physics & 6-Mission Manager
            Physics = new FlightPhysicsModel(aircraftId, assistMode);
            Missions = new FlightMissionManager();
            Missions.StartMission(missionIdx, Physics);

            // 6. Spawn 3D Aircraft + Sunglasses Pilot Toto (TotoCareerSystem)
            string playerSkin = (_session.Save != null && !string.IsNullOrEmpty(_session.Save.Data.SelectedCharacter))
                ? _session.Save.Data.SelectedCharacter
                : "toto_classic";
            var airGo = new GameObject("SkyWingAircraft");
            Aircraft = airGo.AddComponent<AircraftController>();
            Aircraft.Initialize(aircraftId, playerSkin, startAirborne: !Physics.OnGround);

            // 7. Input Router & Aviation HUD
            InputRouter = gameObject.AddComponent<AircraftInputRouter>();
            var hudGo = new GameObject("FlightHUD");
            HUD = hudGo.AddComponent<FlightHUD>();
            HUD.Initialize(
                _session,
                TogglePause,
                ResumeFlight,
                RestartMission,
                SwitchMission,
                ToggleAssistMode,
                SwitchAircraft,
                CycleCamera,
                StartNextMission,
                ReturnToCampusWalk,
                ReturnToMenu,
                _hasReturnToWalk);

            // 8. Spawn glowing 3D Sky Rings / Checkpoints & snap initial camera
            RebuildMissionWaypoints();
            Aircraft.SyncAndAnimate(Physics, new FlightControlInput(), GetSettings(), 0.016f);
            Aircraft.UpdateCamera(_cam, Physics, 0f, 0f, 0.016f, true);

            string intro = Missions.ActiveDefinition != null
                ? ("✈ " + Missions.ActiveDefinition.DisplayName)
                : "✈ 天翔航空飞行体验开始！";
            HUD.ShowToast(intro, new Color(0.06f, 0.36f, 0.56f, 0.94f), 2.2f);
        }

        private void Update()
        {
            if (Physics == null || Missions == null || Aircraft == null || InputRouter == null) return;

            float dt = Time.deltaTime;
            if (dt > 0.05f) dt = 0.05f;
            var settings = GetSettings();

            bool blockFlightControls = IsPaused || (HUD != null && (HUD.IsPauseOpen || HUD.IsResultOpen));
            InputRouter.Sample(dt, blockFlightControls, settings);

            // Global pause hotkey
            if (InputRouter.PausePressed && (HUD == null || !HUD.IsResultOpen))
            {
                TogglePause();
                return;
            }

            // Camera cycle & Assist toggle hotkeys
            if (!blockFlightControls)
            {
                if (InputRouter.CycleCameraPressed) CycleCamera();
                if (InputRouter.ToggleAssistPressed) ToggleAssistMode();
                if (!Aircraft.IsBoardingComplete && InputRouter.SpacePressedThisFrame)
                {
                    SkipBoarding();
                }
            }

            // Rotate ATC radar dish for lively island atmosphere
            if (_radarDish != null && !IsPaused)
            {
                _radarDish.Rotate(0f, 55f * dt, 0f, Space.Self);
            }

            if (!IsPaused)
            {
                FlightControlInput ctrl = InputRouter.CurrentControl;
                if (!Aircraft.IsBoardingComplete || Missions.IsCompleted)
                {
                    // Hold brakes gently while boarding or celebrating on runway
                    ctrl = new FlightControlInput { BrakeHeld = Physics.OnGround };
                }

                // Step real aerodynamic flight simulation once boarding completes (or immediately if airborne start)
                if (Aircraft.IsBoardingComplete && !Missions.IsCompleted)
                {
                    Physics.Step(dt, ctrl);
                    HandlePhysicsEvents();

                    bool passedWp = Missions.Tick(Physics, dt);
                    if (passedWp) HandleWaypointPassed();
                    if (Missions.IsCompleted && !_settlementRecorded) HandleMissionCompleted();
                }

                Aircraft.SyncAndAnimate(Physics, ctrl, settings, dt);
                Aircraft.UpdateCamera(_cam, Physics, InputRouter.LookYawOffset, InputRouter.LookPitchOffset, dt, false);
                AnimateMissionWaypoints(dt);
            }

            if (HUD != null)
            {
                HUD.UpdateHud(Physics, Missions, Aircraft, Time.unscaledDeltaTime);
            }
        }

        private void HandlePhysicsEvents()
        {
            if (Physics.GearToggledThisStep)
            {
                if (_session != null && _session.Audio != null) _session.Audio.PlaySfx("sfx_plane_gear", 0.90f);
                if (HUD != null)
                {
                    HUD.ShowToast(
                        Physics.GearDown ? "起落架已放下（准备着陆）" : "起落架已收起（气动减阻）",
                        new Color(0.08f, 0.42f, 0.56f, 0.94f), 1.6f);
                }
            }

            if (Physics.LiftedOffThisStep)
            {
                if (HUD != null)
                    HUD.ShowToast("✈ 顺利离地升空！保持稳健爬升", new Color(0.08f, 0.48f, 0.42f, 0.94f), 1.6f);
            }

            if (Physics.TouchedDownThisStep)
            {
                if (_session != null && _session.Audio != null) _session.Audio.PlaySfx("sfx_plane_touchdown", 0.95f);
                if (Vfx != null) Vfx.SpawnDustBurst(Aircraft.transform.position, 2.4f);

                if (HUD != null)
                {
                    int score = Mathf.RoundToInt(Physics.LandingSmoothnessScore);
                    if (!Physics.LastTouchdownGearDown)
                        HUD.ShowToast("⚠ 未放起落架触地！请按 G 放下起落架", new Color(0.74f, 0.24f, 0.16f, 0.95f), 2.1f);
                    else if (!Physics.LastTouchdownOnRunway)
                        HUD.ShowToast("已触地草坪 · 滑回中央主跑道并按 Space 刹车", new Color(0.62f, 0.44f, 0.14f, 0.94f), 2.0f);
                    else if (score >= 80)
                        HUD.ShowToast(string.Format("★ 平稳着陆！着陆评分 {0}（按 Space 刹车停稳）", score), new Color(0.08f, 0.54f, 0.36f, 0.96f), 2.2f);
                    else
                        HUD.ShowToast(string.Format("跑道触地！评分 {0}（按 Space 刹车停稳）", score), new Color(0.16f, 0.44f, 0.58f, 0.94f), 2.0f);
                }
            }
        }

        private void HandleWaypointPassed()
        {
            if (_session != null && _session.Audio != null) _session.Audio.PlaySfx("sfx_plane_ring", 0.95f);
            if (Vfx != null && Aircraft != null)
            {
                Vector3 p = Aircraft.transform.position;
                Vfx.SpawnHitSparks(p, new Color(1.85f, 1.45f, 0.28f, 1f), 14, 11f, 0.45f);
                Vfx.SpawnShockwave(p, new Color(1.8f, 1.35f, 0.24f, 0.95f), 1.5f, 14f, 0.42f,
                    Aircraft.transform.rotation * Quaternion.Euler(90f, 0f, 0f));
            }
            if (HUD != null)
            {
                HUD.ShowToast(
                    string.Format("★ 穿过空中检查环！（{0}/{1}）", Missions.CheckpointsPassed, Missions.TotalCheckpoints),
                    new Color(0.76f, 0.50f, 0.06f, 0.96f), 1.75f);
            }
        }

        private void HandleMissionCompleted()
        {
            _settlementRecorded = true;
            var newUnlocks = new List<string>();

            if (_session != null && _session.Save != null)
            {
                string mId = Missions.ActiveDefinition != null ? Missions.ActiveDefinition.MissionId : "pilot_full";
                _session.Save.RecordPilotMission(mId, true, Missions.TotalScore, Missions.LandingScore, Missions.CherryReward, newUnlocks);
            }

            if (Aircraft != null)
            {
                Aircraft.StartCelebration();
            }
            if (Vfx != null && Aircraft != null)
            {
                Vfx.SpawnVictoryBurst(Aircraft.transform.position + Vector3.up * 1.8f);
            }
            if (_session != null && _session.Audio != null)
            {
                _session.Audio.PlaySfx("sfx_new_record", 0.95f);
                _session.Audio.PlaySfx("sfx_crowd_cheer", 0.72f);
            }

            if (_session != null && _session.CampusActivities != null && _session.CampusActivities.HasReturnToWalk)
            {
                string mName = Missions.ActiveDefinition != null ? Missions.ActiveDefinition.DisplayName : "飞行任务";
                string toast = string.Format("★ 完成「{0}」评级 {1}（{2} 分）！获得 +{3} 车厘子，已恢复校园服装",
                    mName, Missions.Rank, Missions.TotalScore, Missions.CherryReward);
                _session.CampusActivities.SetReturnToast(toast, false);
            }

            if (HUD != null)
            {
                HUD.ShowSettlement(Missions, newUnlocks);
            }
        }

        // ==================== Public API for UI, PlayMode Tests & ArtReview ====================

        public void SkipBoarding()
        {
            if (Aircraft == null) return;
            Aircraft.SkipBoarding();
            if (HUD != null && !IsPaused && !HUD.IsResultOpen)
            {
                HUD.ShowToast("✈ 引擎就绪！按 W 推油门起飞", new Color(0.08f, 0.44f, 0.56f, 0.92f), 1.5f);
            }
        }

        public void SwitchMission(int idx)
        {
            int clamped = Mathf.Clamp(idx, 0, 5);
            if (_session != null && _session.CampusActivities != null)
                _session.CampusActivities.SelectedPilotMissionIndex = clamped;

            ResumeFlight();
            _settlementRecorded = false;
            Missions.StartMission(clamped, Physics);
            if (InputRouter != null) InputRouter.ResetLookOffset();
            if (Aircraft != null)
            {
                Aircraft.ClearWingTrails();
                if (!Physics.OnGround) Aircraft.SkipBoarding();
                else Aircraft.BeginBoardingSequence();
                Aircraft.SyncAndAnimate(Physics, new FlightControlInput(), GetSettings(), 0.016f);
                Aircraft.UpdateCamera(_cam, Physics, 0f, 0f, 0.016f, true);
            }
            RebuildMissionWaypoints();
            if (HUD != null)
            {
                HUD.HideSettlement();
                HUD.ShowToast("✈ 切换至：" + Missions.ActiveDefinition.DisplayName, new Color(0.08f, 0.42f, 0.58f, 0.94f), 2.0f);
            }
            if (_session != null && _session.Audio != null) _session.Audio.PlaySfx("sfx_ui_start", 0.85f);
        }

        public void StartNextMission()
        {
            int next = (ActiveMissionIndex + 1) % 6;
            SwitchMission(next);
        }

        public void CycleCamera()
        {
            if (Aircraft == null) return;
            var mode = Aircraft.CycleCameraMode();
            if (InputRouter != null) InputRouter.ResetLookOffset();
            if (_session != null && _session.Audio != null) _session.Audio.PlaySfx("sfx_ui_click", 0.75f);
            if (HUD != null)
                HUD.ShowToast("相机视角：" + AircraftController.CameraModeLabel(mode), new Color(0.08f, 0.34f, 0.52f, 0.92f), 1.25f);
        }

        public void SetCameraMode(AircraftCameraMode mode)
        {
            if (Aircraft == null) return;
            Aircraft.SetCameraMode(mode);
            if (InputRouter != null) InputRouter.ResetLookOffset();
            if (_cam != null && Physics != null)
                Aircraft.UpdateCamera(_cam, Physics, 0f, 0f, 0.016f, true);
        }

        public void ToggleAssistMode()
        {
            if (Physics == null) return;
            Physics.AssistMode = !Physics.AssistMode;
            if (_session != null && _session.CampusActivities != null)
                _session.CampusActivities.PilotAssistMode = Physics.AssistMode;
            if (_session != null && _session.Audio != null) _session.Audio.PlaySfx("sfx_ui_click", 0.8f);
            if (HUD != null)
            {
                if (HUD.IsPauseOpen)
                    HUD.RefreshPauseState(ActiveMissionIndex, Physics.AssistMode, Aircraft != null ? Aircraft.AircraftId : "skywing_trainer");
                HUD.ShowToast(
                    Physics.AssistMode ? "已开启：新手辅助模式（自动回正防失速）" : "已切换：进阶手动控制（全自由俯仰滚转）",
                    new Color(0.10f, 0.44f, 0.58f, 0.94f), 1.65f);
            }
        }

        public void SwitchAircraft()
        {
            if (Physics == null || Aircraft == null) return;
            bool jetUnlocked = _session != null && _session.Save != null &&
                _session.Save.Data.Pilot.UnlockedAircraft.Contains("skywing_jetliner");
            if (!jetUnlocked)
            {
                if (HUD != null)
                    HUD.ShowToast("完成 2 项飞行任务或获得 800+ 分即可解锁「天翔高速客机」！", new Color(0.56f, 0.36f, 0.12f, 0.95f), 2.1f);
                return;
            }

            string nextId = Aircraft.AircraftId == "skywing_jetliner" ? "skywing_trainer" : "skywing_jetliner";
            Physics.ConfigureAircraft(nextId);
            Aircraft.RebuildAircraft(nextId);
            if (_session != null && _session.CampusActivities != null)
                _session.CampusActivities.SelectedAircraftId = nextId;
            if (_session != null && _session.Audio != null) _session.Audio.PlaySfx("sfx_special", 0.85f);
            if (HUD != null)
            {
                HUD.RefreshPauseState(ActiveMissionIndex, Physics.AssistMode, nextId);
                HUD.ShowToast(
                    nextId == "skywing_jetliner" ? "★ 已切换至「天翔高速客机」（高推力高速）" : "已切换至「天翔教练机」",
                    new Color(0.08f, 0.48f, 0.62f, 0.94f), 1.8f);
            }
        }

        public void TogglePause()
        {
            if (Missions != null && Missions.IsCompleted) return;
            if (IsPaused) ResumeFlight();
            else
            {
                IsPaused = true;
                Time.timeScale = 0f;
                if (_session != null && _session.Audio != null) _session.Audio.SetBgmPaused(true);
                if (Aircraft != null) Aircraft.SetEnginePaused(true);
                if (HUD != null)
                    HUD.SetPauseOpen(true, ActiveMissionIndex, Physics != null && Physics.AssistMode, Aircraft != null ? Aircraft.AircraftId : "skywing_trainer");
            }
        }

        public void ResumeFlight()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            if (_session != null && _session.Audio != null) _session.Audio.SetBgmPaused(false);
            if (Aircraft != null) Aircraft.SetEnginePaused(false);
            if (HUD != null)
                HUD.SetPauseOpen(false, ActiveMissionIndex, Physics != null && Physics.AssistMode, Aircraft != null ? Aircraft.AircraftId : "skywing_trainer");
        }

        public void RestartMission()
        {
            SwitchMission(ActiveMissionIndex);
        }

        public void ReturnToCampusWalk()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            if (Aircraft != null) Aircraft.SetEnginePaused(true);
            if (Career != null) Career.RestoreCampusDefault();
            else TotoCareerSystem.SetActiveCareer(CareerRole.Default);

            if (_session != null && _session.CampusActivities != null && _session.CampusActivities.ReturnToCampusWalk(_session.Audio))
                return;
            ReturnToMenu();
        }

        public void ReturnToMenu()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            if (Aircraft != null) Aircraft.SetEnginePaused(true);
            if (Career != null) Career.RestoreCampusDefault();
            else TotoCareerSystem.SetActiveCareer(CareerRole.Default);

            if (_session != null) _session.LoadMainMenu();
        }

        private GameSettingsData GetSettings()
        {
            return (_session != null && _session.Save != null) ? _session.Save.Data.Settings : null;
        }

        // ==================== SkyWing Aviation Island & 3D Sky Rings ====================

        private void BuildAirportWorld()
        {
            _worldRoot = new GameObject("SkyWingAirportWorld").transform;

            if (Resources.Load<GameObject>("Art/Aircraft_AirportWorld") != null)
            {
                CampusArt.Spawn("Aircraft_AirportWorld", _worldRoot);
                return;
            }

            // Rich stylized cartoon SkyWing Aviation Island fallback (runway X in [-13,13], Z in [-210,210], Y = 0)
            var seaMat = ProceduralMeshUtil.GetMaterial("PilotSea", new Color(0.08f, 0.56f, 0.80f), 0.72f, 0.08f);
            var sandMat = ProceduralMeshUtil.GetMaterial("PilotSand", new Color(0.95f, 0.86f, 0.62f), 0.22f);
            var grassMat = ProceduralMeshUtil.GetMaterial("PilotGrass", new Color(0.32f, 0.68f, 0.30f), 0.24f);
            var runwayMat = ProceduralMeshUtil.GetMaterial("PilotRunway", new Color(0.24f, 0.27f, 0.32f), 0.28f);
            var apronMat = ProceduralMeshUtil.GetMaterial("PilotApron", new Color(0.56f, 0.60f, 0.65f), 0.25f);
            var lineMat = ProceduralMeshUtil.GetMaterial("PilotRunwayLine", new Color(0.96f, 0.98f, 1.0f), 0.22f);
            var yellowMat = ProceduralMeshUtil.GetMaterial("PilotTaxiYellow", new Color(0.98f, 0.80f, 0.16f), 0.30f);
            var towerWhite = ProceduralMeshUtil.GetMaterial("PilotTowerWhite", new Color(0.94f, 0.96f, 0.99f), 0.38f);
            var towerBlue = ProceduralMeshUtil.GetMaterial("PilotTowerBlue", new Color(0.10f, 0.44f, 0.82f), 0.45f);
            var towerRed = ProceduralMeshUtil.GetMaterial("PilotTowerRed", new Color(0.86f, 0.22f, 0.18f), 0.40f);
            var cabGlass = ProceduralMeshUtil.GetMaterial("PilotCabGlass", new Color(0.26f, 0.78f, 0.98f, 0.62f), 0.88f, 0.1f, true);
            var cloudMat = ProceduralMeshUtil.GetMaterial("PilotCloud", new Color(0.98f, 0.99f, 1.0f), 0.12f);

            // 1. Sunlit Coastal Ocean
            ProceduralMeshUtil.CreatePart(_worldRoot, "OceanPlane",
                ProceduralMeshUtil.CreateBoxMesh("PilotOcean", new Vector3(3200f, 0.5f, 3200f)),
                seaMat, new Vector3(0f, -2.25f, 0f), Vector3.zero);

            // 2. Main Aviation Island + Sandy Shoreline
            ProceduralMeshUtil.CreatePart(_worldRoot, "IslandBeach",
                ProceduralMeshUtil.CreateBoxMesh("PilotBeach", new Vector3(312f, 1.8f, 600f), 0.95f, 0.96f),
                sandMat, new Vector3(0f, -1.25f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(_worldRoot, "IslandGrass",
                ProceduralMeshUtil.CreateBoxMesh("PilotMeadow", new Vector3(284f, 0.4f, 566f), 0.98f, 0.98f),
                grassMat, new Vector3(0f, -0.24f, 0f), Vector3.zero);

            // 3. Main Runway (26m x 420m, top flush at Y = 0.00)
            ProceduralMeshUtil.CreatePart(_worldRoot, "MainRunway",
                ProceduralMeshUtil.CreateBoxMesh("PilotRunwayMesh", new Vector3(26f, 0.12f, 420f)),
                runwayMat, new Vector3(0f, -0.06f, 0f), Vector3.zero);

            // Runway threshold piano keys & dashed centerline markings
            for (int end = -1; end <= 1; end += 2)
            {
                float tz = end * 198f;
                for (int k = -3; k <= 3; k++)
                {
                    if (k == 0) continue;
                    ProceduralMeshUtil.CreatePart(_worldRoot, "Key_" + end + "_" + k,
                        ProceduralMeshUtil.CreateBoxMesh("PilotKey", new Vector3(1.5f, 0.02f, 14f)),
                        lineMat, new Vector3(k * 2.8f, 0.01f, tz), Vector3.zero);
                }
            }
            for (float z = -175f; z <= 175f; z += 22f)
            {
                ProceduralMeshUtil.CreatePart(_worldRoot, "CenterDash_" + z,
                    ProceduralMeshUtil.CreateBoxMesh("PilotDash", new Vector3(0.65f, 0.02f, 11f)),
                    lineMat, new Vector3(0f, 0.01f, z), Vector3.zero);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                ProceduralMeshUtil.CreatePart(_worldRoot, s < 0 ? "EdgeLineL" : "EdgeLineR",
                    ProceduralMeshUtil.CreateBoxMesh("PilotEdgeLine", new Vector3(0.45f, 0.02f, 414f)),
                    lineMat, new Vector3(s * 12.1f, 0.01f, 0f), Vector3.zero);
            }

            // Taxiway & Hangar Apron (East side of runway)
            ProceduralMeshUtil.CreatePart(_worldRoot, "ApronPad",
                ProceduralMeshUtil.CreateBoxMesh("PilotApronMesh", new Vector3(56f, 0.10f, 130f)),
                apronMat, new Vector3(44f, -0.055f, -65f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(_worldRoot, "TaxiConnect",
                ProceduralMeshUtil.CreateBoxMesh("PilotTaxiMesh", new Vector3(24f, 0.10f, 14f)),
                runwayMat, new Vector3(22f, -0.055f, -110f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(_worldRoot, "TaxiLine",
                ProceduralMeshUtil.CreateBoxMesh("PilotTaxiLine", new Vector3(26f, 0.02f, 0.45f)),
                yellowMat, new Vector3(24f, 0.012f, -110f), Vector3.zero);

            // 4. Stylized Air Traffic Control (ATC) Tower + Rotating Radar
            var atc = new GameObject("ATCTower").transform;
            atc.SetParent(_worldRoot, false);
            atc.localPosition = new Vector3(42f, 0f, -18f);
            ProceduralMeshUtil.CreatePart(atc, "Base",
                ProceduralMeshUtil.CreateBoxMesh("AtcBase", new Vector3(11f, 4.5f, 11f)),
                towerWhite, new Vector3(0f, 2.25f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(atc, "Shaft",
                ProceduralMeshUtil.CreateCylinderMesh("AtcShaft", 3.6f, 3.0f, 18f, 8),
                towerWhite, new Vector3(0f, 13.5f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(atc, "Stripe",
                ProceduralMeshUtil.CreateCylinderMesh("AtcStripe", 3.25f, 3.15f, 2.2f, 8),
                towerBlue, new Vector3(0f, 17.5f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(atc, "CabGlass",
                ProceduralMeshUtil.CreateCylinderMesh("AtcCab", 4.6f, 5.4f, 3.8f, 8),
                cabGlass, new Vector3(0f, 24.4f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(atc, "Roof",
                ProceduralMeshUtil.CreateCylinderMesh("AtcRoof", 5.8f, 4.8f, 1.4f, 8),
                towerBlue, new Vector3(0f, 27.0f, 0f), Vector3.zero);

            var radarGo = new GameObject("RadarDish");
            radarGo.transform.SetParent(atc, false);
            radarGo.transform.localPosition = new Vector3(0f, 29.0f, 0f);
            _radarDish = radarGo.transform;
            ProceduralMeshUtil.CreatePart(_radarDish, "Mast",
                ProceduralMeshUtil.CreateCylinderMesh("RadarMast", 0.35f, 0.35f, 2.4f, 8),
                towerRed, new Vector3(0f, -0.6f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(_radarDish, "Bar",
                ProceduralMeshUtil.CreateBoxMesh("RadarBar", new Vector3(5.6f, 0.9f, 0.45f)),
                towerRed, new Vector3(0f, 0.6f, 0f), Vector3.zero);

            // 5. SkyWing Hangar Building
            var hangar = new GameObject("SkyWingHangar").transform;
            hangar.SetParent(_worldRoot, false);
            hangar.localPosition = new Vector3(56f, 0f, -72f);
            ProceduralMeshUtil.CreatePart(hangar, "Body",
                ProceduralMeshUtil.CreateBoxMesh("HangarBody", new Vector3(26f, 11f, 34f)),
                towerWhite, new Vector3(0f, 5.5f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(hangar, "Roof",
                ProceduralMeshUtil.CreateBoxMesh("HangarRoof", new Vector3(28f, 3.2f, 36f), 0.72f, 0.94f),
                towerBlue, new Vector3(0f, 12.6f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(hangar, "Trim",
                ProceduralMeshUtil.CreateBoxMesh("HangarTrim", new Vector3(26.6f, 1.4f, 34.6f)),
                yellowMat, new Vector3(0f, 9.6f, 0f), Vector3.zero);

            // 6. Scenic Coastal Islets + Lighthouse around the flight circuit
            SpawnScenicIslet(new Vector3(345f, 0f, 65f), 58f, 14f, sandMat, grassMat, true, towerWhite, towerRed);
            SpawnScenicIslet(new Vector3(-340f, 0f, 155f), 66f, 18f, sandMat, grassMat, false, towerWhite, towerRed);
            SpawnScenicIslet(new Vector3(205f, 0f, -340f), 52f, 12f, sandMat, grassMat, false, towerWhite, towerRed);
            SpawnScenicIslet(new Vector3(-230f, 0f, 515f), 64f, 16f, sandMat, grassMat, false, towerWhite, towerRed);

            // 7. Cartoon Cumulus Clouds floating high in the blue sky
            Vector3[] cloudSpots =
            {
                new Vector3(-180f, 145f, 320f),
                new Vector3(280f, 162f, 440f),
                new Vector3(390f, 138f, -120f),
                new Vector3(-310f, 155f, -210f),
                new Vector3(70f, 175f, -460f),
                new Vector3(-90f, 150f, 650f),
                new Vector3(450f, 180f, 220f),
                new Vector3(-420f, 165f, 30f),
            };
            for (int i = 0; i < cloudSpots.Length; i++)
            {
                SpawnCartoonCloud(cloudSpots[i], 1.0f + (i % 3) * 0.35f, cloudMat);
            }
        }

        private void SpawnScenicIslet(Vector3 pos, float radius, float hillHeight, Material sandMat, Material grassMat, bool withLighthouse, Material whiteMat, Material redMat)
        {
            var go = new GameObject("ScenicIslet").transform;
            go.SetParent(_worldRoot, false);
            go.localPosition = pos;

            ProceduralMeshUtil.CreatePart(go, "SandBase",
                ProceduralMeshUtil.CreateCylinderMesh("IsletSand", radius, radius * 0.85f, 4.5f, 10),
                sandMat, new Vector3(0f, -0.5f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(go, "GreenHill",
                ProceduralMeshUtil.CreateFacetedSphere("IsletHill", new Vector3(radius * 0.72f, hillHeight, radius * 0.72f), 10, 6),
                grassMat, new Vector3(0f, 1.2f, 0f), Vector3.zero);

            if (withLighthouse)
            {
                float topY = hillHeight * 0.85f;
                ProceduralMeshUtil.CreatePart(go, "LighthouseBody",
                    ProceduralMeshUtil.CreateCylinderMesh("LHBody", 3.2f, 2.2f, 22f, 10),
                    whiteMat, new Vector3(0f, topY + 11f, 0f), Vector3.zero);
                ProceduralMeshUtil.CreatePart(go, "LighthouseBand",
                    ProceduralMeshUtil.CreateCylinderMesh("LHBand", 2.85f, 2.65f, 4.5f, 10),
                    redMat, new Vector3(0f, topY + 13f, 0f), Vector3.zero);
                ProceduralMeshUtil.CreatePart(go, "LighthouseCap",
                    ProceduralMeshUtil.CreateCylinderMesh("LHCap", 3.0f, 0.5f, 4.2f, 10),
                    redMat, new Vector3(0f, topY + 24f, 0f), Vector3.zero);
            }
        }

        private void SpawnCartoonCloud(Vector3 pos, float scale, Material cloudMat)
        {
            var c = new GameObject("Cloud").transform;
            c.SetParent(_worldRoot, false);
            c.localPosition = pos;
            c.localScale = Vector3.one * scale;
            ProceduralMeshUtil.CreatePart(c, "PuffC", ProceduralMeshUtil.CreateFacetedSphere("C1", new Vector3(28f, 12f, 20f), 8, 5), cloudMat, Vector3.zero, Vector3.zero);
            ProceduralMeshUtil.CreatePart(c, "PuffL", ProceduralMeshUtil.CreateFacetedSphere("C2", new Vector3(19f, 9f, 15f), 8, 5), cloudMat, new Vector3(-22f, -2f, 4f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(c, "PuffR", ProceduralMeshUtil.CreateFacetedSphere("C3", new Vector3(21f, 10f, 16f), 8, 5), cloudMat, new Vector3(23f, -1f, -3f), Vector3.zero);
        }

        private void RebuildMissionWaypoints()
        {
            ClearMissionWaypoints();
            if (Missions == null || Missions.Waypoints == null) return;

            var rootGo = new GameObject("MissionWaypointsRoot");
            _waypointsRoot = rootGo.transform;

            bool hasImportedRing = Resources.Load<GameObject>("Art/Aircraft_SkyRing") != null;
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Standard");

            for (int i = 0; i < Missions.Waypoints.Count; i++)
            {
                MissionWaypoint wp = Missions.Waypoints[i];
                var wpGo = new GameObject("Waypoint_" + i);
                wpGo.transform.SetParent(_waypointsRoot, false);
                wpGo.transform.position = new Vector3(wp.X, wp.Y, wp.Z);
                wpGo.transform.rotation = Quaternion.Euler(0f, wp.FacingYawDeg, 0f);

                var mat = new Material(unlit);
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 1f);
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetFloat("_Cull", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.renderQueue = 3070;

                Transform spinPart;
                if (hasImportedRing)
                {
                    var spawned = CampusArt.Spawn("Aircraft_SkyRing", wpGo.transform);
                    // Scale imported sky ring cleanly to match mission waypoint radius (assuming nominal ~12m radius prefab)
                    float scaleFactor = Mathf.Clamp(wp.Radius / 12f, 0.75f, 2.6f);
                    spawned.transform.localScale = Vector3.one * scaleFactor;
                    spinPart = spawned.transform;
                }
                else
                {
                    var ringGo = new GameObject("SkyRingMesh");
                    ringGo.transform.SetParent(wpGo.transform, false);
                    ringGo.AddComponent<MeshFilter>().sharedMesh = CreateTorusRingMesh("SkyRing_" + i, wp.Radius, wp.IsRing ? 1.35f : 1.85f, 24);
                    var mr = ringGo.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    spinPart = ringGo.transform;

                    if (!wp.IsRing)
                    {
                        // Vertical light pillar for large navigational checkpoints (Mission B)
                        var pillar = new GameObject("BeaconColumn");
                        pillar.transform.SetParent(wpGo.transform, false);
                        pillar.transform.localPosition = new Vector3(0f, -wp.Y * 0.5f, 0f);
                        pillar.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshUtil.CreateCylinderMesh("BeaconCyl", 1.8f, 1.8f, wp.Y, 10);
                        var pmr = pillar.AddComponent<MeshRenderer>();
                        pmr.sharedMaterial = mat;
                        pmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        pmr.receiveShadows = false;
                    }
                }

                _waypointVisuals.Add(new WaypointVisual
                {
                    Root = wpGo,
                    SpinPart = spinPart,
                    Renderers = wpGo.GetComponentsInChildren<Renderer>(true),
                    DynamicMat = mat,
                    IsRing = wp.IsRing,
                });
            }

            AnimateMissionWaypoints(0.016f);
        }

        private void AnimateMissionWaypoints(float dt)
        {
            if (Missions == null) return;
            for (int i = 0; i < _waypointVisuals.Count && i < Missions.Waypoints.Count; i++)
            {
                var vis = _waypointVisuals[i];
                var wp = Missions.Waypoints[i];
                if (vis.Root == null) continue;

                if (wp.Passed)
                {
                    vis.Root.SetActive(false);
                    continue;
                }

                bool isActive = (i == Missions.ActiveWaypointIndex);
                vis.Root.SetActive(true);

                float pulse = isActive ? (1.0f + Mathf.Sin(Time.time * 4.5f) * 0.06f) : 0.88f;
                vis.Root.transform.localScale = Vector3.one * pulse;
                if (vis.SpinPart != null)
                {
                    vis.SpinPart.Rotate(0f, 0f, (isActive ? 42f : 16f) * dt, Space.Self);
                }

                if (vis.DynamicMat != null)
                {
                    Color col = isActive
                        ? new Color(1.55f, 1.18f, 0.18f, 0.96f)
                        : (vis.IsRing ? new Color(0.28f, 0.92f, 1.25f, 0.56f) : new Color(0.22f, 1.15f, 0.85f, 0.50f));
                    vis.DynamicMat.SetColor("_BaseColor", col);
                    vis.DynamicMat.color = col;
                }
            }
        }

        private void ClearMissionWaypoints()
        {
            for (int i = 0; i < _waypointVisuals.Count; i++)
            {
                if (_waypointVisuals[i].DynamicMat != null) Destroy(_waypointVisuals[i].DynamicMat);
                if (_waypointVisuals[i].Root != null) Destroy(_waypointVisuals[i].Root);
            }
            _waypointVisuals.Clear();
            if (_waypointsRoot != null) { Destroy(_waypointsRoot.gameObject); _waypointsRoot = null; }
        }

        private static Mesh CreateTorusRingMesh(string name, float majorR, float minorR, int segs)
        {
            const int tubeSegs = 8;
            var verts = new List<Vector3>(segs * tubeSegs);
            var tris = new List<int>(segs * tubeSegs * 6);

            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);
                // Ring lies in XY plane so aircraft flies straight along local +Z through the hole!
                Vector3 center = new Vector3(ca * majorR, sa * majorR, 0f);
                Vector3 radial = new Vector3(ca, sa, 0f);

                for (int j = 0; j < tubeSegs; j++)
                {
                    float b = j * Mathf.PI * 2f / tubeSegs;
                    Vector3 p = center + radial * (Mathf.Cos(b) * minorR) + Vector3.forward * (Mathf.Sin(b) * minorR);
                    verts.Add(p);
                }
            }

            for (int i = 0; i < segs; i++)
            {
                int ni = (i + 1) % segs;
                for (int j = 0; j < tubeSegs; j++)
                {
                    int nj = (j + 1) % tubeSegs;
                    int v00 = i * tubeSegs + j;
                    int v10 = ni * tubeSegs + j;
                    int v11 = ni * tubeSegs + nj;
                    int v01 = i * tubeSegs + nj;
                    tris.Add(v00); tris.Add(v10); tris.Add(v11);
                    tris.Add(v00); tris.Add(v11); tris.Add(v01);
                }
            }

            return ProceduralMeshUtil.BuildFlatShadedMesh(name, verts, tris);
        }

        private void OnDestroy()
        {
            ClearMissionWaypoints();
        }
    }
}
