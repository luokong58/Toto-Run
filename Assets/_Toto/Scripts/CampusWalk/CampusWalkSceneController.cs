// Toto 快跑 V2.2 - Campus Walk Scene Coordinator (open-campus hub triggering Checkpoint Hong Quan Bosses & Campus Badminton Activities with exact position restoration!).
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class CampusWalkSceneController : MonoBehaviour
    {
        public string overrideMapId = "";

        public CampusMapData ActiveMap { get; private set; }
        public MapDefinition ActiveMapDef { get; private set; }
        public CampusWalkController WalkPlayer { get; private set; }
        public CampusWalkCamera WalkCamera { get; private set; }
        public LandmarkExplorationSystem Exploration { get; private set; }
        public CampusMapNavigator Navigator { get; private set; }
        public PhotoModeController PhotoMode { get; private set; }
        public CampusWalkUIController WalkUI { get; private set; }
        public CampusInteriorStreamingSystem Interiors {get;private set;}
        public TotoCareerSystem Career { get; private set; }
        public bool IsPaused { get; private set; }

        private GameSession _session;

        private void Start()
        {
            _session = GameSession.EnsureExists();
            string mapId = !string.IsNullOrEmpty(overrideMapId)
                ? overrideMapId
                : (_session.SelectedMap != null ? _session.SelectedMap.mapId : "ZHKU_HAIZHU");
            ActiveMapDef = _session.FindMap(mapId) ?? _session.SelectedMap;
            ActiveMap = _session.GetMapData(mapId);

            // 1. Build full detailed 3D campus world (with solid building & boundary colliders!)
            var worldGo = new GameObject("CampusWalkWorld");
            var builder = worldGo.AddComponent<CampusBlockoutBuilder>();
            builder.Build(ActiveMap, false);

            var groundColliderGo = new GameObject("WalkableGroundCollider");
            groundColliderGo.transform.SetParent(worldGo.transform, false);
            groundColliderGo.transform.position = new Vector3(0f, -0.5f, 0f);
            var gc = groundColliderGo.AddComponent<BoxCollider>();
            gc.size = new Vector3(4200f, 1.0f, 4200f);

            // 2. Restore exact pre-activity campus position when returning from Badminton / Hong Quan Boss!
            Vector3 spawnPos = Vector3.zero;
            float spawnYaw = 0f;
            string returnToast = "";
            bool showCampusCompleted = false;
            bool restored = _session.CampusActivities != null &&
                _session.CampusActivities.ConsumeReturnForMap(ActiveMap.CampusId, out spawnPos, out spawnYaw, out returnToast, out showCampusCompleted);
            if (!restored)
                ResolveWalkSpawn(out spawnPos, out spawnYaw);

            // 3. Spawn Toto with dedicated CampusWalkController (separate from Runner!) & bind unified TotoCareerSystem (Default campus clothes)
            var playerGo = new GameObject("TotoWalkPlayer");
            WalkPlayer = playerGo.AddComponent<CampusWalkController>();
            WalkPlayer.Initialize(ActiveMap, _session.Save.Data.SelectedCharacter, spawnPos, spawnYaw, _session.Audio);
            Career = playerGo.AddComponent<TotoCareerSystem>();
            Career.BindToToto(WalkPlayer.Rig, CareerRole.Default, false);

            // 4. Third-person / First-person Walk Camera + URP Sunlit Lighting
            var cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            CampusLight.Day(cam);
            cam.farClipPlane = 750f;
            WalkCamera = cam.GetComponent<CampusWalkCamera>();
            if (WalkCamera == null) WalkCamera = cam.gameObject.AddComponent<CampusWalkCamera>();
            WalkCamera.Initialize(WalkPlayer.transform, spawnYaw, _session.Save.Data.Settings);

            // 5. Checkpoints, Boss Configs, Badminton Activity Zone, 2D Map Navigator & Photo Mode
            var expGo = new GameObject("LandmarkExploration");
            Exploration = expGo.AddComponent<LandmarkExplorationSystem>();
            Exploration.Initialize(ActiveMap, _session.Save);

            Interiors=gameObject.AddComponent<CampusInteriorStreamingSystem>();
            Interiors.Bind(this,worldGo.transform,spawnPos);
            Navigator = new CampusMapNavigator();
            Navigator.BuildTexture(ActiveMap, 512);

            PhotoMode = gameObject.AddComponent<PhotoModeController>();
            PhotoMode.Initialize(cam, WalkPlayer, WalkCamera, ActiveMap.CampusId);

            // 6. Walk HUD & Activity Modals (Checkpoints/Boss, Badminton, Pilot Flight & Police Patrol)
            var uiGo = new GameObject("CampusWalkUI");
            WalkUI = uiGo.AddComponent<CampusWalkUIController>();
            WalkUI.Initialize(_session, ActiveMap, Exploration, Navigator, PhotoMode,
                TogglePause, ResumeWalk, SwitchToRunnerMode, ReturnToMenu, ToggleFullMap, TogglePhotoMode,
                TriggerInteract, EnterCheckpointBoss, EnterBadmintonActivity, EnterPilotActivity, EnterPoliceActivity);

            if (!string.IsNullOrEmpty(returnToast))
                WalkUI.ShowToast(returnToast);
            if (showCampusCompleted)
                WalkUI.ShowCampusCompletedBanner(ActiveMap.Name, Exploration.TotalCount);

            _session.Audio.SetBgmPaused(false);
            _session.Audio.PlayBgm("bgm_campus_loop");
        }

        private void ResolveWalkSpawn(out Vector3 pos, out float yaw)
        {
            if (ActiveMap != null && ActiveMap.Path != null && ActiveMap.Path.Length > 5.0)
            {
                ActiveMap.Path.Sample(6.0, out Vec2 p, out Vec2 t);
                pos = new Vector3((float)p.X, 0.1f, (float)p.Z);
                yaw = Mathf.Atan2((float)t.X, (float)t.Z) * Mathf.Rad2Deg;
                return;
            }
            if (ActiveMapDef != null)
            {
                pos = ActiveMapDef.walkSpawnPoint;
                yaw = ActiveMapDef.walkSpawnYaw;
                return;
            }
            pos = new Vector3(0f, 0.1f, 0f);
            yaw = 0f;
        }

        private void Update()
        {
            if (WalkPlayer == null || WalkCamera == null) return;
            PollHotkeys();

            bool overlayBlocks = IsPaused || Interiors.DirectoryOpen || (WalkUI != null && WalkUI.IsAnyOverlayOpen);
            WalkPlayer.MovementLocked = overlayBlocks || (PhotoMode != null && PhotoMode.IsActive);
            WalkCamera.inputBlocked = overlayBlocks;

            float dt = Time.deltaTime;
            if (!IsPaused)
            {
                WalkPlayer.TickMovement(WalkCamera.transform, dt);
                Interiors.Stream(WalkPlayer.transform.position,dt);
                WalkCamera.TickCamera(dt, _session.Save.Data.Settings);
                if (Exploration != null) Exploration.TickExploration(WalkPlayer.transform.position, dt);
            }
            if (WalkUI != null) WalkUI.UpdateUi(WalkPlayer, WalkCamera, Time.unscaledDeltaTime);
            Interiors.ShowHud();
        }

        private void PollHotkeys()
        {
            if(Interiors.DirectoryOpen)
            {
                if(KeyPressed(KeyCode.Escape)||KeyPressed(KeyCode.I))Interiors.HandleKey(KeyCode.I);
                return;
            }
            if(!IsPaused && !WalkUI.IsAnyOverlayOpen && !PhotoMode.IsActive)
            {
                if(KeyPressed(KeyCode.I)){Interiors.HandleKey(KeyCode.I);return;}
                if(KeyPressed(KeyCode.E) && Interiors.HandleKey(KeyCode.E))return;
            }
            if (KeyPressed(KeyCode.Escape))
            {
                if (PhotoMode != null && PhotoMode.IsActive) { TogglePhotoMode(); return; }
                if (WalkUI != null && (WalkUI.IsInfoModalOpen || WalkUI.IsBadmintonModalOpen || WalkUI.IsPilotModalOpen || WalkUI.IsPoliceModalOpen || WalkUI.IsCompletedBannerOpen))
                {
                    WalkUI.CloseActiveModals();
                    return;
                }
                if (WalkUI != null && WalkUI.IsFullMapOpen) { WalkUI.SetFullMapOpen(false); return; }
                TogglePause();
                return;
            }
            if (IsPaused) return;

            if (KeyPressed(KeyCode.P)) { TogglePhotoMode(); return; }
            if (PhotoMode != null && PhotoMode.IsActive)
            {
                if (KeyPressed(KeyCode.Space) || KeyPressed(KeyCode.Return)) WalkUI?.TriggerCapturePhoto();
                return;
            }
            if (KeyPressed(KeyCode.M)) { ToggleFullMap(); return; }
            if (KeyPressed(KeyCode.C) && !WalkUI.IsAnyOverlayOpen)
            {
                WalkCamera.TogglePerspective(WalkPlayer);
                WalkUI.ShowToast(WalkCamera.isFirstPerson ? "已切换：第一人称视角" : "已切换：第三人称跟随视角");
            }
            if (KeyPressed(KeyCode.F))
            {
                if (WalkUI.IsInfoModalOpen || WalkUI.IsBadmintonModalOpen || WalkUI.IsPilotModalOpen || WalkUI.IsPoliceModalOpen || WalkUI.IsCompletedBannerOpen)
                    WalkUI.CloseActiveModals();
                else
                    TriggerInteract();
            }
        }

        public void TriggerInteract()
        {
            if (Exploration == null || WalkPlayer == null || WalkUI == null) return;
            // Priority 1: Campus Badminton Activity Zone
            if (Exploration.NearbyBadmintonZone != null)
            {
                WalkPlayer.TriggerInteract();
                _session.Audio.PlaySfx("sfx_ui_click");
                WalkUI.ShowBadmintonEntryModal(Exploration.NearbyBadmintonZone);
                return;
            }
            // Priority 2: Campus Pilot Flight Experience Hub
            if (Exploration.NearbyPilotZone != null)
            {
                WalkPlayer.TriggerInteract();
                _session.Audio.PlaySfx("sfx_ui_click");
                WalkUI.ShowPilotEntryModal(Exploration.NearbyPilotZone);
                return;
            }
            // Priority 3: Campus Police Patrol & Arrest Training Center
            if (Exploration.NearbyPoliceZone != null)
            {
                WalkPlayer.TriggerInteract();
                _session.Audio.PlaySfx("sfx_ui_click");
                WalkUI.ShowPoliceEntryModal(Exploration.NearbyPoliceZone);
                return;
            }
            // Priority 4: Campus Landmark Checkpoint + Hong Quan Boss Challenge
            TriggerCheckIn();
        }

        public void TriggerCheckIn()
        {
            if (Exploration == null || WalkPlayer == null || WalkUI == null) return;
            ExplorationPoint pt;
            bool newly;
            if (Exploration.TryCheckInNearby(out pt, out newly))
            {
                WalkPlayer.TriggerInteract();
                _session.Audio.PlaySfx(newly ? "sfx_special" : "sfx_ui_click", 0.85f);
                WalkUI.ShowLandmarkModal(pt, newly);
                if (newly) WalkUI.ShowToast("★ 打卡成功：" + pt.Name + "（发现守关牛头人！）");
            }
            else
            {
                WalkUI.ShowToast("附近暂无打卡点或活动区，按 [M] 打开校园地图导航前往！");
            }
        }

        public void EnterCheckpointBoss(CheckpointDefinition cp)
        {
            if (cp == null || WalkPlayer == null || _session == null || _session.CampusActivities == null) return;
            _session.Audio.PlaySfx("sfx_ui_start");
            _session.Save.MarkBossChallenged(ActiveMap.CampusId, cp.CheckpointId);
            string walkScene = SceneManager.GetActiveScene().name;
            _session.CampusActivities.EnterBossFromCheckpoint(
                ActiveMap.CampusId, walkScene,
                WalkPlayer.transform.position, WalkPlayer.transform.eulerAngles.y,
                cp, Exploration != null ? Exploration.TotalCount : 1);
        }

        public void EnterBadmintonActivity(int difficulty)
        {
            if (WalkPlayer == null || _session == null || _session.CampusActivities == null) return;
            _session.Audio.PlaySfx("sfx_ui_start");
            string walkScene = SceneManager.GetActiveScene().name;
            _session.CampusActivities.EnterBadmintonFromWalk(
                ActiveMap.CampusId, walkScene,
                WalkPlayer.transform.position, WalkPlayer.transform.eulerAngles.y,
                difficulty, Exploration != null ? Exploration.BadmintonZone : null);
        }

        public void EnterPilotActivity(int missionIdx, bool assistMode, string aircraftId)
        {
            if (WalkPlayer == null || _session == null || _session.CampusActivities == null) return;
            _session.Audio.PlaySfx("sfx_ui_start");
            string walkScene = SceneManager.GetActiveScene().name;
            _session.CampusActivities.EnterPilotFromWalk(
                ActiveMap.CampusId, walkScene,
                WalkPlayer.transform.position, WalkPlayer.transform.eulerAngles.y,
                missionIdx, assistMode, aircraftId, Exploration != null ? Exploration.PilotZone : null);
        }

        public void EnterPoliceActivity(int missionIdx)
        {
            if (WalkPlayer == null || _session == null || _session.CampusActivities == null) return;
            _session.Audio.PlaySfx("sfx_ui_start");
            string walkScene = SceneManager.GetActiveScene().name;
            _session.CampusActivities.EnterPoliceFromWalk(
                ActiveMap.CampusId, walkScene,
                WalkPlayer.transform.position, WalkPlayer.transform.eulerAngles.y,
                missionIdx, Exploration != null ? Exploration.PoliceZone : null);
        }

        public void ToggleFullMap()
        {
            if (WalkUI == null) return;
            if (PhotoMode != null && PhotoMode.IsActive) TogglePhotoMode();
            WalkUI.SetFullMapOpen(!WalkUI.IsFullMapOpen);
            _session.Audio.PlaySfx("sfx_ui_click");
        }

        public void TogglePhotoMode()
        {
            if (PhotoMode == null || WalkUI == null) return;
            bool next = !PhotoMode.IsActive;
            PhotoMode.SetPhotoMode(next);
            if (Exploration) Exploration.gameObject.SetActive(!next);
            WalkUI.SetPhotoModeUi(next);
            _session.Audio.PlaySfx("sfx_ui_click");
        }

        public void TogglePause()
        {
            if (IsPaused) ResumeWalk();
            else
            {
                IsPaused = true;
                Time.timeScale = 0f;
                _session.Audio.SetBgmPaused(true);
                WalkUI?.SetPauseOpen(true);
            }
        }

        public void ResumeWalk()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            _session.Audio.SetBgmPaused(false);
            WalkUI?.SetPauseOpen(false);
        }

        public void SwitchToRunnerMode()
        {
            Time.timeScale = 1f;
            _session.Audio.SetBgmPaused(false);
            if (_session.CampusActivities != null) _session.CampusActivities.ClearReturnContext();
            if (ActiveMapDef != null) _session.SelectMap(ActiveMapDef.mapId);
            _session.StartGameplay(false);
        }

        public void ReturnToMenu()
        {
            Time.timeScale = 1f;
            _session.Audio.SetBgmPaused(false);
            _session.LoadMainMenu();
        }

        private static bool KeyPressed(KeyCode kc)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                switch (kc)
                {
                    case KeyCode.I: return kb.iKey.wasPressedThisFrame;
                    case KeyCode.E: return kb.eKey.wasPressedThisFrame;
                    case KeyCode.Escape: return kb.escapeKey.wasPressedThisFrame;
                    case KeyCode.M: return kb.mKey.wasPressedThisFrame;
                    case KeyCode.P: return kb.pKey.wasPressedThisFrame;
                    case KeyCode.C: return kb.cKey.wasPressedThisFrame;
                    case KeyCode.F: return kb.fKey.wasPressedThisFrame;
                    case KeyCode.Space: return kb.spaceKey.wasPressedThisFrame;
                    case KeyCode.Return: return kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
                }
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(kc);
#else
            return false;
#endif
        }
    }
}
