// Toto 快跑 V2.2 - Automated standalone Win64 visual QA & 1080p performance benchmark (-totoReview).
// Verifies 2-Mode Home (no top-level Badminton/HongQuan buttons), 7-Campus Selector (including Zhongkai Baiyun),
// Campus Walk -> Checkpoint Check-In -> Hong Quan Boss Arena -> Exact Return-to-Walk,
// Campus Walk -> Badminton Activity Zone -> Badminton Arena -> Exact Return-to-Walk,
// Runner Mode on all 7 Campuses, and 1080p High RTX 4070 benchmark.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.UI;
using Toto.Sim;

namespace Toto.Runtime
{
    // Only enabled by an explicit local QA launch (-totoReview). Never touches the player's save file.
    public sealed class ArtReview : MonoBehaviour
    {
        public static readonly bool Enabled = Environment.GetCommandLineArgs().Contains("-totoReview");
        string output;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            if (!Enabled) return;
            var self = new GameObject("ArtReview");
            DontDestroyOnLoad(self);
            self.AddComponent<ArtReview>();
        }

        static void Click(string name)
        {
            var go = GameObject.Find(name);
            if (!go) throw new InvalidOperationException("ArtReview missing UI button: " + name);
            go.GetComponent<Button>().onClick.Invoke();
        }

        RenderTexture target;
        Camera reviewCamera;
        Texture2D fence;

        [System.Runtime.InteropServices.DllImport("TotoGpuClock")]
        static extern IntPtr GetTimestampEvent();
        [System.Runtime.InteropServices.DllImport("TotoGpuClock")]
        static extern double LastGpuMilliseconds();
        IntPtr clockEvent;

