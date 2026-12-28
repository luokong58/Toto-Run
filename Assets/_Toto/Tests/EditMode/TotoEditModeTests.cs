// Toto 快跑 - Unity Test Framework EditMode NUnit tests.
using System.IO;
using NUnit.Framework;
using Toto.Sim;

namespace Toto.Tests.EditMode
{
    public sealed class TotoEditModeTests
    {
        [Test]
        public void HaizhuCampusMap_LoadsAndPassesClearanceAndBoundaryChecks()
        {
            string cJson = File.ReadAllText("Assets/_Toto/Maps/Haizhu/Definitions/haizhu_campus.json");
            string rJson = File.ReadAllText("Assets/_Toto/Maps/Haizhu/Route/haizhu_route.json");
            var map = CampusMapData.LoadFromJson(cJson, rJson);

            Assert.GreaterOrEqual(map.Buildings.Count, 50);
            Assert.GreaterOrEqual(map.Roads.Count, 10);
            Assert.GreaterOrEqual(map.Gates.Count, 2);
            Assert.AreEqual(0, map.CountSamplesOutsideBoundary());

            string nearest;
            double minClear = map.VerifyMinBuildingClearance(out nearest);
            Assert.GreaterOrEqual(minClear, 7.0, "Nearest building: " + nearest);
        }

        [Test]
        public void JiedongNo1CampusMap_LoadsAndPassesClearanceAndBoundaryChecks()
        {
            string cJson = File.ReadAllText("Assets/_Toto/Maps/JiedongNo1/Definitions/jiedong_no1_campus.json");
            string rJson = File.ReadAllText("Assets/_Toto/Maps/JiedongNo1/Route/jiedong_no1_route.json");
            var map = CampusMapData.LoadFromJson(cJson, rJson);

            Assert.AreEqual("JiedongNo1HighSchool", map.CampusId);
            Assert.GreaterOrEqual(map.Buildings.Count, 20);
            Assert.GreaterOrEqual(map.Roads.Count, 8);
            Assert.GreaterOrEqual(map.Gates.Count, 2);
            Assert.AreEqual(0, map.CountSamplesOutsideBoundary());
            Assert.AreEqual("南门起跑大道", map.ZoneLabelAt(0.0));

            string nearest;
            double minClear = map.VerifyMinBuildingClearance(out nearest);
            Assert.GreaterOrEqual(minClear, 7.0, "Nearest Jiedong building: " + nearest);
        }

        [Test]
        public void AllSevenCampuses_LoadAndPassBoundaryAndClearanceChecks()
        {
            var specs = new[]
            {
                ("ZhongkaiBaiyunCampus", "Assets/_Toto/Maps/ZhongkaiBaiyun/Definitions/baiyun_campus.json", "Assets/_Toto/Maps/ZhongkaiBaiyun/Route/baiyun_route.json", 18, 6.0),
                ("GuangdongPoliceCollege_Jiahe", "Assets/_Toto/Maps/GDPolice/Jiahe/Definitions/gdpolice_jiahe_campus.json", "Assets/_Toto/Maps/GDPolice/Jiahe/Route/gdpolice_jiahe_route.json", 16, 7.0),
                ("GuangdongPoliceCollege_Binjiang", "Assets/_Toto/Maps/GDPolice/Binjiang/Definitions/gdpolice_binjiang_campus.json", "Assets/_Toto/Maps/GDPolice/Binjiang/Route/gdpolice_binjiang_route.json", 20, 5.5),
                ("JieyangZhenliMiddleSchool", "Assets/_Toto/Maps/JieyangZhenli/Definitions/zhenli_campus.json", "Assets/_Toto/Maps/JieyangZhenli/Route/zhenli_route.json", 4, 6.0),
                ("PuningChaosShiHighSchool", "Assets/_Toto/Maps/PuningChaosShi/Definitions/chaoshi_campus.json", "Assets/_Toto/Maps/PuningChaosShi/Route/chaoshi_route.json", 7, 7.0),
            };
            foreach (var (id, cPath, rPath, minB, minClr) in specs)
            {
                var map = CampusMapData.LoadFromJson(File.ReadAllText(cPath), File.ReadAllText(rPath));
                Assert.AreEqual(id, map.CampusId);
                Assert.GreaterOrEqual(map.Buildings.Count, minB, id);
                Assert.AreEqual(0, map.CountSamplesOutsideBoundary(), id + " outside boundary");
                string nearest;
                double clr = map.VerifyMinBuildingClearance(out nearest);
                Assert.GreaterOrEqual(clr, minClr, id + " nearest building: " + nearest);
            }
        }

