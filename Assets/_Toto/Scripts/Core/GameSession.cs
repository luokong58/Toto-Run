// Toto 快跑 V2.1 - Persistent GameSession singleton (Save v4, 6-map MapRegistry, unified ActivityManager, audio, settings).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class GameSession : MonoBehaviour
    {
        public static GameSession Instance { get; private set; }

        public SaveManager Save { get; private set; }
        public MapRegistry Registry { get; private set; }
        public ActivityManager Activities { get; private set; }
        public CampusActivityManager CampusActivities { get; private set; }
        public CampusMapData CampusMap { get { return GetMapData(SelectedMap != null ? SelectedMap.mapId : "ZHKU_HAIZHU"); } }
        public AudioManager Audio { get; private set; }
        public CampusGameConfigSO ConfigAsset { get; private set; }
        public bool UseTestTrackNext { get; set; }
        public PlayModeKind SelectedPlayMode { get; set; }

        public IReadOnlyList<MapDefinition> Maps { get { return Registry != null ? Registry.All : Array.Empty<MapDefinition>(); } }
        public MapDefinition SelectedMap
        {
            get
            {
                string id = Save != null ? Save.Data.SelectedMapId : "ZHKU_HAIZHU";
                return FindMap(id) ?? (Maps.Count > 0 ? Maps[0] : null);
            }
        }

        public static GameSession EnsureExists()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("TotoGameSession");
            return go.AddComponent<GameSession>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // 1. Initialize persistent JSON save strictly in Application.persistentDataPath
            Save = new SaveManager(ArtReview.Enabled || CampusInteriorStreamingSystem.Review || Array.IndexOf(Environment.GetCommandLineArgs(),"-runTests")>=0
                ? System.IO.Path.Combine(Application.temporaryCachePath, "TotoQA", Guid.NewGuid().ToString("N"))
                : Application.persistentDataPath);
            Save.Load();

            // 2. Load ScriptableObject tuning if available
            ConfigAsset = Resources.Load<CampusGameConfigSO>("CampusGameConfig");

            // 3. Load unified 6-campus MapRegistry + decoupled ActivityManager
            Registry = new MapRegistry();
            Registry.LoadAll(Save);
            GetMapData(SelectedMap != null ? SelectedMap.mapId : "ZHKU_HAIZHU");

            Activities = new ActivityManager();
            Activities.LoadAll();
            CampusActivities = new CampusActivityManager();

            // 4. Audio Manager & Settings
            Audio = gameObject.AddComponent<AudioManager>();
            ApplyAllSettings();
            Audio.StartBgm();
        }

        public MapDefinition FindMap(string mapId)
        {
            return Registry != null ? Registry.Find(mapId) : null;
        }

        public List<MapDefinition> GetMapsByCategory(string category)
        {
            return Registry != null ? Registry.ByCategory(category) : new List<MapDefinition>();
        }

        public bool SelectMap(string mapId)
        {
            var def = FindMap(mapId);
            if (def == null || Save == null) return false;
            return Save.SelectMap(def.mapId);
        }

        public bool TryUnlockMap(string mapId)
        {
            var def = FindMap(mapId);
            if (def == null || Save == null) return false;
            return Save.TryUnlockMap(def.mapId, def.unlockCherryCost);
        }

        public CampusMapData GetMapData(string mapId)
        {
            return Registry != null ? Registry.GetMapData(mapId) : CampusMapData.CreateStraightTestTrack();
        }

        public RunConfig CreateRunConfig()
        {
            bool tut = Save != null && Save.Data.Settings.TutorialEnabled;
            if (ConfigAsset != null) return ConfigAsset.ToRunConfig(tut);
            return new RunConfig { Tutorial = tut };
        }

        public void ApplyAllSettings()
        {
            if (Save == null) return;
            var s = Save.Data.Settings;
            RunnerCameraController.ShakeEnabled = s.CameraShakeEnabled;
            if (Audio != null) Audio.ApplySettings(s);
            if (QualitySettings.names != null && QualitySettings.names.Length > 0)
            {
                int q = Mathf.Clamp(s.QualityLevel, 0, QualitySettings.names.Length - 1);
                QualitySettings.SetQualityLevel(Mathf.Min(q + 1, QualitySettings.names.Length - 1), true);
                CampusLight.Quality(q);
            }
            if (!Application.isBatchMode && !ArtReview.Enabled && !CampusInteriorStreamingSystem.Review)
            {
                Screen.SetResolution(s.ResolutionWidth, s.ResolutionHeight, s.Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            }
        }

        public void SaveAndApplySettings()
        {
            if (Save != null) Save.Save();
            ApplyAllSettings();
        }

        public void LoadMainMenu()
        {
            Time.timeScale = 1f;
            if (CampusActivities != null) CampusActivities.ClearReturnContext();
            if (Audio != null) { Audio.SetBgmPaused(false); Audio.PlayBgm("bgm_campus_loop"); }
            SceneManager.LoadScene("01_MainMenu");
        }

        public void StartGameplay(bool testTrack = false)
        {
            Time.timeScale = 1f;
            UseTestTrackNext = testTrack;
            SelectedPlayMode = PlayModeKind.Runner;
            string sceneName = testTrack ? "90_TestTrack" : Registry.ResolveSceneName(SelectedMap, PlayModeKind.Runner);
            SceneManager.LoadScene(sceneName);
        }

        public void StartCampusWalk(string mapIdOverride = null)
        {
            Time.timeScale = 1f;
            UseTestTrackNext = false;
            SelectedPlayMode = PlayModeKind.CampusWalk;
            if (!string.IsNullOrEmpty(mapIdOverride)) SelectMap(mapIdOverride);
            string sceneName = Registry.ResolveSceneName(SelectedMap, PlayModeKind.CampusWalk);
            SceneManager.LoadScene(sceneName);
        }

        public void StartSelectedMode()
        {
            if (SelectedPlayMode == PlayModeKind.CampusWalk) StartCampusWalk();
            else StartGameplay(false);
        }

        public void StartBadminton(int difficulty = -1)
        {
            if (Activities == null) return;
            if (difficulty >= 0) Activities.SelectedBadmintonDifficulty = difficulty;
            Activities.Launch(ActivityKind.Badminton);
        }

        public void StartHongQuan()
        {
            if (Activities == null) return;
            Activities.Launch(ActivityKind.HongQuan);
        }

        public void QuitGame()
        {
            if (Save != null) Save.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
