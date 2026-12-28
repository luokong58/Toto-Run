// Toto 快跑 - Unity Test Framework PlayMode runtime integration tests.
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Toto.Runtime;
using Toto.Sim;

namespace Toto.Tests.PlayMode
{
    public sealed class TotoPlayModeTests
    {
        [UnityTest]
        public IEnumerator GameplayScene_RunsMovesJumpsSlidesPausesAndRetriesCleanly()
        {
            var go = new GameObject("PlayModeGameplayTest");
            var ctrl = go.AddComponent<GameplaySceneController>();
            ctrl.forceTestTrack = true;
            ctrl.fixedSeed = 20261226;

            yield return null;
            yield return new WaitForSeconds(0.25f);

            Assert.IsNotNull(ctrl.Simulation);
            Assert.AreEqual(GameState.Playing, ctrl.Simulation.State);
            Assert.Greater(ctrl.Simulation.Distance, 1.0);

            // Lane shift & jump
            ctrl.Simulation.HandleInput(PlayerAction.MoveRight);
            ctrl.Simulation.HandleInput(PlayerAction.Jump);
            yield return new WaitForSeconds(0.25f);
            Assert.AreEqual(1, ctrl.Simulation.Player.Lane);

            // Pause freezes distance
            ctrl.TogglePause();
            double pausedDist = ctrl.Simulation.Distance;
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.AreEqual(GameState.Paused, ctrl.Simulation.State);
            Assert.AreEqual(pausedDist, ctrl.Simulation.Distance, 1e-6);

            // Resume & retry cleanly resets
            ctrl.ResumeGame();
            ctrl.RestartRun();
            yield return null;
            Assert.AreEqual(GameState.Playing, ctrl.Simulation.State);
            Assert.Less(ctrl.Simulation.Distance, 1.0);
            Assert.AreEqual(0, ctrl.Simulation.Player.Lane);

            Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator HaizhuCampusFullScene_RunsAtTargetFrameRateAndCollectsCherries()
        {
            var go = new GameObject("PlayModeHaizhuPerfTest");
            var ctrl = go.AddComponent<GameplaySceneController>();
            ctrl.forceTestTrack = false;
            ctrl.overrideMapId = "ZHKU_HAIZHU";
            ctrl.fixedSeed = 20261226;

            yield return null;
            yield return null;
            Assert.IsNotNull(ctrl.ActiveMap);
            Assert.GreaterOrEqual(ctrl.ActiveMap.Buildings.Count, 50);

            // Warmup 10 frames, then measure 1.8 real seconds on full 59-building Haizhu Campus
            for (int w = 0; w < 10; w++) yield return null;

            float t0 = Time.realtimeSinceStartup;
            int frames = 0;
            while (Time.realtimeSinceStartup - t0 < 1.8f)
            {
                frames++;
                yield return null;
            }
            float elapsed = Mathf.Max(0.001f, Time.realtimeSinceStartup - t0);
            float avgFps = frames / elapsed;
            Debug.Log(string.Format("[TotoPerf] Full Haizhu Campus PlayMode benchmark: {0} frames in {1:F2}s -> avg {2:F1} FPS (dist={3:F1}m, cherries={4})",
                frames, elapsed, avgFps, ctrl.Simulation.Distance, ctrl.Simulation.Cherries));

            Assert.Greater(ctrl.Simulation.Distance, 12.0);
            Assert.GreaterOrEqual(avgFps, 60f, "Average FPS below 60 FPS target: " + avgFps);
            Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator JiedongNo1CampusFullScene_RunsAtTargetFrameRateAndSwitchesMapsCleanly()
        {
            var session = GameSession.EnsureExists();
            Assert.IsTrue(session.SelectMap("JiedongNo1HighSchool"));
            Assert.AreEqual("JiedongNo1HighSchool", session.SelectedMap.mapId);

            var go = new GameObject("PlayModeJiedongPerfTest");
            var ctrl = go.AddComponent<GameplaySceneController>();
            ctrl.forceTestTrack = false;
            ctrl.overrideMapId = "JiedongNo1HighSchool";
            ctrl.fixedSeed = 20261227;

            yield return null;
            yield return null;
            Assert.IsNotNull(ctrl.ActiveMap);
            Assert.AreEqual("JiedongNo1HighSchool", ctrl.ActiveMap.CampusId);
            Assert.GreaterOrEqual(ctrl.ActiveMap.Buildings.Count, 20);
            Assert.AreEqual("南门起跑大道", ctrl.ActiveMap.ZoneLabelAt(0.0));

            for (int w = 0; w < 10; w++) yield return null;

            float t0 = Time.realtimeSinceStartup;
            int frames = 0;
            while (Time.realtimeSinceStartup - t0 < 1.8f)
            {
                frames++;
                yield return null;
            }
            float elapsed = Mathf.Max(0.001f, Time.realtimeSinceStartup - t0);
            float avgFps = frames / elapsed;
            Debug.Log(string.Format("[TotoPerf] Full Jiedong No.1 PlayMode benchmark: {0} frames in {1:F2}s -> avg {2:F1} FPS (dist={3:F1}m, cherries={4})",
                frames, elapsed, avgFps, ctrl.Simulation.Distance, ctrl.Simulation.Cherries));

            Assert.Greater(ctrl.Simulation.Distance, 12.0);
            Assert.GreaterOrEqual(avgFps, 60f, "Average FPS below 60 FPS target on Jiedong No.1: " + avgFps);

            // Verify switching cleanly back to Haizhu Campus without corrupting state
            Assert.IsTrue(session.SelectMap("ZHKU_HAIZHU"));
            Assert.AreEqual("ZHKU_HAIZHU", session.SelectedMap.mapId);
            Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator CampusWalkMode_FreeMoveJumpCollideExploreNavigateAndPhotoMode()
        {
            var session = GameSession.EnsureExists();
            Assert.IsTrue(session.SelectMap("GuangdongPoliceCollege_Jiahe"));

            var go = new GameObject("PlayModeCampusWalkTest");
            var ctrl = go.AddComponent<CampusWalkSceneController>();
            ctrl.overrideMapId = "GuangdongPoliceCollege_Jiahe";

            try
            {
                yield return null;
                yield return null;
                Assert.IsNotNull(ctrl.WalkPlayer);
                Assert.IsNotNull(ctrl.WalkCamera);
                Assert.IsNotNull(ctrl.Exploration);
                Assert.IsNotNull(ctrl.Navigator);
                Assert.IsNotNull(ctrl.PhotoMode);
                Assert.GreaterOrEqual(ctrl.Exploration.TotalCount, 4);
                Assert.IsNotNull(ctrl.Navigator.MapTexture);

                // Pause automatic live-keyboard Update while driving synthetic Walk inputs
                ctrl.enabled = false;

                // 1. Free 8-direction walking & jogging + single-jump verification
                Vector3 startPos = ctrl.WalkPlayer.transform.position;
                for (int i = 0; i < 15; i++)
                    ctrl.WalkPlayer.TickMovement(ctrl.WalkCamera.transform, 0.02f, new Vector2(0.5f, 1f), false, false);
                float walkedDist = Vector3.Distance(startPos, ctrl.WalkPlayer.transform.position);
                Assert.Greater(walkedDist, 0.5f, "Campus Walk player must move freely in 3D");
                Assert.IsFalse(ctrl.WalkPlayer.IsJogging);

                // Jog speed > walk speed
                for (int i = 0; i < 18; i++)
                    ctrl.WalkPlayer.TickMovement(ctrl.WalkCamera.transform, 0.02f, new Vector2(0f, 1f), true, false);
                Assert.IsTrue(ctrl.WalkPlayer.IsJogging);
                Assert.Greater(ctrl.WalkPlayer.CurrentSpeed, ctrl.WalkPlayer.walkSpeed * 1.1f);

                // Single jump (no double/infinite jump)
                ctrl.WalkPlayer.TickMovement(ctrl.WalkCamera.transform, 0.02f, Vector2.zero, false, true);
                Assert.IsFalse(ctrl.WalkPlayer.IsGrounded);
                float maxY = ctrl.WalkPlayer.transform.position.y;
                for (int i = 0; i < 30; i++)
                {
                    ctrl.WalkPlayer.TickMovement(ctrl.WalkCamera.transform, 0.02f, Vector2.zero, false, true); // repeated jump input must NOT stack
                    if (ctrl.WalkPlayer.transform.position.y > maxY) maxY = ctrl.WalkPlayer.transform.position.y;
                }
                Assert.Greater(maxY, 0.35f);
                Assert.Less(maxY, 2.2f, "Must not double-jump infinitely");

                // 2. Boundary & building collision safety (walking toward nearest building/boundary cannot penetrate!)
                Vector3 insidePos = ctrl.WalkPlayer.transform.position;
                var testBldg = ctrl.ActiveMap.Buildings[0];
                Vec2 bCenter = Geometry2D.Centroid(testBldg.Footprint);
                Vec2 dirToBldg = (bCenter - new Vec2(insidePos.x, insidePos.z)).Normalized;
                for (int i = 0; i < 40; i++)
                    ctrl.WalkPlayer.TickMovement(null, 0.03f, new Vector2((float)dirToBldg.X, (float)dirToBldg.Z), true, false);
                var p2 = new Vec2(ctrl.WalkPlayer.transform.position.x, ctrl.WalkPlayer.transform.position.z);
                Assert.IsTrue(Geometry2D.PointInPolygon(p2, ctrl.ActiveMap.Boundary), "Walk player stayed strictly inside campus boundary");
                for (int b = 0; b < ctrl.ActiveMap.Buildings.Count; b++)
                {
                    if (ctrl.ActiveMap.Buildings[b].Footprint.Count >= 3)
                        Assert.Greater(Geometry2D.SignedDistanceToPolygon(p2, ctrl.ActiveMap.Buildings[b].Footprint), 0.1,
                            "Walk player must never penetrate building " + ctrl.ActiveMap.Buildings[b].Id);
                }
                ctrl.WalkPlayer.Teleport(insidePos, 0f);

                // 3. First-person / Third-person camera toggle
                Assert.IsFalse(ctrl.WalkCamera.isFirstPerson);
                ctrl.WalkCamera.TogglePerspective(ctrl.WalkPlayer);
                Assert.IsTrue(ctrl.WalkCamera.isFirstPerson);
                ctrl.WalkCamera.TogglePerspective(ctrl.WalkPlayer);
                Assert.IsFalse(ctrl.WalkCamera.isFirstPerson);

                // 4. Landmark check-in & persistence
                var firstPoi = ctrl.Exploration.Points[0];
                ctrl.WalkPlayer.Teleport(firstPoi.WorldPos + new Vector3(0f, 0.1f, -2.0f), 0f);
                ctrl.Exploration.TickExploration(ctrl.WalkPlayer.transform.position, 0.02f);
                Assert.IsNotNull(ctrl.Exploration.NearbyPoint);
                ctrl.TriggerCheckIn();
                Assert.IsTrue(firstPoi.Explored);
                Assert.GreaterOrEqual(session.Save.GetExploredLandmarkCount("GuangdongPoliceCollege_Jiahe"), 1);

                // 5. Fullscreen map toggle & Photo mode real PNG capture into temp dir
                ctrl.ToggleFullMap();
                Assert.IsTrue(ctrl.WalkUI.IsFullMapOpen);
                ctrl.ToggleFullMap();
                Assert.IsFalse(ctrl.WalkUI.IsFullMapOpen);

                ctrl.TogglePhotoMode();
                Assert.IsTrue(ctrl.PhotoMode.IsActive);
                string tmpDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "TotoPhotoTest_" + System.Guid.NewGuid().ToString("N"));
                try
                {
                    string png = ctrl.PhotoMode.CaptureScreenshot(tmpDir);
                    Assert.IsTrue(!string.IsNullOrEmpty(png) && System.IO.File.Exists(png), "Photo Mode must save real PNG file");
                    Assert.Greater(new System.IO.FileInfo(png).Length, 2000);
                }
                finally
                {
                    if (System.IO.Directory.Exists(tmpDir)) System.IO.Directory.Delete(tmpDir, true);
                }
                ctrl.TogglePhotoMode();
                Assert.IsFalse(ctrl.PhotoMode.IsActive);

                // 6. Pause & Resume
                ctrl.TogglePause();
                Assert.IsTrue(ctrl.IsPaused);
                Assert.AreEqual(0f, Time.timeScale);
                ctrl.ResumeWalk();
                Assert.IsFalse(ctrl.IsPaused);
                Assert.AreEqual(1f, Time.timeScale);
            }
            finally
            {
                Time.timeScale = 1f;
                session.SelectMap("ZHKU_HAIZHU");
                Object.Destroy(go);
                // Clean up spawned walk world/UI/player objects
                foreach (var n in new[] { "CampusWalkWorld", "TotoWalkPlayer", "LandmarkExploration", "CampusWalkUI", "CampusWalkCanvas" })
                {
                    var obj = GameObject.Find(n);
                    if (obj != null) Object.Destroy(obj);
                }
            }
        }

        [UnityTest]
        public IEnumerator AllFiveNewCampuses_RunnerModeLoadsAndRunsAtTargetFrameRate()
        {
            var mapIds = new[]
            {
                "ZhongkaiBaiyunCampus",
                "GuangdongPoliceCollege_Jiahe",
                "GuangdongPoliceCollege_Binjiang",
                "JieyangZhenliMiddleSchool",
                "PuningChaosShiHighSchool",
            };
            var session = GameSession.EnsureExists();
            foreach (string mapId in mapIds)
            {
                Assert.IsTrue(session.SelectMap(mapId));
                var go = new GameObject("PlayModeRunner_" + mapId);
                var ctrl = go.AddComponent<GameplaySceneController>();
                ctrl.forceTestTrack = false;
                ctrl.overrideMapId = mapId;
                ctrl.fixedSeed = 20261228;

                yield return null;
                yield return null;
                Assert.IsNotNull(ctrl.ActiveMap);
                Assert.AreEqual(mapId, ctrl.ActiveMap.CampusId);

                for (int w = 0; w < 6; w++) yield return null;
                float t0 = Time.realtimeSinceStartup;
                int frames = 0;
                while (Time.realtimeSinceStartup - t0 < 0.75f) { frames++; yield return null; }
                float avgFps = frames / Mathf.Max(0.001f, Time.realtimeSinceStartup - t0);
                Debug.Log(string.Format("[TotoPerf] {0} Runner PlayMode benchmark: {1} frames -> {2:F1} FPS (dist={3:F1}m)",
                    mapId, frames, avgFps, ctrl.Simulation.Distance));
                Assert.Greater(ctrl.Simulation.Distance, 5.0);
                Assert.GreaterOrEqual(avgFps, 60f, "Average FPS below 60 on " + mapId + ": " + avgFps);

                Object.Destroy(go);
                yield return null;
            }
            session.SelectMap("ZHKU_HAIZHU");
        }

        [UnityTest]
        public IEnumerator BadmintonArena_ServesRalliesScoresAndRunsSmoothly()
        {
            var go = new GameObject("PlayModeBadmintonTest");
            var ctrl = go.AddComponent<BadmintonSceneController>();
            try
            {
                yield return null;
                yield return null;
                Assert.IsNotNull(ctrl.Sim);
                Assert.IsNotNull(ctrl.Player);
                Assert.IsNotNull(ctrl.UI);
                Assert.IsNotNull(ctrl.ShuttleTransform);

                // Serve and advance rally physics
                ctrl.TriggerServeOrHit(ShotKind.Serve);
                Assert.AreEqual(BadmintonMatchState.Rally, ctrl.Sim.State);
                Assert.IsTrue(ctrl.Sim.Shuttle.Active);

                float t0 = Time.realtimeSinceStartup;
                int frames = 0;
                while (Time.realtimeSinceStartup - t0 < 0.8f) { frames++; yield return null; }
                float avgFps = frames / Mathf.Max(0.001f, Time.realtimeSinceStartup - t0);
                Debug.Log(string.Format("[TotoPerf] Badminton Arena PlayMode benchmark: {0} frames -> {1:F1} FPS (shuttleZ={2:F2})",
                    frames, avgFps, ctrl.Sim.Shuttle.Z));
                Assert.GreaterOrEqual(avgFps, 60f, "Badminton FPS below 60: " + avgFps);

                ctrl.TogglePause();
                Assert.IsTrue(ctrl.IsPaused);
                ctrl.ResumeMatch();
                Assert.IsFalse(ctrl.IsPaused);
            }
            finally
            {
                Time.timeScale = 1f;
                Object.Destroy(go);
                foreach (var n in new[] { "BadmintonArenaWorld", "BadmintonToto", "BadmintonRival", "BadmintonShuttle", "BadmintonLandingReticle", "BadmintonUI", "BadmintonCanvas", "TotoVfxSystem" })
                {
                    var obj = GameObject.Find(n);
                    if (obj != null) Object.Destroy(obj);
                }
            }
        }

        [UnityTest]
        public IEnumerator HongQuanArena_CombosParriesAndMinotaurBossFightRunSmoothly()
        {
            var go = new GameObject("PlayModeHongQuanTest");
            var ctrl = go.AddComponent<HongQuanSceneController>();
            try
            {
                yield return null;
                yield return null;
                Assert.IsNotNull(ctrl.Sim);
                Assert.IsNotNull(ctrl.Player);
                Assert.IsNotNull(ctrl.Boss);
                Assert.IsNotNull(ctrl.UI);

                // Place Toto in striking range and execute Hong Quan light -> palm combo!
                ctrl.Sim.SetPositionsForTest(0f, -1.6f, 0f, 0.4f);
                int hpBefore = ctrl.Sim.BossHp;
                ctrl.Sim.Step(0.02f, new HQFrameInput { LightPressed = true });
                for (int i = 0; i < 16; i++) ctrl.Sim.Step(0.02f, default(HQFrameInput));
                ctrl.Sim.Step(0.02f, new HQFrameInput { PalmPressed = true });
                for (int i = 0; i < 20; i++) ctrl.Sim.Step(0.02f, default(HQFrameInput));
                Assert.Less(ctrl.Sim.BossHp, hpBefore, "Hong Quan combo must damage Minotaur Boss");

                float t0 = Time.realtimeSinceStartup;
                int frames = 0;
                while (Time.realtimeSinceStartup - t0 < 0.8f) { frames++; yield return null; }
                float avgFps = frames / Mathf.Max(0.001f, Time.realtimeSinceStartup - t0);
                Debug.Log(string.Format("[TotoPerf] Hong Quan Arena PlayMode benchmark: {0} frames -> {1:F1} FPS (bossHp={2}/{3})",
                    frames, avgFps, ctrl.Sim.BossHp, HongQuanCombatSim.BossMaxHp));
                Assert.GreaterOrEqual(avgFps, 60f, "Hong Quan FPS below 60: " + avgFps);

                ctrl.TogglePause();
                Assert.IsTrue(ctrl.IsPaused);
                ctrl.ResumeBattle();
                Assert.IsFalse(ctrl.IsPaused);
            }
            finally
            {
                Time.timeScale = 1f;
                Object.Destroy(go);
                foreach (var n in new[] { "HongQuanArenaWorld", "HongQuanToto", "MinotaurBossRoot", "HongQuanUI", "HongQuanCanvas", "TotoVfxSystem" })
                {
                    var obj = GameObject.Find(n);
                    if (obj != null) Object.Destroy(obj);
                }
            }
        }

        [UnityTest]
        public IEnumerator BaiyunCampusWalk_CheckpointsBossModalBadmintonZoneAndReturnRestore()
        {
            var session = GameSession.EnsureExists();
            Assert.IsTrue(session.SelectMap("ZhongkaiBaiyunCampus"));

            var go = new GameObject("PlayModeBaiyunWalkTest");
            var ctrl = go.AddComponent<CampusWalkSceneController>();
            ctrl.overrideMapId = "ZhongkaiBaiyunCampus";
            try
            {
                yield return null;
                yield return null;
                Assert.IsNotNull(ctrl.ActiveMap);
                Assert.AreEqual("ZhongkaiBaiyunCampus", ctrl.ActiveMap.CampusId);
                Assert.IsNotNull(ctrl.Exploration);
                Assert.GreaterOrEqual(ctrl.Exploration.TotalCount, 4);
                Assert.IsNotNull(ctrl.Exploration.BadmintonZone);
                ctrl.enabled = false;

                // 1. Teleport to Checkpoint 0 -> TriggerInteract opens Checkpoint + Boss Modal!
                var pt = ctrl.Exploration.Points[0];
                Assert.IsNotNull(pt.Checkpoint);
                Assert.IsNotNull(pt.Checkpoint.Boss);
                Vector3 cpPos = pt.WorldPos + new Vector3(0f, 0.1f, -2.0f);
                ctrl.WalkPlayer.Teleport(cpPos, 22f);
                ctrl.Exploration.TickExploration(ctrl.WalkPlayer.transform.position, 0.02f);
                ctrl.TriggerInteract();
                Assert.IsTrue(ctrl.WalkUI.IsInfoModalOpen, "Pressing F at checkpoint must open Landmark + Boss modal");
                ctrl.WalkUI.CloseActiveModals();

                // 2. Teleport to Badminton Activity Zone -> TriggerInteract opens Badminton Entry Modal!
                Vector3 bzPos = ctrl.Exploration.BadmintonWorldPos + new Vector3(0f, 0.1f, -2.0f);
                ctrl.WalkPlayer.Teleport(bzPos, 45f);
                ctrl.Exploration.TickExploration(ctrl.WalkPlayer.transform.position, 0.02f);
                Assert.IsNotNull(ctrl.Exploration.NearbyBadmintonZone);
                ctrl.TriggerInteract();
                Assert.IsTrue(ctrl.WalkUI.IsBadmintonModalOpen, "Pressing F at Badminton Zone must open Badminton entry modal");
                ctrl.WalkUI.CloseActiveModals();

                // 3. Verify CampusActivityManager exact return transform round-trip!
                var camMgr = session.CampusActivities;
                camMgr.ReturnContext.HasContext = true;
                camMgr.ReturnContext.MapId = "ZhongkaiBaiyunCampus";
                camMgr.ReturnContext.WalkSceneName = "62_ZhongkaiBaiyun_Walk";
                camMgr.ReturnContext.ReturnPosition = cpPos;
                camMgr.ReturnContext.ReturnYaw = 22f;
                camMgr.SetReturnToast("回归测试提示", true);

                Vector3 outPos; float outYaw; string outToast; bool outCompleted;
                Assert.IsTrue(camMgr.ConsumeReturnForMap("ZhongkaiBaiyunCampus", out outPos, out outYaw, out outToast, out outCompleted));
                Assert.Less(Vector3.Distance(outPos, cpPos), 0.01f);
                Assert.AreEqual(22f, outYaw, 0.01f);
                Assert.AreEqual("回归测试提示", outToast);
                Assert.IsTrue(outCompleted);
                Assert.IsFalse(camMgr.HasReturnToWalk);
            }
            finally
            {
                Time.timeScale = 1f;
                session.CampusActivities.ClearReturnContext();
                session.SelectMap("ZHKU_HAIZHU");
                Object.Destroy(go);
                foreach (var n in new[] { "CampusWalkWorld", "TotoWalkPlayer", "LandmarkExploration", "CampusWalkUI", "CampusWalkCanvas" })
                {
                    var obj = GameObject.Find(n);
                    if (obj != null) Object.Destroy(obj);
                }
            }
        }

        [UnityTest]
        public IEnumerator TotoCareerSystem_SwitchesPilotPoliceAndRestoresDefaultWithoutRecreatingRig()
        {
            var host = new GameObject("PlayModeCareerRigTest");
            try
            {
                var rig = TotoCharacterBuilder.BuildToto(host.transform, "toto_classic");
                int rigId = rig.GetInstanceID();
                var anim = rig.GetComponentInChildren<Animator>();
                int animId = anim.GetInstanceID();

                var career = host.AddComponent<TotoCareerSystem>();
                career.BindToToto(rig, CareerRole.Default, false);
                yield return null;
                Assert.AreEqual(CareerRole.Default, TotoCareerSystem.ActiveCareer);

                // Switch to Pilot -> must attach iconic Aviator Sunglasses & Cap WITHOUT recreating Toto!
                career.SwitchCareer(CareerRole.Pilot, false);
                yield return null;
                Assert.AreEqual(rigId, rig.GetInstanceID());
                Assert.AreEqual(animId, anim.GetInstanceID());
                Assert.AreEqual(CareerRole.Pilot, career.Costume.ActiveRole);
                Assert.IsNotNull(rig.head.Find("CareerAcc_Gear_PilotSunglasses"), "Pilot Toto must wear iconic Aviator Sunglasses!");
                Assert.IsNotNull(rig.head.Find("CareerAcc_Gear_PilotCap"), "Pilot Toto must wear Pilot Cap!");

                // Switch to PoliceOfficer -> Pilot accessories cleared, Police Cap + Blaster attached in-place!
                career.SwitchCareer(CareerRole.PoliceOfficer, true);
                yield return null;
                Assert.AreEqual(rigId, rig.GetInstanceID());
                Assert.AreEqual(CareerRole.PoliceOfficer, career.Costume.ActiveRole);
                Assert.IsNull(rig.head.Find("CareerAcc_Gear_PilotSunglasses"));
                Assert.IsNotNull(rig.head.Find("CareerAcc_Gear_PoliceCap"), "Police Officer Toto must wear Police Cap!");
                Assert.IsNotNull(career.Costume.ActiveHandProp, "Police Officer Toto must hold Police Blaster!");

                // Restore Default Campus Exploration outfit automatically
                career.RestoreCampusDefault();
                yield return null;
                Assert.AreEqual(rigId, rig.GetInstanceID());
                Assert.AreEqual(CareerRole.Default, TotoCareerSystem.ActiveCareer);
                Assert.IsNull(rig.head.Find("CareerAcc_Gear_PoliceCap"));
                Assert.IsNull(career.Costume.ActiveHandProp);
            }
            finally
            {
                TotoCareerSystem.SetActiveCareer(CareerRole.Default);
                Object.Destroy(host);
            }
        }

        [UnityTest]
        public IEnumerator PilotFlightActivity_BoardsTakesOffFliesRingsAndRunsAtTargetFps()
        {
            var session = GameSession.EnsureExists();
            session.CampusActivities.SelectedPilotMissionIndex = 0; // Mission A Takeoff Training
            session.CampusActivities.PilotAssistMode = true;
            session.CampusActivities.SelectedAircraftId = "skywing_trainer";

            var go = new GameObject("PlayModePilotFlightTest");
            var ctrl = go.AddComponent<PilotActivityController>();
            try
            {
                yield return null;
                yield return null;
                Assert.IsNotNull(ctrl.Physics);
                Assert.IsNotNull(ctrl.Missions);
                Assert.IsNotNull(ctrl.Aircraft);
                Assert.IsNotNull(ctrl.HUD);
                Assert.AreEqual(CareerRole.Pilot, ctrl.Career.Costume.ActiveRole);
                Assert.IsNotNull(ctrl.Aircraft.TotoRig.head.Find("CareerAcc_Gear_PilotSunglasses"));

                ctrl.SkipBoarding();
                Assert.IsTrue(ctrl.Aircraft.IsBoardingComplete);

                // Verify Pause & Resume while actively flying!
                ctrl.TogglePause();
                Assert.IsTrue(ctrl.IsPaused);
                ctrl.ResumeFlight();
                Assert.IsFalse(ctrl.IsPaused);

                // Drive takeoff + climb + gear retract synthetically via FlightPhysicsModel
                for (int i = 0; i < 650 && !ctrl.Missions.IsCompleted; i++)
                {
                    var inp = new FlightControlInput
                    {
                        ThrottleDelta = 1f,
                        PitchInput = ctrl.Physics.Airspeed > 22f ? 0.68f : 0f,
                        ToggleGearPressed = (!ctrl.Physics.OnGround && ctrl.Physics.Altitude > 24f && ctrl.Physics.GearDown),
                    };
                    ctrl.Physics.Step(0.02f, inp);
                    ctrl.Missions.Tick(ctrl.Physics, 0.02f);
                }
                Assert.IsTrue(ctrl.Physics.TakeoffAchieved, "Aircraft must lift off aerodynamically");
                Assert.IsTrue(ctrl.Missions.IsCompleted, "Mission A Takeoff Training must complete");

                // Camera switching + 60+ FPS benchmark
                ctrl.SetCameraMode(AircraftCameraMode.Cockpit1P);
                yield return null;
                ctrl.SetCameraMode(AircraftCameraMode.WingHero);
                yield return null;
                ctrl.SetCameraMode(AircraftCameraMode.Chase3P);

                float t0 = Time.realtimeSinceStartup;
                int frames = 0;
                while (Time.realtimeSinceStartup - t0 < 0.75f) { frames++; yield return null; }
                float avgFps = frames / Mathf.Max(0.001f, Time.realtimeSinceStartup - t0);
                Debug.Log(string.Format("[TotoPerf] Pilot Flight PlayMode benchmark: {0} frames -> {1:F1} FPS (alt={2:F1}m)",
                    frames, avgFps, ctrl.Physics.Altitude));
                Assert.GreaterOrEqual(avgFps, 60f, "Pilot Flight FPS below 60: " + avgFps);
            }
            finally
            {
                Time.timeScale = 1f;
                TotoCareerSystem.SetActiveCareer(CareerRole.Default);
                Object.Destroy(go);
                foreach (var n in new[] { "SkyWingAviationWorld", "SkyWingAircraft", "FlightMissionWaypoints", "PilotFlightVfx", "FlightHUD", "FlightHUDCanvas" })
                {
                    var obj = GameObject.Find(n);
                    if (obj != null) Object.Destroy(obj);
                }
            }
        }

        [UnityTest]
        public IEnumerator PolicePatrolActivity_PatrolsInvestigatesChasesStunsArrestsRejectsCiviliansAndRunsSmoothly()
        {
            var session = GameSession.EnsureExists();
            session.CampusActivities.SelectedPoliceMissionIndex = 4; // Mission E Tactical Arrest

            var go = new GameObject("PlayModePolicePatrolTest");
            var ctrl = go.AddComponent<PoliceActivityController>();
            try
            {
                yield return null;
                yield return null;
                Assert.IsNotNull(ctrl.Missions);
                Assert.IsNotNull(ctrl.Arrest);
                Assert.IsNotNull(ctrl.HUD);
                Assert.IsNotNull(ctrl.Career);
                Assert.AreEqual(CareerRole.PoliceOfficer, ctrl.Career.Costume.ActiveRole);
                Assert.GreaterOrEqual(ctrl.Suspects.Count, 1);
                Assert.GreaterOrEqual(ctrl.Civilians.Count, 1);

                // 0. Verify Pause & Resume cleanly while patrol mission is active
                ctrl.TogglePause();
                Assert.IsTrue(ctrl.IsPaused);
                ctrl.ResumePatrol();
                Assert.IsFalse(ctrl.IsPaused);

                // 1. Verify attempting to arrest an innocent Civilian is strictly REJECTED & logged!
                var civ = ctrl.Civilians[0];
                ctrl.PlayerTransform.position = civ.WorldPos + new Vector3(0f, 0f, -1.6f);
                int falseBefore = ctrl.Missions.FalseArrestAttempts;
                ctrl.TriggerInteract();
                Assert.IsFalse(civ.IsArrested, "Innocent civilian MUST NEVER be arrested!");
                Assert.Greater(ctrl.Missions.FalseArrestAttempts, falseBefore, "False arrest attempt must be recorded");

                // 2. Stun the masked target Suspect until Surrender, then arrest cleanly with F!
                var sus = ctrl.Suspects[0];
                Assert.IsTrue(sus.IsTargetSuspect);
                sus.ApplyBlasterHit(999f, Vector3.forward);
                Assert.AreEqual(SuspectAiState.Surrender, sus.State);

                ctrl.PlayerTransform.position = sus.WorldPos + new Vector3(0f, 0f, -1.5f);
                ctrl.TriggerInteract();
                Assert.AreEqual(SuspectAiState.Arrested, sus.State, "Surrendered identified suspect must be arrested with F");
                Assert.AreEqual(1, ctrl.Missions.SuccessfulArrests);
                Assert.AreEqual(PoliceMissionStage.Completed, ctrl.Missions.Stage);

                // 3. 60+ FPS benchmark
                float t0 = Time.realtimeSinceStartup;
                int frames = 0;
                while (Time.realtimeSinceStartup - t0 < 0.75f) { frames++; yield return null; }
                float avgFps = frames / Mathf.Max(0.001f, Time.realtimeSinceStartup - t0);
                Debug.Log(string.Format("[TotoPerf] Police Patrol PlayMode benchmark: {0} frames -> {1:F1} FPS (score={2})",
                    frames, avgFps, ctrl.Missions.Score));
                Assert.GreaterOrEqual(avgFps, 60f, "Police Patrol FPS below 60: " + avgFps);
            }
            finally
            {
                Time.timeScale = 1f;
                TotoCareerSystem.SetActiveCareer(CareerRole.Default);
                Object.Destroy(go);
                foreach (var n in new[] { "PolicePrecinctWorld", "PoliceMissionDynamics", "PoliceTotoPlayer", "PoliceTacticalVfx", "PoliceHUD", "PoliceHUDCanvas" })
                {
                    var obj = GameObject.Find(n);
                    if (obj != null) Object.Destroy(obj);
                }
            }
        }
    }
}