        [Test]
        public void MapDefinitions_AllSevenCampusesLoadedWithPreviewsAndDualModeScenes()
        {
            var defs = UnityEngine.Resources.LoadAll<Toto.Runtime.MapDefinition>("MapDefinitions");
            Assert.AreEqual(7, defs.Length, "Expected all 7 V2.2 MapDefinition assets");
            var expected = new[]
            {
                ("ZHKU_HAIZHU", "11_HaizhuCampus_Gameplay", "13_HaizhuCampus_Walk", "仲恺双校区"),
                ("ZhongkaiBaiyunCampus", "61_ZhongkaiBaiyun_Gameplay", "62_ZhongkaiBaiyun_Walk", "仲恺双校区"),
                ("GuangdongPoliceCollege_Jiahe", "31_GDPolice_Jiahe_Gameplay", "32_GDPolice_Jiahe_Walk", "广警双校区"),
                ("GuangdongPoliceCollege_Binjiang", "35_GDPolice_Binjiang_Gameplay", "36_GDPolice_Binjiang_Walk", "广警双校区"),
                ("JiedongNo1HighSchool", "21_JiedongNo1_Gameplay", "23_JiedongNo1_Walk", "揭阳校园"),
                ("JieyangZhenliMiddleSchool", "41_JieyangZhenli_Gameplay", "42_JieyangZhenli_Walk", "揭阳校园"),
                ("PuningChaosShiHighSchool", "51_PuningChaosShi_Gameplay", "52_PuningChaosShi_Walk", "普宁校园"),
            };
            foreach (var (id, gp, wk, cat) in expected)
            {
                Toto.Runtime.MapDefinition found = null;
                foreach (var d in defs) if (d.mapId == id) { found = d; break; }
                Assert.IsNotNull(found, "Missing MapDefinition for " + id);
                Assert.AreEqual(gp, found.gameplaySceneName);
                Assert.AreEqual(wk, found.walkSceneName);
                Assert.AreEqual(cat, found.category);
                Assert.IsTrue(found.supportsRunner && found.supportsCampusWalk);
                Assert.IsNotNull(found.ResolvePreviewTexture(), "Missing preview texture for " + id);
            }
        }

        [Test]
        public void ActivityDefinitions_BothV22ActivitySubScenesLoadedWithPreviews()
        {
            var defs = UnityEngine.Resources.LoadAll<Toto.Runtime.ActivityDefinition>("ActivityDefinitions");
            Assert.AreEqual(2, defs.Length, "Expected BadmintonActivity and HongQuanActivity");
            bool hasBadm = false, hasHq = false;
            foreach (var d in defs)
            {
                if (d.activityId == "BadmintonActivity")
                {
                    hasBadm = true;
                    Assert.AreEqual("80_BadmintonActivity", d.sceneName);
                    Assert.IsNotNull(d.ResolvePreviewTexture(), "Missing preview_badminton texture");
                }
                if (d.activityId == "HongQuanActivity")
                {
                    hasHq = true;
                    Assert.AreEqual("81_HongQuanBossArena", d.sceneName);
                    Assert.IsNotNull(d.ResolvePreviewTexture(), "Missing preview_hongquan texture");
                }
            }
            Assert.IsTrue(hasBadm && hasHq);
        }

