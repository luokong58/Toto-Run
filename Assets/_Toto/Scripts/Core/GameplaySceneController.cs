// Toto 快跑 - Main gameplay scene coordinator (11_HaizhuCampus_Gameplay & 90_TestTrack).
using System;
using UnityEngine;
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class GameplaySceneController : MonoBehaviour
    {
        public bool forceTestTrack = false;
        public string overrideMapId = ""; // e.g. "ZHKU_HAIZHU" or "JiedongNo1HighSchool"
        public int fixedSeed = 0; // 0 = random per run, non-zero = deterministic replay seed

        public RunSimulation Simulation { get; private set; }
        public CampusMapData ActiveMap { get; private set; }

        private GameSession _session;
        private CampusBlockoutBuilder _campusBuilder;
        private InfiniteTrackManager _trackManager;
        private TotoPlayerController _player;
        private RunnerCameraController _cameraCtrl;
        private GameplayUIController _ui;
        private bool _runResultSaved;

        private void Start()
        {
            _session = GameSession.EnsureExists();
            if (forceTestTrack || _session.UseTestTrackNext)
                ActiveMap = CampusMapData.CreateStraightTestTrack(2000.0);
            else if (!string.IsNullOrEmpty(overrideMapId))
                ActiveMap = _session.GetMapData(overrideMapId);
            else
                ActiveMap = _session.CampusMap;



            // 1. Build real Haizhu Campus 3D world (or straight test track)
            var worldGo = new GameObject("CampusWorld");
            _campusBuilder = worldGo.AddComponent<CampusBlockoutBuilder>();
            _campusBuilder.Build(ActiveMap, false);

            // 2. Pooled track items (obstacles & cherries)
            var trackGo = new GameObject("InfiniteTrackManager");
            _trackManager = trackGo.AddComponent<InfiniteTrackManager>();
            _trackManager.Initialize();

            // 3. Player Toto character
            var playerGo = new GameObject("TotoPlayer");
            _player = playerGo.AddComponent<TotoPlayerController>();
            _player.BuildVisual(_session.Save.Data.SelectedCharacter);

            // 4. Third-person camera
            var cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            CampusLight.Day(cam);
            cam.backgroundColor = new Color(0.56f, 0.82f, 0.96f);
            cam.farClipPlane = 650f;
            _cameraCtrl = cam.GetComponent<RunnerCameraController>();
            if (_cameraCtrl == null) _cameraCtrl = cam.gameObject.AddComponent<RunnerCameraController>();

            // 5. Simulation + UI
            var runCfg = _session.CreateRunConfig();
            var mapDef = !string.IsNullOrEmpty(overrideMapId) ? _session.FindMap(overrideMapId) : _session.SelectedMap;
            if (!forceTestTrack && !_session.UseTestTrackNext && mapDef != null)
                runCfg.PoliceTheme = mapDef.isPoliceTheme;
            Simulation = new RunSimulation(runCfg, ActiveMap, ComputeSeed());
            var uiGo = new GameObject("GameplayUI");
            _ui = uiGo.AddComponent<GameplayUIController>();
            _ui.Initialize(_session, TogglePause, ResumeGame, RestartRun, ReturnToMenu);

            RestartRun();
        }

        private int ComputeSeed()
        {
            return ArtReview.Enabled ? 20261226 : fixedSeed != 0 ? fixedSeed : Environment.TickCount ^ Guid.NewGuid().GetHashCode();
        }

        public void RestartRun()
        {
            _runResultSaved = false;
            Time.timeScale = 1f;
            _trackManager.ClearAll();
            Simulation.StartRun(ComputeSeed(), _session.Save.Data.HighScore);
            _player.SyncTransform(Simulation, ActiveMap.Path, 0f, null);
            _trackManager.Sync(Simulation, ActiveMap.Path, 0f);
            _cameraCtrl.SnapToRoute(Simulation, ActiveMap.Path);
            _ui.ShowPlaying();
            _ui.ShowZoneBanner(ActiveMap.ZoneLabelAt(0.0));
            _session.Audio.SetBgmPaused(false);
            _session.Audio.StartBgm();
        }

        public void TogglePause()
        {
            if (Simulation.State == GameState.Playing)
            {
                Simulation.Pause();
                Time.timeScale = 0f;
                _session.Audio.SetBgmPaused(true);
                _ui.ShowPaused();
            }
            else if (Simulation.State == GameState.Paused)
            {
                ResumeGame();
            }
        }

        public void ResumeGame()
        {
            if (Simulation.State != GameState.Paused) return;
            Simulation.Resume();
            Time.timeScale = 1f;
            _session.Audio.SetBgmPaused(false);
            _ui.ShowPlaying();
        }

        public void ReturnToMenu()
        {
            Time.timeScale = 1f;
            _session.Audio.SetBgmPaused(false);
            _session.LoadMainMenu();
        }

        private void Update()
        {
            if (Simulation == null) return;

            bool grounded=Simulation.Player.IsGrounded;
            _player.PollInput(Simulation, RestartRun, TogglePause);
            if(grounded&&!Simulation.Player.IsGrounded)_cameraCtrl.Lift();

            float dt = Time.deltaTime;
            if (Simulation.State == GameState.Playing)
            {
                Simulation.Step(dt);
                ProcessSimEvents();
            }

            _player.SyncTransform(Simulation, ActiveMap.Path, dt, _session.Audio);
            _trackManager.Sync(Simulation, ActiveMap.Path, dt);
            if (Simulation.State != GameState.Paused)
                _cameraCtrl.UpdateCamera(Simulation, ActiveMap.Path, dt);
            _ui.UpdateHud(Simulation, dt);
        }

        private void ProcessSimEvents()
        {
            for (int i = 0; i < Simulation.Events.Count; i++)
            {
                var ev = Simulation.Events[i];
                _session.Audio.PlaySimEvent(ev.Kind);
                switch (ev.Kind)
                {
                    case SimEventKind.Jumped: _cameraCtrl.Lift();break;
                    case SimEventKind.Landed: _cameraCtrl.TriggerShake(.12f,.039f);break;
                    case SimEventKind.ZoneChanged:
                        _ui.ShowZoneBanner(ActiveMap.ZoneLabelAt(Simulation.Distance));
                        break;
                    case SimEventKind.ShieldBlockedHit:
                        _cameraCtrl.TriggerShake(0.2f, 0.077f);
                        break;
                    case SimEventKind.GameOver:
                        _cameraCtrl.TriggerShake(0.24f, 0.115f);
                        OnRunEnded();
                        break;
                }
            }
        }

        private void OnRunEnded()
        {
            if (_runResultSaved) return;
            _runResultSaved = true;
            bool newRec = _session.Save.RecordRun(
                Simulation.Score,
                Simulation.Distance,
                Simulation.Cherries,
                Simulation.Badges,
                Simulation.Specials,
                Simulation.HiddenEggs,
                ActiveMap != null ? ActiveMap.CampusId : null);
            if (newRec) Simulation.Player.SetCelebrate();
            string mapName = ActiveMap != null && !string.IsNullOrEmpty(ActiveMap.Name) ? ActiveMap.Name : "校园";
            _ui.ShowGameOver(Simulation, _session.Save.Data, newRec, mapName);
        }
    }
}