        void LateUpdate()
        {
            if (!target) return;
            if (!reviewCamera)
            {
                reviewCamera = Camera.main;
                if (!reviewCamera) return;
                reviewCamera.enabled = false;
                reviewCamera.targetTexture = target;
                foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = reviewCamera;
                    canvas.planeDistance = 0.4f;
                }
            }
            Canvas.ForceUpdateCanvases();
            if (clockEvent != IntPtr.Zero) GL.IssuePluginEvent(clockEvent, 0);
            reviewCamera.Render();
            if (clockEvent != IntPtr.Zero) GL.IssuePluginEvent(clockEvent, 1);
            if (!fence) fence = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            RenderTexture.active = target;
            fence.ReadPixels(new Rect(960, 540, 1, 1), 0, 0, false);
            RenderTexture.active = null;
        }

        IEnumerator Shot(string label)
        {
            yield return new WaitForEndOfFrame();
            var tex = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            RenderTexture.active = target;
            tex.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(output, label + ".png"), tex.EncodeToPNG());
            Destroy(tex);
            Debug.Log("Review captured " + label);
            yield return null;
        }

        IEnumerator ReturnToMainMenuFromRunner(GameplaySceneController gp)
        {
            gp.ReturnToMenu();
            yield return new WaitUntil(() => GameObject.Find("BtnStart") != null);
            reviewCamera = null;
            yield return new WaitForSecondsRealtime(0.45f);
        }

        IEnumerator ReturnToMainMenuFromWalk(CampusWalkSceneController walk)
        {
            walk.ReturnToMenu();
            yield return new WaitUntil(() => GameObject.Find("BtnStart") != null);
            reviewCamera = null;
            yield return new WaitForSecondsRealtime(0.45f);
        }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            output = Path.GetFullPath(Path.Combine(Application.dataPath, "../Review"));
            Directory.CreateDirectory(output);

            yield return new WaitUntil(() => GameObject.Find("BtnStart") != null);
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Direct3D11)
                clockEvent = GetTimestampEvent();
            target = new RenderTexture(1920, 1080, 24) { antiAliasing = 2 };
            target.Create();

            // 1. V2.4 Strictly Two-Mode Home Screen (Runner + Campus Walk ONLY; verify NO standalone Pilot/Police/Badminton/HongQuan!)
            yield return new WaitForSecondsRealtime(1.1f);
            if (GameObject.Find("BtnBadminton") != null || GameObject.Find("BtnHongQuan") != null ||
                GameObject.Find("BtnPilot") != null || GameObject.Find("BtnPolice") != null)
                throw new InvalidOperationException("V2.4 Architecture violation: Home screen must NOT contain standalone Pilot/Police/Badminton/HongQuan entries!");
            yield return Shot("Menu");

            // 2. Categorized 7-Campus Map Selection UI (All 7 + 仲恺双校区 showing Haizhu & Baiyun!)
            Click("BtnMaps");
            yield return new WaitForSecondsRealtime(0.35f);
            yield return Shot("MapSelect");

            Click("BtnCat_ZK");
            yield return new WaitForSecondsRealtime(0.25f);
            yield return Shot("MapSelect_ZK");

            Click("BtnSelectMap_ZhongkaiBaiyunCampus");
            yield return new WaitForSecondsRealtime(0.45f);
            Click("BtnBack");
            yield return new WaitForSecondsRealtime(0.35f);
            yield return Shot("Menu_ZhongkaiBaiyun");

            // 2b. V2.4 GDPolice Jiahe Campus Walk -> Pilot Flight Experience (Aviator Sunglasses Cockpit!) -> Exact Return -> Police Patrol & Arrest -> Exact Return!
            Click("BtnMaps");
            yield return new WaitForSecondsRealtime(0.22f);
            Click("BtnCat_All");
            yield return new WaitForSecondsRealtime(0.18f);
            Click("BtnSelectMap_GuangdongPoliceCollege_Jiahe");
            yield return new WaitForSecondsRealtime(0.30f);
            Click("BtnStartWalkMap");
            yield return new WaitUntil(() => FindFirstObjectByType<CampusWalkSceneController>() != null);
            reviewCamera = null;
            yield return new WaitForSecondsRealtime(0.85f);
            var walkGp = FindFirstObjectByType<CampusWalkSceneController>();

            // Full-Screen Map showing all 4 Campus Walk activity zones (Badminton + Pilot + Police + Checkpoints)
            walkGp.ToggleFullMap();
            yield return new WaitForSecondsRealtime(0.25f);
            yield return Shot("Walk_GDPolice_FullMap");
            walkGp.ToggleFullMap();
            yield return null;

            // 2b-i. Walk to Pilot Flight Zone -> Open Pilot Entry Modal -> Enter 82_PilotFlightActivity -> Return to EXACT spot & Default outfit!
            if (walkGp.Exploration != null && walkGp.Exploration.PilotZone != null)
            {
                Vector3 prePilotPos = walkGp.Exploration.PilotWorldPos + new Vector3(0f, 0.1f, -2.5f);
                walkGp.WalkPlayer.Teleport(prePilotPos, 18f);
                walkGp.Exploration.TickExploration(walkGp.WalkPlayer.transform.position, 0.05f);
                yield return null;
                walkGp.TriggerInteract();
                yield return new WaitForSecondsRealtime(0.30f);
                yield return Shot("Walk_PilotModal");

                Click("BtnPilotStart");
                yield return new WaitUntil(() => FindFirstObjectByType<PilotActivityController>() != null);
                reviewCamera = null;
                yield return new WaitForSecondsRealtime(0.75f);
                var pilot = FindFirstObjectByType<PilotActivityController>();
                pilot.SkipBoarding();
                yield return new WaitForSecondsRealtime(0.25f);

                // WingHero close-up proving sunglasses Toto inside the cockpit!
                pilot.SetCameraMode(AircraftCameraMode.WingHero);
                yield return new WaitForSecondsRealtime(0.35f);
                yield return Shot("Pilot_CockpitSunglassesHero");

                // 1st-person observable cockpit interior dials & yoke!
                pilot.SetCameraMode(AircraftCameraMode.Cockpit1P);
                yield return new WaitForSecondsRealtime(0.35f);
                yield return Shot("Pilot_CockpitInterior");

                // Airborne flight approaching glowing Sky Ring #1!
                pilot.Physics.ResetAirborne(0f, 44f, 185f, 0f, 38f, 0.78f, false);
                pilot.SetCameraMode(AircraftCameraMode.Chase3P);
                yield return new WaitForSecondsRealtime(0.45f);
                yield return Shot("Pilot_AirborneRings");

                pilot.TogglePause();
                yield return new WaitForSecondsRealtime(0.25f);
                yield return Shot("Pilot_Pause");
                Click("BtnReturnWalk");

                yield return new WaitUntil(() => FindFirstObjectByType<CampusWalkSceneController>() != null);
                reviewCamera = null;
                yield return new WaitForSecondsRealtime(0.75f);
                walkGp = FindFirstObjectByType<CampusWalkSceneController>();
                float pilotRetDist = Vector2.Distance(
                    new Vector2(walkGp.WalkPlayer.transform.position.x, walkGp.WalkPlayer.transform.position.z),
                    new Vector2(prePilotPos.x, prePilotPos.z));
                Debug.Log($"[ArtReview] Returned from Pilot Flight to GDPolice Walk: delta={pilotRetDist:F3}m, career={TotoCareerSystem.ActiveCareer}");
                if (pilotRetDist > 0.75f)
                    throw new InvalidOperationException("Failed exact position restore after Pilot Flight: delta=" + pilotRetDist);
                if (TotoCareerSystem.ActiveCareer != CareerRole.Default)
                    throw new InvalidOperationException("CareerRole failed to restore Default after Pilot Flight!");
            }

            // 2b-ii. Walk to Police Patrol Zone -> Open Police Entry Modal -> Enter 83_PolicePatrolActivity -> Shootout & Arrest -> Return to EXACT spot!
            if (walkGp.Exploration != null && walkGp.Exploration.PoliceZone != null)
            {
                Vector3 prePolicePos = walkGp.Exploration.PoliceWorldPos + new Vector3(0f, 0.1f, -2.5f);
                walkGp.WalkPlayer.Teleport(prePolicePos, 32f);
                walkGp.Exploration.TickExploration(walkGp.WalkPlayer.transform.position, 0.05f);
                yield return null;
                walkGp.TriggerInteract();
                yield return new WaitForSecondsRealtime(0.30f);
                yield return Shot("Walk_PoliceModal");

                Click("BtnPoliceStart");
                yield return new WaitUntil(() => FindFirstObjectByType<PoliceActivityController>() != null);
                reviewCamera = null;
                yield return new WaitForSecondsRealtime(0.75f);
                var police = FindFirstObjectByType<PoliceActivityController>();
                yield return Shot("Police_OfficerPatrolHUD");

                police.TogglePause();
                yield return new WaitForSecondsRealtime(0.25f);
                yield return Shot("Police_Pause");
                police.ResumePatrol();
                yield return new WaitForSecondsRealtime(0.15f);

                // Switch to Mission E (Armed Suspect) -> Tactical Shootout shot!
                police.SwitchMission(4);
                yield return new WaitForSecondsRealtime(0.35f);
                if (police.Suspects != null && police.Suspects.Count > 0)
                {
                    var sus = police.Suspects[0];
                    police.PlayerTransform.position = sus.WorldPos + new Vector3(0f, 0f, -8.5f);
                    police.PlayerTransform.LookAt(new Vector3(sus.WorldPos.x, 0f, sus.WorldPos.z));
                    yield return new WaitForSecondsRealtime(0.20f);
                    police.FireTacticalBlaster();
                    yield return new WaitForSecondsRealtime(0.18f);
                    yield return Shot("Police_ChaseShootout");

                    // Surrender + Close-in F Arrest + Settlement shots!
                    sus.ApplyBlasterHit(999f, Vector3.forward);
                    police.PlayerTransform.position = sus.WorldPos + new Vector3(-0.6f, 0f, -2.0f);
                    police.PlayerTransform.LookAt(new Vector3(sus.WorldPos.x, 0f, sus.WorldPos.z));
                    yield return new WaitForSecondsRealtime(0.22f);
                    yield return Shot("Police_SurrenderPrompt");
                    police.TriggerInteract();
                    yield return new WaitForSecondsRealtime(0.35f);
                    yield return Shot("Police_ArrestSuccess");
                }

                // Return to GDPolice Campus Walk cleanly (directly via Settlement BtnReturnWalk or Pause)
                if (GameObject.Find("BtnReturnWalk") != null)
                    Click("BtnReturnWalk");
                else
                    police.ReturnToCampusWalk();

                yield return new WaitUntil(() => FindFirstObjectByType<CampusWalkSceneController>() != null);
                reviewCamera = null;
                yield return new WaitForSecondsRealtime(0.75f);
                walkGp = FindFirstObjectByType<CampusWalkSceneController>();
                float policeRetDist = Vector2.Distance(
                    new Vector2(walkGp.WalkPlayer.transform.position.x, walkGp.WalkPlayer.transform.position.z),
                    new Vector2(prePolicePos.x, prePolicePos.z));
                Debug.Log($"[ArtReview] Returned from Police Patrol to GDPolice Walk: delta={policeRetDist:F3}m, career={TotoCareerSystem.ActiveCareer}");
                if (policeRetDist > 0.75f)
                    throw new InvalidOperationException("Failed exact position restore after Police Patrol: delta=" + policeRetDist);
                if (TotoCareerSystem.ActiveCareer != CareerRole.Default)
                    throw new InvalidOperationException("CareerRole failed to restore Default after Police Patrol!");
            }
            yield return ReturnToMainMenuFromWalk(walkGp);

            // Switch back to Zhongkai Baiyun before Step 3 Baiyun Walk Regression
            Click("BtnMaps");
            yield return new WaitForSecondsRealtime(0.22f);
            Click("BtnCat_ZK");
            yield return new WaitForSecondsRealtime(0.18f);
            Click("BtnSelectMap_ZhongkaiBaiyunCampus");
            yield return new WaitForSecondsRealtime(0.25f);
            Click("BtnBack");
            yield return new WaitForSecondsRealtime(0.25f);

            // 3. Zhongkai Baiyun Campus Walk Open-World Hub -> Checkpoint Hong Quan Boss -> Exact Return -> Badminton Zone -> Exact Return!
            Click("BtnWalk");
            yield return new WaitForSecondsRealtime(0.25f);
            Click("BtnStartWalkMap");
            yield return new WaitUntil(() => FindFirstObjectByType<CampusWalkSceneController>() != null);
            reviewCamera = null;
            yield return new WaitForSecondsRealtime(0.85f);
            var walkBy = FindFirstObjectByType<CampusWalkSceneController>();
            yield return Shot("Walk_Baiyun_HUD");

            // Full-Screen Map showing Checkpoints + Cyan Badminton Activity Zone!
            walkBy.ToggleFullMap();
            yield return new WaitForSecondsRealtime(0.25f);
            yield return Shot("Walk_Baiyun_FullMap");
            walkBy.ToggleFullMap();
            yield return null;

            // 3a. Walk to Checkpoint 0 -> Press F -> Capture Checkpoint + Boss Challenge Modal -> Challenge Boss -> Return to EXACT spot!
            Vector3 preBossPos = walkBy.WalkPlayer.transform.position;
            if (walkBy.Exploration != null && walkBy.Exploration.Points.Count > 0)
            {
                var pt = walkBy.Exploration.Points[0];
                preBossPos = pt.WorldPos + new Vector3(0f, 0.1f, -2.5f);
                walkBy.WalkPlayer.Teleport(preBossPos, 15f);
                walkBy.Exploration.TickExploration(walkBy.WalkPlayer.transform.position, 0.05f);
                yield return null;
                walkBy.TriggerInteract();
                yield return new WaitForSecondsRealtime(0.30f);
                yield return Shot("Walk_Baiyun_CheckpointBossModal");

                Click("BtnChallengeBoss");
                yield return new WaitUntil(() => FindFirstObjectByType<HongQuanSceneController>() != null);
                reviewCamera = null;
                yield return new WaitForSecondsRealtime(0.75f);
                var hq = FindFirstObjectByType<HongQuanSceneController>();
                hq.Sim.SetPositionsForTest(-1.6f, -1.8f, 1.4f, 1.2f);
                hq.Sim.Step(0.02f, new HQFrameInput { LightPressed = true });
                yield return new WaitForSecondsRealtime(0.22f);
                hq.Sim.Step(0.02f, new HQFrameInput { PalmPressed = true });
                yield return new WaitForSecondsRealtime(0.24f);
                yield return Shot("HongQuan_LiveCombat");
                hq.Sim.ForceBossWarning(BossAttackKind.HeavySlam);
                yield return new WaitForSecondsRealtime(0.25f);
                yield return Shot("HongQuan_BossWarning");
                hq.TogglePause();
                yield return new WaitForSecondsRealtime(0.20f);
                Click("BtnReturnWalk");

                yield return new WaitUntil(() => FindFirstObjectByType<CampusWalkSceneController>() != null);
                reviewCamera = null;
                yield return new WaitForSecondsRealtime(0.75f);
                walkBy = FindFirstObjectByType<CampusWalkSceneController>();
                float bossRetDist = Vector2.Distance(
                    new Vector2(walkBy.WalkPlayer.transform.position.x, walkBy.WalkPlayer.transform.position.z),
                    new Vector2(preBossPos.x, preBossPos.z));
                Debug.Log($"[ArtReview] Returned from Boss Arena to Baiyun Walk: delta={bossRetDist:F3}m");
                if (bossRetDist > 0.75f)
                    throw new InvalidOperationException("Failed exact position restore after Boss Arena: delta=" + bossRetDist);
                yield return Shot("Walk_Baiyun_AfterBossReturn");
            }

            // 3b. Walk to Baiyun Badminton Activity Zone -> Press F -> Capture Badminton Modal -> Enter AI Match -> Return to EXACT spot!
            if (walkBy.Exploration != null && walkBy.Exploration.BadmintonZone != null)
            {
                Vector3 preBadmPos = walkBy.Exploration.BadmintonWorldPos + new Vector3(0f, 0.1f, -2.5f);
                walkBy.WalkPlayer.Teleport(preBadmPos, 0f);
                walkBy.Exploration.TickExploration(walkBy.WalkPlayer.transform.position, 0.05f);
                yield return null;
                walkBy.TriggerInteract();
                yield return new WaitForSecondsRealtime(0.30f);
                yield return Shot("Walk_Baiyun_BadmintonModal");

                Click("BtnBadmAi");
                yield return new WaitUntil(() => FindFirstObjectByType<BadmintonSceneController>() != null);
                reviewCamera = null;
                yield return new WaitForSecondsRealtime(0.85f);
                var badm = FindFirstObjectByType<BadmintonSceneController>();
                badm.TriggerServeOrHit(ShotKind.Clear);
                yield return new WaitForSecondsRealtime(0.55f);
                yield return Shot("Badminton_LiveRally");
                badm.TogglePause();
                yield return new WaitForSecondsRealtime(0.25f);
                yield return Shot("Badminton_Pause");
                Click("BtnReturnWalk");

                yield return new WaitUntil(() => FindFirstObjectByType<CampusWalkSceneController>() != null);
                reviewCamera = null;
                yield return new WaitForSecondsRealtime(0.75f);
                walkBy = FindFirstObjectByType<CampusWalkSceneController>();
                float badmRetDist = Vector2.Distance(
                    new Vector2(walkBy.WalkPlayer.transform.position.x, walkBy.WalkPlayer.transform.position.z),
                    new Vector2(preBadmPos.x, preBadmPos.z));
                Debug.Log($"[ArtReview] Returned from Badminton Arena to Baiyun Walk: delta={badmRetDist:F3}m");
                if (badmRetDist > 0.75f)
                    throw new InvalidOperationException("Failed exact position restore after Badminton Arena: delta=" + badmRetDist);
            }
            yield return ReturnToMainMenuFromWalk(walkBy);

            // 4. Runner Mode on Zhongkai Baiyun + all 5 other campuses regression!
            var runnerShots = new[]
            {
                ("ZhongkaiBaiyunCampus", "HUD_ZhongkaiBaiyun"),
                ("GuangdongPoliceCollege_Jiahe", "HUD_GDPolice_Jiahe"),
                ("GuangdongPoliceCollege_Binjiang", "HUD_GDPolice_Binjiang"),
                ("JieyangZhenliMiddleSchool", "HUD_JieyangZhenli"),
                ("PuningChaosShiHighSchool", "HUD_PuningChaosShi"),
                ("JiedongNo1HighSchool", "HUD_JiedongNo1"),
            };
            foreach (var (mapId, shotName) in runnerShots)
            {
                Click("BtnMaps");
                yield return new WaitForSecondsRealtime(0.22f);
                Click("BtnCat_All");
                yield return new WaitForSecondsRealtime(0.18f);
                Click("BtnSelectMap_" + mapId);
                yield return new WaitForSecondsRealtime(0.30f);
                Click("BtnStartSelectedMap");
                yield return new WaitUntil(() => FindFirstObjectByType<GameplaySceneController>() != null);
                reviewCamera = null;
                yield return new WaitForSecondsRealtime(0.85f);
                var gp = FindFirstObjectByType<GameplaySceneController>();
                yield return Shot(shotName);
                if (mapId == "JiedongNo1HighSchool")
                {
                    var jHud = GameObject.Find("HUD");
                    if (jHud) jHud.SetActive(false);
                    yield return null;
                    yield return Shot("Chase_JiedongNo1");
                    if (jHud) jHud.SetActive(true);
                }
                yield return ReturnToMainMenuFromRunner(gp);
            }

            // 5. Haizhu Campus Walk regression (HUD, Check-In Boss Modal, FullMap, PhotoMode)
            Click("BtnMaps");
            yield return new WaitForSecondsRealtime(0.22f);
            Click("BtnCat_All");
            yield return new WaitForSecondsRealtime(0.18f);
            Click("BtnSelectMap_ZHKU_HAIZHU");
            yield return new WaitForSecondsRealtime(0.30f);
            Click("BtnStartWalkMap");
            yield return new WaitUntil(() => FindFirstObjectByType<CampusWalkSceneController>() != null);
            reviewCamera = null;
            yield return new WaitForSecondsRealtime(0.85f);
            var walkHz = FindFirstObjectByType<CampusWalkSceneController>();
            yield return Shot("Walk_Haizhu_HUD");

            if (walkHz.Exploration != null && walkHz.Exploration.Points.Count > 0)
            {
                var pt = walkHz.Exploration.Points[0];
                walkHz.WalkPlayer.Teleport(pt.WorldPos + new Vector3(0f, 0.1f, -2.5f), 0f);
                walkHz.Exploration.TickExploration(walkHz.WalkPlayer.transform.position, 0.05f);
                yield return null;
                walkHz.TriggerCheckIn();
                yield return new WaitForSecondsRealtime(0.30f);
                yield return Shot("Walk_Haizhu_CheckIn");
                var closeBtn = GameObject.Find("BtnCloseInfo");
                if (closeBtn) closeBtn.GetComponent<Button>().onClick.Invoke();
                yield return null;
            }

            walkHz.ToggleFullMap();
            yield return new WaitForSecondsRealtime(0.25f);
            yield return Shot("Walk_Haizhu_FullMap");
            walkHz.ToggleFullMap();
            yield return null;

            walkHz.TogglePhotoMode();
            yield return new WaitForSecondsRealtime(0.30f);
            yield return Shot("Walk_Haizhu_PhotoMode");
            walkHz.TogglePhotoMode();
            yield return ReturnToMainMenuFromWalk(walkHz);

            // 6. Character, Collection (7 Campuses + Boss Codex + Badminton Stats), and Settings panels
            foreach (string s in new[] { "Chars", "Collect", "Settings" })
            {
                Click("Btn" + s);
                yield return new WaitForSecondsRealtime(0.24f);
                yield return Shot(s);
                Click("BtnBack");
                yield return null;
            }

            // 7. Haizhu Runner full regression + 1080p RTX 4070 benchmark!
            Click("BtnStart");
            yield return new WaitForSecondsRealtime(0.22f);
            Click("BtnStartSelectedMap");
            yield return new WaitUntil(() => FindFirstObjectByType<GameplaySceneController>() != null);
            reviewCamera = null;
            yield return new WaitForSecondsRealtime(0.67f);
            var ctrl = FindFirstObjectByType<GameplaySceneController>();
            var sim = ctrl.Simulation;
            yield return Shot("HUD");
            var hud = GameObject.Find("HUD");
            if (hud) hud.SetActive(false);
            yield return null;
            yield return Shot("Chase");
            if (hud) hud.SetActive(true);
            ctrl.TogglePause();
            yield return new WaitForSecondsRealtime(0.2f);
            yield return Shot("Pause");
            ctrl.ResumeGame();

            float start = Time.realtimeSinceStartup;
            while (sim.State == GameState.Playing && Time.realtimeSinceStartup - start < 25f) yield return null;
            if (sim.State == GameState.GameOver)
            {
                yield return new WaitForSecondsRealtime(1.7f);
                yield return Shot("Results");
            }
            ctrl.RestartRun();
            sim.PowerUps.Activate(PickupKind.Shield, sim.Config);
            sim.PowerUps.Activate(PickupKind.Magnet, sim.Config);
            sim.PowerUps.Activate(PickupKind.CherryBoost, sim.Config);
            yield return new WaitForSecondsRealtime(0.83f);
            yield return Shot("ActivePowerUps");
            ctrl.RestartRun();

            var timing = new FrameTiming[1];
            var rows = new StringBuilder("frame,ms,cpuMs,gpuMs,draws,batches,allocatedMiB,texturesMiB,metres\n");
            var dt = new List<double>(48000);
            var stats = new StringBuilder();
            stats.AppendLine(SystemInfo.operatingSystem + " / " + SystemInfo.processorType + " / RAM " + SystemInfo.systemMemorySize + " MiB");
            stats.AppendLine(SystemInfo.graphicsDeviceName + " / " + SystemInfo.graphicsMemorySize + " MiB / " + SystemInfo.graphicsDeviceType);
            stats.AppendLine(Screen.width + " x " + Screen.height + " / Unity " + Application.unityVersion + " / High / vSync off");
            for (int i = 0; i < 50; i++) yield return null;

            using (var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"))
            using (var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count"))
            {
                double begin = Time.realtimeSinceStartupAsDouble;
                double prev = begin;
                bool full = Environment.GetCommandLineArgs().Contains("-fullLap");
                while (full ? sim.Distance < ctrl.ActiveMap.Path.Length && Time.realtimeSinceStartupAsDouble - begin < 150 : Time.realtimeSinceStartupAsDouble - begin < 18)
                {
                    if (!sim.PowerUps.HasShield) sim.PowerUps.Activate(PickupKind.Shield, sim.Config);
                    FrameTimingManager.CaptureFrameTimings();
                    yield return null;
                    var now = Time.realtimeSinceStartupAsDouble;
                    dt.Add((now - prev) * 1000.0);
                    prev = now;
                    FrameTimingManager.GetLatestTimings(1, timing);
                    rows.AppendFormat(CultureInfo.InvariantCulture, "{0},{1:F4},{2:F4},{3:F4},{4},{5},{6:F2},{7:F2},{8:F2}\n",
                        dt.Count, dt.Last(),
                        timing[0].cpuFrameTime,
                        clockEvent == IntPtr.Zero ? timing[0].gpuFrameTime : LastGpuMilliseconds(),
                        draws.Valid ? draws.LastValue : -1,
                        batches.Valid ? batches.LastValue : -1,
                        Profiler.GetTotalAllocatedMemoryLong() / 1048576d,
                        Texture.currentTextureMemory / 1048576d,
                        sim.Distance);
                }
                dt.Sort();
                stats.AppendLine($"frames={dt.Count}, FPS={1000.0 / dt.Average():F2}, p95={dt[(int)(dt.Count * 0.95)]:F3} ms, distance={sim.Distance:F1}, state={sim.State}");
            }
            File.WriteAllText(Path.Combine(output, "frames.csv"), rows.ToString());
            File.WriteAllText(Path.Combine(output, "machine.txt"), stats.ToString());
            Debug.Log(stats.ToString());
            yield return Shot("EndSample");
            Application.Quit();
        }
    }
}