        [Test]
        public void V22CheckpointsAndCampusBadmintonZones_GeneratedForAllSevenCampuses()
        {
            var pairs = new[]
            {
                ("Maps/Haizhu/haizhu_campus", "Maps/Haizhu/haizhu_route"),
                ("Maps/ZhongkaiBaiyun/baiyun_campus", "Maps/ZhongkaiBaiyun/baiyun_route"),
                ("Maps/JiedongNo1/jiedong_no1_campus", "Maps/JiedongNo1/jiedong_no1_route"),
                ("Maps/GDPolice/Jiahe/gdpolice_jiahe_campus", "Maps/GDPolice/Jiahe/gdpolice_jiahe_route"),
                ("Maps/GDPolice/Binjiang/gdpolice_binjiang_campus", "Maps/GDPolice/Binjiang/gdpolice_binjiang_route"),
                ("Maps/JieyangZhenli/zhenli_campus", "Maps/JieyangZhenli/zhenli_route"),
                ("Maps/PuningChaosShi/chaoshi_campus", "Maps/PuningChaosShi/chaoshi_route"),
            };
            foreach (var (cPath, rPath) in pairs)
            {
                var map = CampusMapData.LoadFromJson(
                    UnityEngine.Resources.Load<UnityEngine.TextAsset>(cPath).text,
                    UnityEngine.Resources.Load<UnityEngine.TextAsset>(rPath).text);
                var cps = CampusCheckpointCatalog.BuildForMap(map);
                Assert.GreaterOrEqual(cps.Count, 3, map.CampusId);
                Assert.AreEqual(BossDifficultyTier.Final, cps[cps.Count - 1].Boss.Tier, map.CampusId);
                var badm = CampusActivityCatalog.BuildBadmintonZoneForMap(map);
                Assert.IsNotNull(badm, map.CampusId);
                Assert.IsTrue(badm.IsFictionalActivityZone);
                Assert.AreEqual("80_BadmintonActivity", badm.SceneReference);
                Assert.IsTrue(Geometry2D.PointInPolygon(new Vec2(badm.PosX, badm.PosZ), map.Boundary), map.CampusId + " badminton zone inside boundary");

                var pilot = CampusActivityCatalog.BuildPilotZoneForMap(map);
                Assert.IsNotNull(pilot, map.CampusId);
                Assert.IsTrue(pilot.IsFictionalActivityZone);
                Assert.AreEqual(CampusActivityType.PilotFlight, pilot.ActivityType);
                Assert.AreEqual("82_PilotFlightActivity", pilot.SceneReference);
                Assert.IsTrue(Geometry2D.PointInPolygon(new Vec2(pilot.PosX, pilot.PosZ), map.Boundary), map.CampusId + " pilot zone inside boundary");

                var police = CampusActivityCatalog.BuildPoliceZoneForMap(map);
                Assert.IsNotNull(police, map.CampusId);
                Assert.IsTrue(police.IsFictionalActivityZone);
                Assert.AreEqual(CampusActivityType.PolicePatrol, police.ActivityType);
                Assert.AreEqual("83_PolicePatrolActivity", police.SceneReference);
                Assert.IsTrue(Geometry2D.PointInPolygon(new Vec2(police.PosX, police.PosZ), map.Boundary), map.CampusId + " police zone inside boundary");
            }
        }

        [Test]
        public void V24SaveSchemaV6_MigratesFromV5AndPersistsPilotAndPoliceData()
        {
            string dir = Path.Combine(Path.GetTempPath(), "TotoSaveV6Unit_" + System.Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "toto_save.json"),
                    "{\"schemaVersion\":5,\"highScore\":31000,\"totalCherries\":240,\"selectedMapId\":\"GuangdongPoliceCollege_Jiahe\"}");
                var sm = new SaveManager(dir);
                Assert.AreEqual(SaveLoadStatus.MigratedFromOlderVersion, sm.Load());
                Assert.AreEqual(SaveData.CurrentSchemaVersion, sm.Data.SchemaVersion);
                Assert.AreEqual(31000, sm.Data.HighScore);
                Assert.AreEqual(240, sm.Data.TotalCherries);
                Assert.IsTrue(sm.Data.Pilot.UnlockedAircraft.Contains("skywing_trainer"));

                var pilotNew = new System.Collections.Generic.List<string>();
                sm.RecordPilotMission("pilot_takeoff", true, 935, 92, 120, pilotNew);
                sm.RecordPilotMission("pilot_rings", true, 910, 88, 100, pilotNew);
                sm.RecordPilotMission("pilot_full", true, 955, 96, 150, pilotNew);
                Assert.IsTrue(sm.Data.Pilot.UnlockedAircraft.Contains("skywing_jetliner"));

                var polNew = new System.Collections.Generic.List<string>();
                sm.RecordPoliceMission("police_full", true, 2, 940, true, 125, polNew);

                var sm2 = new SaveManager(dir);
                Assert.AreEqual(SaveLoadStatus.LoadedPrimary, sm2.Load());
                Assert.AreEqual(31000, sm2.Data.HighScore);
                Assert.AreEqual(3, sm2.Data.Pilot.MissionsCompleted);
                Assert.AreEqual(955, sm2.Data.Pilot.BestFlightScore);
                Assert.AreEqual(96, sm2.Data.Pilot.BestLandingScore);
                Assert.AreEqual(2, sm2.Data.Police.SuccessfulArrests);
                Assert.AreEqual(940, sm2.Data.Police.BestMissionScore);
                Assert.IsTrue(sm2.Data.Police.UnlockedTitles.Contains("校园神探"));
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        [Test]
        public void TrackGenerator_FixedSeedIsDeterministicAndAlwaysFeasible()
        {
            var cfg = new RunConfig();
            var zones = new ConstantZoneProvider(CampusZone.Library);
            var g1 = new TrackGenerator(cfg, zones, 20261226);
            var g2 = new TrackGenerator(cfg, zones, 20261226);
            var r1 = new System.Collections.Generic.List<ObstacleRow>();
            var p1 = new System.Collections.Generic.List<Pickup>();
            var r2 = new System.Collections.Generic.List<ObstacleRow>();
            var p2 = new System.Collections.Generic.List<Pickup>();

            g1.GenerateUpTo(4000.0, r1, p1);
            g2.GenerateUpTo(4000.0, r2, p2);

            Assert.AreEqual(r1.Count, r2.Count);
            Assert.AreEqual(p1.Count, p2.Count);
            for (int i = 0; i < r1.Count; i++)
            {
                Assert.AreEqual(r1[i].Distance, r2[i].Distance, 1e-6);
                int blocks = 0;
                for (int l = 0; l < 3; l++)
                {
                    Assert.AreEqual(r1[i].Lanes[l], r2[i].Lanes[l]);
                    if (r1[i].AvoidAt(l - 1) == AvoidType.Block) blocks++;
                }
                Assert.Less(blocks, 3, "Impossible 3-lane wall at row " + r1[i].Id);
            }
        }

        [Test]
        public void CherryCollectibleAndPowerUps_WorkCorrectly()
        {
            var cfg = new RunConfig { SafeStartDistance = 500f, Tutorial = false };
            var sim = new RunSimulation(cfg, new ConstantZoneProvider(CampusZone.Garden), 42);
            sim.StartRun(42);
            sim.ActivePickups.Add(new Pickup { Id = 1, Kind = PickupKind.CherryBoost, Distance = 2.0, Lane = 0, Height = 0.9f });
            sim.ActivePickups.Add(new Pickup { Id = 2, Kind = PickupKind.Magnet, Distance = 2.5, Lane = 0, Height = 0.9f });
            sim.ActivePickups.Add(new Pickup { Id = 3, Kind = PickupKind.Cherry, Distance = 5.0, Lane = -1, Height = 0.9f });
            for (int i = 0; i < 40; i++) sim.Step(0.016f);

            Assert.AreEqual(2, sim.Cherries);
            Assert.IsTrue(sim.PowerUps.HasMagnet);
            Assert.IsTrue(sim.PowerUps.HasCherryBoost);
        }

        [Test]
        public void SaveManager_RecoversFromCorruptionAndPersistsCherries()
        {
            string dir = Path.Combine(Path.GetTempPath(), "TotoSaveUnit_" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var sm = new SaveManager(dir);
                sm.Load();
                sm.RecordRun(8888, 612.5, 150, 2, 1, 1);
                Assert.IsTrue(sm.TryUnlockCharacter("toto_sport"));
                // Save once more so both primary and .bak hold the post-unlock state (50 cherries)
                Assert.IsTrue(sm.Save());

                File.WriteAllText(sm.PrimaryPath, "{BROKEN");
                var sm2 = new SaveManager(dir);
                Assert.AreEqual(SaveLoadStatus.RecoveredFromBackup, sm2.Load());
                Assert.AreEqual(8888, sm2.Data.HighScore);
                Assert.AreEqual(50, sm2.Data.TotalCherries);
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }
    }
}
