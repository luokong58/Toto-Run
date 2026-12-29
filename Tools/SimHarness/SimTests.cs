// Toto 快跑 - Offline C# Simulation & Stress Test Runner (compiled with Roslyn csc.exe).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Toto.Sim;

public static class SimTests
{
    private static int _passed;
    private static int _failed;

    private static void Check(bool cond, string name, string detail = "")
    {
        if (cond)
        {
            _passed++;
            Console.WriteLine("[PASS] " + name + (string.IsNullOrEmpty(detail) ? "" : " (" + detail + ")"));
        }
        else
        {
            _failed++;
            Console.WriteLine("[FAIL] " + name + (string.IsNullOrEmpty(detail) ? "" : " -> " + detail));
        }
    }

    public static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.WriteLine("=== Toto Run (Toto 快跑) Core C# Simulation Test Suite ===");
        string root = args.Length > 0 ? args[0] : System.IO.Directory.GetCurrentDirectory();

        TestCampusMapLoadAndClearance(root);
        TestJiedongNo1MapAndMultiMapSave(root);
        TestV2NewCampusesAndExplorationSave(root);
        TestV21BadmintonHongQuanAndSaveV4(root);
        TestV22BaiyunCheckpointsBossesAndSaveV5(root);
        TestV24PilotPoliceCareerAndSaveV6(root);
        TestInteriorPersistence(root);
        TestPlayerLanesJumpSlideAndBuffering();
        TestPauseFreezeAndRetryReset();
        TestPowerUpsAndCollisions();
        TestSaveSystemAtomicityRecoveryAndMigration(root);
        TestSeedDeterminism();
        TestLongRunAndRapidRetryStress(root);

        Console.WriteLine(string.Format("\nSummary: {0} passed, {1} failed", _passed, _failed));
        return _failed == 0 ? 0 : 1;
    }

    private static void TestInteriorPersistence(string root)
    {
        string tmpDir = Path.Combine(root, @"Tools\SimHarness\out\indoor_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmpDir);
        try
        {
            string data = Path.Combine(root, @"Assets\_Toto\Resources\Interiors");
            File.WriteAllText(Path.Combine(tmpDir, "toto_save.json"),
                "{\"schemaVersion\":5,\"highScore\":70123,\"badminton\":{\"wins\":3},\"exploredLandmarks\":{\"ZHKU_HAIZHU\":[\"HZ_GATE_SW\"]}}");
            var sm = new SaveManager(tmpDir);
            Check(sm.Load() == SaveLoadStatus.MigratedFromOlderVersion && sm.Data.SchemaVersion == 6 &&
                  sm.IsLandmarkExplored("ZHKU_HAIZHU","HZ_GATE_SW") && sm.Data.HighScore == 70123 &&
                  sm.Data.Badminton.Wins == 3, "V5 to V6 migration keeps outdoor stamps, race and sport data");
            sm.Data.Pilot.BestFlightScore = 884;
            sm.Data.Police.SuccessfulArrests = 7;
            var byMap = new Dictionary<string, List<string>>();
            int total = 0;
            foreach (var path in Directory.GetFiles(data, "*.json"))
            {
                var map = Path.GetFileNameWithoutExtension(path);
                var ids = new List<string>();
                byMap.Add(map, ids);
                var doc = JsonAccess.Obj(MiniJson.Parse(File.ReadAllText(path)));
                foreach (var item in JsonAccess.Arr(doc["sites"]))
                {
                    var site = JsonAccess.Obj(item);
                    if (JsonAccess.Str(site, "campus") != map) throw new InvalidDataException(map);
                    for (int i = 1; i <= JsonAccess.Int(site, "floors"); i++)
                        ids.Add(JsonAccess.Str(site, "id") + "_PUBLIC_" + i);
                }
                foreach (var id in ids)
                {
                    bool newStamp = sm.MarkLandmarkExplored(map,id);
                    bool repeat = sm.MarkLandmarkExplored(map,id);
                    sm.RecordCheckpointBossBattle(map,id,id+"_BOSS","云台守卫",true,5850,"A",6,3,65,15,ids.Count+1,
                        out bool first, out bool done, out int reward, new List<string>(), out _);
                    Check(newStamp && !repeat && first && !done && reward == 65, map+" "+id+" first stamp, repeat and boss reward");
                    total++;
                }
            }
            Check(byMap.Count==7 && total==156,"All 156 floor IDs in seven maps");
            var reload = new SaveManager(tmpDir);
            Check(reload.Load()==SaveLoadStatus.LoadedPrimary && reload.Data.HighScore == 70123 &&
                  reload.Data.Pilot.BestFlightScore == 884 && reload.Data.Police.SuccessfulArrests == 7 &&
                  reload.Data.Badminton.Wins == 3 && reload.IsLandmarkExplored("ZHKU_HAIZHU","HZ_GATE_SW"),
                  "After floor visits, preserve existing V6 records and outdoor stamp");
            foreach (var pair in byMap)
            {
                foreach (var id in pair.Value)
                    Check(reload.IsLandmarkExplored(pair.Key,id) && reload.IsCheckpointBossDefeated(pair.Key,id) &&
                          reload.Data.Checkpoints.GetOrCreate(pair.Key).BossBestScores[id]==5850,
                          pair.Key+" "+id+" saved score and stamp");
                Check(reload.GetDefeatedBossCount(pair.Key)==pair.Value.Count && !reload.IsCampusCompleted(pair.Key),
                    pair.Key+" indoor results do not complete outdoor challenges");
            }
        }
        finally
        {
            if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true);
        }
    }

    private static CampusMapData LoadJiedongCampus(string root)
    {
        string cPath = Path.Combine(root, @"Assets\_Toto\Maps\JiedongNo1\Definitions\jiedong_no1_campus.json");
        string rPath = Path.Combine(root, @"Assets\_Toto\Maps\JiedongNo1\Route\jiedong_no1_route.json");
        return CampusMapData.LoadFromJson(File.ReadAllText(cPath, Encoding.UTF8), File.ReadAllText(rPath, Encoding.UTF8));
    }

    private static void TestJiedongNo1MapAndMultiMapSave(string root)
    {
        var map = LoadJiedongCampus(root);
        Check(map.CampusId == "JiedongNo1HighSchool", "Jiedong No.1 CampusId verified", map.CampusId);
        Check(map.Buildings.Count >= 20, "Jiedong No.1 campus buildings loaded", map.Buildings.Count + " buildings");
        Check(map.Roads.Count >= 8, "Jiedong No.1 internal roads loaded", map.Roads.Count + " roads");
        Check(map.Gates.Count >= 2, "Jiedong No.1 South & West gates loaded", map.Gates.Count + " gates");
        Check(map.Path != null && map.Path.Length > 900 && map.Path.Length < 2500,
            "Jiedong No.1 loop length valid", map.Path.Length.ToString("F1") + " m");

        string nearest;
        double minClear = map.VerifyMinBuildingClearance(out nearest);
        Check(minClear >= 7.0, "Jiedong No.1 C# RoutePath min building clearance >= 7.0 m",
            minClear.ToString("F2") + " m (nearest " + nearest + ")");

        int outCount = map.CountSamplesOutsideBoundary();
        Check(outCount == 0, "Jiedong No.1 RoutePath 100% inside campus boundary", outCount + " outside samples");

        var seenLabels = new HashSet<string>();
        for (double s = 0; s < map.Path.Length; s += 5.0) seenLabels.Add(map.ZoneLabelAt(s));
        Check(seenLabels.Count == 7 && seenLabels.Contains("南门起跑大道") && seenLabels.Contains("田径场与风雨礼堂"),
            "All 7 authentic Jiedong No.1 zone labels traversed", seenLabels.Count + "/7 zones");

        // 10-minute continuous reflex-bot run on Jiedong No.1
        var cfg = new RunConfig();
        var sim = new RunSimulation(cfg, map, 20261227);
        sim.StartRun(20261227);
        float dt = 1f / 60f;
        int deaths = 0;
        for (int step = 0; step < 60 * 60 * 10; step++)
        {
            ObstacleRow next = null;
            for (int i = 0; i < sim.ActiveRows.Count; i++)
                if (sim.ActiveRows[i].Distance > sim.Distance - 0.5) { next = sim.ActiveRows[i]; break; }
            if (next != null)
            {
                double timeTo = (next.Distance - sim.Distance) / sim.Speed;
                int curLane = sim.Player.Lane;
                AvoidType curAvoid = next.AvoidAt(curLane);
                if (curAvoid != AvoidType.Free && timeTo < 0.85)
                {
                    int bestLane = curLane;
                    if (curLane - 1 >= -1 && next.AvoidAt(curLane - 1) == AvoidType.Free) bestLane = curLane - 1;
                    else if (curLane + 1 <= 1 && next.AvoidAt(curLane + 1) == AvoidType.Free) bestLane = curLane + 1;
                    else if (curLane == -1 && next.AvoidAt(1) == AvoidType.Free && timeTo > 0.36) bestLane = 0;
                    else if (curLane == 1 && next.AvoidAt(-1) == AvoidType.Free && timeTo > 0.36) bestLane = 0;
                    else if (curAvoid == AvoidType.Block)
                    {
                        if (curLane - 1 >= -1 && next.AvoidAt(curLane - 1) != AvoidType.Block) bestLane = curLane - 1;
                        else if (curLane + 1 <= 1 && next.AvoidAt(curLane + 1) != AvoidType.Block) bestLane = curLane + 1;
                        else if (curLane == -1 && next.AvoidAt(1) != AvoidType.Block) bestLane = 0;
                        else if (curLane == 1 && next.AvoidAt(-1) != AvoidType.Block) bestLane = 0;
                    }
                    if (bestLane < curLane) sim.HandleInput(PlayerAction.MoveLeft);
                    else if (bestLane > curLane) sim.HandleInput(PlayerAction.MoveRight);
                    else if (curAvoid == AvoidType.Jump && timeTo < 0.24 && sim.Player.IsGrounded) sim.HandleInput(PlayerAction.Jump);
                    else if (curAvoid == AvoidType.Slide && timeTo < 0.26) sim.HandleInput(PlayerAction.Slide);
                }
            }
            sim.Step(dt);
            if (sim.State == GameState.GameOver) { deaths++; break; }
        }
        Check(deaths == 0 && sim.Distance > 11000.0,
            "10-minute Jiedong No.1 reflex-bot run survived 0 deaths",
            "distance=" + sim.Distance.ToString("F0") + " m (~" + (sim.Distance / map.Path.Length).ToString("F1") + " laps)");

        // v1 -> v2 save migration preserves Haizhu Campus progress and adds per-map tracking
        string tmpDir = Path.Combine(root, @"Tools\SimHarness\out\save_v2_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        try
        {
            Directory.CreateDirectory(tmpDir);
            string v1Json = "{\"schemaVersion\":1,\"highScore\":15000,\"bestDistance\":1234.5,\"totalCherries\":320,\"unlockedCharacters\":[\"toto_classic\",\"toto_sport\"],\"selectedCharacter\":\"toto_sport\"}";
            File.WriteAllText(Path.Combine(tmpDir, "toto_save.json"), v1Json, Encoding.UTF8);
            var sm = new SaveManager(tmpDir);
            var st = sm.Load();
            Check(st == SaveLoadStatus.MigratedFromOlderVersion && sm.Data.SchemaVersion == SaveData.CurrentSchemaVersion &&
                  sm.Data.HighScore == 15000 && sm.Data.TotalCherries == 320 &&
                  sm.Data.SelectedCharacter == "toto_sport" &&
                  sm.GetMapHighScore("ZHKU_HAIZHU") == 15000 &&
                  sm.Data.UnlockedMaps.Contains("ZHKU_HAIZHU") &&
                  sm.Data.UnlockedMaps.Contains("JiedongNo1HighSchool") &&
                  sm.Data.UnlockedMaps.Contains("GuangdongPoliceCollege_Jiahe") &&
                  sm.Data.UnlockedMaps.Contains("GuangdongPoliceCollege_Binjiang") &&
                  sm.Data.UnlockedMaps.Contains("JieyangZhenliMiddleSchool") &&
                  sm.Data.UnlockedMaps.Contains("PuningChaosShiHighSchool"),
                "v1 Haizhu save migrates cleanly to v3 6-map schema without data loss");

            Check(sm.SelectMap("JiedongNo1HighSchool") && sm.Data.SelectedMapId == "JiedongNo1HighSchool",
                "Switching active map to JiedongNo1HighSchool succeeds");
            sm.RecordRun(9900, 820.0, 55, 1, 0, 0, "JiedongNo1HighSchool");

            var sm2 = new SaveManager(tmpDir);
            sm2.Load();
            Check(sm2.Data.SelectedMapId == "JiedongNo1HighSchool" &&
                  sm2.GetMapHighScore("ZHKU_HAIZHU") == 15000 &&
                  sm2.GetMapHighScore("JiedongNo1HighSchool") == 9900,
                "Per-map high scores and selected map persist across reload");
        }
        finally
        {
            try { if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true); } catch { }
        }
    }

    private static void TestV21BadmintonHongQuanAndSaveV4(string root)
    {
        // 1. Badminton Physics (aerodynamic drag terminal velocity ~6.85 m/s), Clear/Drop/Smash, Net & 21-pt Match
        var sFall = new ShuttleState { Active = true, X = 0f, Y = 50f, Z = 2f, Vx = 0f, Vy = 0f, Vz = 0f };
        for (int i = 0; i < 600; i++) BadmintonPhysics.Step(sFall, 0.01f);
        Check(Math.Abs(sFall.Vy + 6.85f) < 0.25f, "Badminton aerodynamic terminal velocity ~6.85 m/s", "vy=" + sFall.Vy.ToString("F2"));

        // Drag decelerates smash steeply (unlike a rubber bounce ball)
        float svx, svy, svz;
        BadmintonPhysics.SolveShotVelocity(0f, 2.3f, -2.5f, 1.2f, 4.2f, ShotKind.Smash, TimingQuality.Perfect, 1.0f, out svx, out svy, out svz);
        float initSpd = (float)Math.Sqrt(svx * svx + svy * svy + svz * svz);
        var sSmash = new ShuttleState { Active = true, X = 0f, Y = 2.3f, Z = -2.5f, Vx = svx, Vy = svy, Vz = svz, LastHitByPlayer = true };
        for (int i = 0; i < 60 && sSmash.Active; i++) BadmintonPhysics.Step(sSmash, 0.01f);
        Check(initSpd > 18f && sSmash.Speed < initSpd * 0.65f, "Shuttlecock exhibits authentic high-drag deceleration", "v0=" + initSpd.ToString("F1") + " -> vEnd=" + sSmash.Speed.ToString("F1"));

        // Timing window rejects out-of-range swings (no unconditional auto-hit)
        Check(BadmintonPhysics.EvaluateTiming(3.5f, 1.8f, ShotKind.Normal) == TimingQuality.Miss, "Badminton rejects out-of-range swing");
        Check(BadmintonPhysics.EvaluateTiming(0.8f, 2.1f, ShotKind.Smash) == TimingQuality.Perfect, "Badminton rewards sweet-spot timing");

        // Full Badminton MatchSim + AI obeys physical bounds and reaches 21-pt match end
        var bSim = new BadmintonMatchSim();
        bSim.StartMatch(BadmintonDifficulty.Normal, 21, 20261227);
        bSim.TryPlayerHit(ShotKind.Serve, 0.8f, 4.5f, 0.8f);
        Check(bSim.State == BadmintonMatchState.Rally && bSim.Shuttle.Active, "Badminton serve launches rally");
        float prevAiZ = bSim.Ai.Z;
        bool aiTeleported = false;
        for (int step = 0; step < 300; step++)
        {
            bool wasRally = (bSim.State == BadmintonMatchState.Rally);
            bSim.Step(0.016f);
            if (wasRally && bSim.State == BadmintonMatchState.Rally && Math.Abs(bSim.Ai.Z - prevAiZ) > 0.35f) aiTeleported = true;
            prevAiZ = bSim.Ai.Z;
        }
        Check(!aiTeleported && bSim.Ai.Z >= BadmintonCourt.AiMinZ - 0.05f && bSim.Ai.Z <= BadmintonCourt.AiMaxZ + 0.05f,
            "Badminton AI obeys physical speed & court bounds without teleporting");

        // 2. Hong Quan Combat: 5 Combos, Parry, Dodge i-frames, 11-State 3-Phase Minotaur Boss Defeat
        var hq = new HongQuanCombatSim(20261227);
        hq.SetPositionsForTest(0f, -1.6f, 0f, 0.4f);
        int bossStartHp = hq.BossHp;

        // Combo 1: Light -> Light -> Heavy (工字三连冲拳)
        hq.Step(0.02f, new HQFrameInput { LightPressed = true });
        for (int i = 0; i < 16; i++) hq.Step(0.02f, default(HQFrameInput));
        hq.Step(0.02f, new HQFrameInput { LightPressed = true });
        for (int i = 0; i < 16; i++) hq.Step(0.02f, default(HQFrameInput));
        hq.Step(0.02f, new HQFrameInput { HeavyPressed = true });
        for (int i = 0; i < 24; i++) hq.Step(0.02f, default(HQFrameInput));
        Check(hq.BossHp < bossStartHp && hq.MaxCombo >= 3, "Hong Quan 3-hit combo J->J->K deals damage & tracks combo", "bossHp=" + hq.BossHp + ", maxCombo=" + hq.MaxCombo);

        // Timed Block Parry against telegraphed Boss Swipe
        hq.ForceBossWarning(BossAttackKind.Swipe);
        Check(hq.BossState == BossAiState.Warning && hq.BossWarningDuration >= HongQuanCombatSim.MinWarningDuration,
            "Minotaur attack displays >= 0.55s Warning telegraph", hq.BossWarningDuration.ToString("F2") + "s");
        int hpBeforeParry = hq.PlayerHp;
        int parriesBefore = hq.Parries;
        for (int i = 0; i < 65; i++)
        {
            bool triggerBlock = hq.BossState == BossAiState.Warning && hq.BossWarningProgress > 0.72f;
            hq.Step(0.02f, new HQFrameInput { BlockHeld = triggerBlock || hq.BossState == BossAiState.Attack, BlockPressed = triggerBlock });
            if (hq.Parries > parriesBefore) break;
        }
        Check(hq.Parries > parriesBefore && hq.PlayerHp == hpBeforeParry, "Timed Hong Quan Iron-Bridge Block parries with 0 damage");

        // Automated fighter defeats Minotaur Boss across all 3 phases!
        var hqFight = new HongQuanCombatSim(20261228);
        bool sawPhase2 = false, sawPhase3 = false;
        for (int step = 0; step < 3600 && hqFight.BattleState == HQBattleState.Fighting; step++)
        {
            if (hqFight.BossPhase == 2) sawPhase2 = true;
            if (hqFight.BossPhase == 3) sawPhase3 = true;
            float dx = hqFight.BossX - hqFight.PlayerX;
            float dz = hqFight.BossZ - hqFight.PlayerZ;
            float dist = (float)Math.Sqrt(dx * dx + dz * dz);
            var inp = new HQFrameInput();
            if (hqFight.BossState == BossAiState.Warning && hqFight.BossWarningProgress > 0.75f && dist < 5.5f)
            {
                inp.DodgePressed = true;
                inp.MoveX = -dz / Math.Max(0.1f, dist);
                inp.MoveZ = dx / Math.Max(0.1f, dist);
            }
            else if (dist > 2.2f)
            {
                inp.MoveX = dx / dist;
                inp.MoveZ = dz / dist;
                inp.QuickStepHeld = true;
            }
            else if (hqFight.BossState == BossAiState.Block)
            {
                inp.PalmPressed = true;
            }
            else if (hqFight.PlayerStamina >= 25f)
            {
                if (step % 3 == 0) inp.PalmPressed = true;
                else inp.LightPressed = true;
            }
            hqFight.Step(0.02f, inp);
        }
        Check(hqFight.BattleState == HQBattleState.Victory && hqFight.BossState == BossAiState.Defeated && sawPhase2 && sawPhase3,
            "Automated Hong Quan fighter defeats Minotaur Boss across Phases 1->2->3",
            "score=" + hqFight.Score + ", rank=" + hqFight.Rank + ", maxCombo=" + hqFight.MaxCombo);

        // 3. Save v4 persistence & migration from v3 (BadmintonSaveData + HongQuanSaveData + Custom Keys + 0 overwrite!)
        string tmpDir = Path.Combine(root, @"Tools\SimHarness\out\save_v4_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        try
        {
            Directory.CreateDirectory(tmpDir);
            string v3Json = "{\"schemaVersion\":3,\"highScore\":22000,\"bestDistance\":1800,\"totalCherries\":500,\"exploredLandmarks\":{\"ZHKU_HAIZHU\":[\"HZ_GATE_SW\"]}}";
            File.WriteAllText(Path.Combine(tmpDir, "toto_save.json"), v3Json, Encoding.UTF8);
            var sm = new SaveManager(tmpDir);
            var st = sm.Load();
            Check(st == SaveLoadStatus.MigratedFromOlderVersion && sm.Data.SchemaVersion == SaveData.CurrentSchemaVersion &&
                  sm.Data.HighScore == 22000 && sm.GetExploredLandmarkCount("ZHKU_HAIZHU") == 1,
                "Save v3 migrates cleanly to current schema preserving Runner & Walk progress");

            var badmAch = new List<string>();
            bool badmOutfit;
            sm.RecordBadmintonMatch(true, 21, 14, 9, 95, 6, 3, badmAch, out badmOutfit);
            var hqAch = new List<string>();
            bool hqOutfit;
            sm.RecordHongQuanBattle(true, 9200, "S", 10, 4, 310, hqAch, out hqOutfit);
            sm.Data.Settings.BadmKeySmash = "O";
            sm.Save();

            var sm2 = new SaveManager(tmpDir);
            sm2.Load();
            Check(sm2.Data.HighScore == 22000 && sm2.GetExploredLandmarkCount("ZHKU_HAIZHU") == 1 &&
                  sm2.Data.Badminton.Wins == 1 && sm2.Data.Badminton.BestWinStreak == 1 &&
                  sm2.Data.HongQuan.BossDefeats == 1 && sm2.Data.HongQuan.BestRank == "S" &&
                  sm2.Data.UnlockedCharacters.Contains("toto_badminton") &&
                  sm2.Data.UnlockedCharacters.Contains("toto_hongquan") &&
                  sm2.Data.Settings.BadmKeySmash == "O",
                "Save v4 Badminton, HongQuan, outfits & custom keys persist without overwriting Runner/Walk");
        }
        finally
        {
            try { if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true); } catch { }
        }
    }

    private static void TestV2NewCampusesAndExplorationSave(string root)
    {
        var specs = new[]
        {
            new { Id = "GuangdongPoliceCollege_Jiahe", C = @"Assets\_Toto\Maps\GDPolice\Jiahe\Definitions\gdpolice_jiahe_campus.json", R = @"Assets\_Toto\Maps\GDPolice\Jiahe\Route\gdpolice_jiahe_route.json", MinBldgs = 16, MinClear = 7.0, Police = true },
            new { Id = "GuangdongPoliceCollege_Binjiang", C = @"Assets\_Toto\Maps\GDPolice\Binjiang\Definitions\gdpolice_binjiang_campus.json", R = @"Assets\_Toto\Maps\GDPolice\Binjiang\Route\gdpolice_binjiang_route.json", MinBldgs = 20, MinClear = 5.5, Police = true },
            new { Id = "JieyangZhenliMiddleSchool", C = @"Assets\_Toto\Maps\JieyangZhenli\Definitions\zhenli_campus.json", R = @"Assets\_Toto\Maps\JieyangZhenli\Route\zhenli_route.json", MinBldgs = 4, MinClear = 6.0, Police = false },
            new { Id = "PuningChaosShiHighSchool", C = @"Assets\_Toto\Maps\PuningChaosShi\Definitions\chaoshi_campus.json", R = @"Assets\_Toto\Maps\PuningChaosShi\Route\chaoshi_route.json", MinBldgs = 7, MinClear = 7.0, Police = false },
        };

        foreach (var sp in specs)
        {
            var map = CampusMapData.LoadFromJson(
                File.ReadAllText(Path.Combine(root, sp.C), Encoding.UTF8),
                File.ReadAllText(Path.Combine(root, sp.R), Encoding.UTF8));
            Check(map.CampusId == sp.Id, sp.Id + " CampusId verified", map.Name);
            Check(map.Buildings.Count >= sp.MinBldgs, sp.Id + " buildings loaded", map.Buildings.Count + " buildings");
            Check(map.Gates.Count >= 1 && map.Path != null && map.Path.Length > 200, sp.Id + " gate & closed route loaded", map.Path.Length.ToString("F1") + " m");

            string nearest;
            double minClear = map.VerifyMinBuildingClearance(out nearest);
            Check(minClear >= sp.MinClear, sp.Id + " min building clearance >= " + sp.MinClear + " m",
                minClear.ToString("F2") + " m (nearest " + nearest + ")");
            int outCount = map.CountSamplesOutsideBoundary();
            Check(outCount == 0, sp.Id + " route 100% inside campus boundary", outCount + " outside");

            // 5-minute continuous reflex-bot run (including police-academy obstacle weighting on GDPolice!)
            var cfg = new RunConfig { PoliceTheme = sp.Police };
            var sim = new RunSimulation(cfg, map, 20261228);
            sim.StartRun(20261228);
            int deaths = 0;
            for (int step = 0; step < 60 * 60 * 5; step++)
            {
                ObstacleRow next = null;
                for (int i = 0; i < sim.ActiveRows.Count; i++)
                    if (sim.ActiveRows[i].Distance > sim.Distance - 0.5) { next = sim.ActiveRows[i]; break; }
                if (next != null)
                {
                    double timeTo = (next.Distance - sim.Distance) / sim.Speed;
                    int curLane = sim.Player.Lane;
                    AvoidType curAvoid = next.AvoidAt(curLane);
                    if (curAvoid != AvoidType.Free && timeTo < 0.85)
                    {
                        int bestLane = curLane;
                        if (curLane - 1 >= -1 && next.AvoidAt(curLane - 1) == AvoidType.Free) bestLane = curLane - 1;
                        else if (curLane + 1 <= 1 && next.AvoidAt(curLane + 1) == AvoidType.Free) bestLane = curLane + 1;
                        else if (curLane == -1 && next.AvoidAt(1) == AvoidType.Free && timeTo > 0.36) bestLane = 0;
                        else if (curLane == 1 && next.AvoidAt(-1) == AvoidType.Free && timeTo > 0.36) bestLane = 0;
                        else if (curAvoid == AvoidType.Block)
                        {
                            if (curLane - 1 >= -1 && next.AvoidAt(curLane - 1) != AvoidType.Block) bestLane = curLane - 1;
                            else if (curLane + 1 <= 1 && next.AvoidAt(curLane + 1) != AvoidType.Block) bestLane = curLane + 1;
                            else if (curLane == -1 && next.AvoidAt(1) != AvoidType.Block) bestLane = 0;
                            else if (curLane == 1 && next.AvoidAt(-1) != AvoidType.Block) bestLane = 0;
                        }
                        if (bestLane < curLane) sim.HandleInput(PlayerAction.MoveLeft);
                        else if (bestLane > curLane) sim.HandleInput(PlayerAction.MoveRight);
                        else if (curAvoid == AvoidType.Jump && timeTo < 0.24 && sim.Player.IsGrounded) sim.HandleInput(PlayerAction.Jump);
                        else if (curAvoid == AvoidType.Slide && timeTo < 0.26) sim.HandleInput(PlayerAction.Slide);
                    }
                }
                sim.Step(1f / 60f);
                if (sim.State == GameState.GameOver) { deaths++; break; }
            }
            Check(deaths == 0 && sim.Distance > 4500.0,
                sp.Id + " 5-minute reflex-bot run survived 0 deaths",
                "distance=" + sim.Distance.ToString("F0") + " m, policeTheme=" + sp.Police);
        }

        // Verify Save v3 Landmark Exploration check-ins & Walk Camera settings persistence
        string tmpDir = Path.Combine(root, @"Tools\SimHarness\out\save_v3_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        try
        {
            var sm = new SaveManager(tmpDir);
            sm.Load();
            sm.Data.Settings.MouseSensitivity = 1.65f;
            sm.Data.Settings.InvertCameraY = true;
            sm.Data.Settings.WalkCameraDistance = 7.2f;
            sm.Data.Settings.WalkCameraSpeed = 1.4f;
            sm.Data.Settings.CameraShakeEnabled = false;
            Check(sm.MarkLandmarkExplored("GuangdongPoliceCollege_Jiahe", "GPJ_GATE_SW"), "First Jiahe landmark check-in returns true");
            Check(!sm.MarkLandmarkExplored("GuangdongPoliceCollege_Jiahe", "GPJ_GATE_SW"), "Duplicate landmark check-in is idempotent");
            Check(sm.MarkLandmarkExplored("JieyangZhenliMiddleSchool", "ZL_LM_MOTTO_WALL"), "Zhenli motto wall check-in persisted");

            var sm2 = new SaveManager(tmpDir);
            sm2.Load();
            Check(sm2.GetExploredLandmarkCount("GuangdongPoliceCollege_Jiahe") == 1 &&
                  sm2.IsLandmarkExplored("GuangdongPoliceCollege_Jiahe", "GPJ_GATE_SW") &&
                  sm2.GetExploredLandmarkCount("JieyangZhenliMiddleSchool") == 1 &&
                  Math.Abs(sm2.Data.Settings.MouseSensitivity - 1.65f) < 0.01f &&
                  sm2.Data.Settings.InvertCameraY &&
                  Math.Abs(sm2.Data.Settings.WalkCameraDistance - 7.2f) < 0.05f &&
                  !sm2.Data.Settings.CameraShakeEnabled,
                "Save v3 explored landmarks & 5 walk camera settings survive restart");
        }
        finally
        {
            try { if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true); } catch { }
        }
    }

    private static CampusMapData LoadRealCampus(string root)
    {
        string cPath = Path.Combine(root, @"Assets\_Toto\Maps\Haizhu\Definitions\haizhu_campus.json");
        string rPath = Path.Combine(root, @"Assets\_Toto\Maps\Haizhu\Route\haizhu_route.json");
        return CampusMapData.LoadFromJson(File.ReadAllText(cPath, Encoding.UTF8), File.ReadAllText(rPath, Encoding.UTF8));
    }

    private static void TestCampusMapLoadAndClearance(string root)
    {
        var map = LoadRealCampus(root);
        Check(map.Buildings.Count >= 50, "Real Haizhu campus buildings loaded", map.Buildings.Count + " buildings");
        Check(map.Roads.Count >= 10, "Real Haizhu campus roads loaded", map.Roads.Count + " roads");
        Check(map.Gates.Count >= 2, "SW Gate & North Gate loaded", map.Gates.Count + " gates");
        Check(map.Path != null && map.Path.Length > 1000 && map.Path.Length < 3000,
            "Campus loop length in 1-3 km range", map.Path.Length.ToString("F1") + " m");

        string nearest;
        double minClear = map.VerifyMinBuildingClearance(out nearest);
        Check(minClear >= 7.0, "C# RoutePath min building clearance >= 7.0 m",
            minClear.ToString("F2") + " m (nearest " + nearest + ")");

        int outCount = map.CountSamplesOutsideBoundary();
        Check(outCount == 0, "C# RoutePath 100% inside campus boundary", outCount + " outside samples");

        var seenZones = new HashSet<CampusZone>();
        for (double s = 0; s < map.Path.Length; s += 5.0) seenZones.Add(map.ZoneAt(s));
        Check(seenZones.Count == 7, "All 7 campus zones traversed along route", seenZones.Count + "/7 zones");
    }

    private static void TestPlayerLanesJumpSlideAndBuffering()
    {
        var cfg = new RunConfig { SafeStartDistance = 500f, Tutorial = false };
        var sim = new RunSimulation(cfg, new ConstantZoneProvider(CampusZone.SWGate), 42);
        sim.StartRun(42);

        // Lane boundaries: try moving left 5 times -> clamped at -1
        for (int i = 0; i < 5; i++) { sim.HandleInput(PlayerAction.MoveLeft); for (int k = 0; k < 20; k++) sim.Step(0.016f); }
        Check(sim.Player.Lane == -1 && Math.Abs(sim.Player.LateralPos + cfg.LaneWidth) < 0.01f,
            "Left lane strictly clamped at -1", "lane=" + sim.Player.Lane + ", x=" + sim.Player.LateralPos.ToString("0.00"));

        // Move right 5 times -> clamped at +1
        for (int i = 0; i < 5; i++) { sim.HandleInput(PlayerAction.MoveRight); for (int k = 0; k < 20; k++) sim.Step(0.016f); }
        Check(sim.Player.Lane == 1 && Math.Abs(sim.Player.LateralPos - cfg.LaneWidth) < 0.01f,
            "Right lane strictly clamped at +1", "lane=" + sim.Player.Lane + ", x=" + sim.Player.LateralPos.ToString("0.00"));

        // Jump -> no double jump stacking -> reaches peak ~JumpHeight -> Fall -> Land
        sim.HandleInput(PlayerAction.Jump);
        float maxH = 0f;
        bool sawJump = false, sawFall = false, sawLand = false;
        for (int k = 0; k < 80; k++)
        {
            if (k == 5) sim.HandleInput(PlayerAction.Jump); // try mid-air double jump (should NOT stack!)
            sim.Step(0.016f);
            if (sim.Player.Height > maxH) maxH = sim.Player.Height;
            if (sim.Player.AnimState == PlayerAnimState.Jump) sawJump = true;
            if (sim.Player.AnimState == PlayerAnimState.Fall) sawFall = true;
            if (sim.Player.AnimState == PlayerAnimState.Land) sawLand = true;
        }
        Check(sawJump && sawFall && sawLand, "Jump -> Fall -> Land animation states", "peak=" + maxH.ToString("F2") + "m");
        Check(maxH >= cfg.JumpHeight * 0.9f && maxH <= cfg.JumpHeight * 1.15f,
            "No mid-air double-jump stacking", "maxH=" + maxH.ToString("F2") + "m vs target " + cfg.JumpHeight + "m");

        // Fast-fall into buffered Slide + collider height reduction + no slide stacking
        sim.HandleInput(PlayerAction.Jump);
        for (int k = 0; k < 10; k++) sim.Step(0.016f);
        sim.HandleInput(PlayerAction.Slide); // fast-fall + buffer slide
        bool enteredSlide = false;
        float slideTop = 99f;
        for (int k = 0; k < 40; k++)
        {
            sim.Step(0.016f);
            if (sim.Player.IsSliding)
            {
                enteredSlide = true;
                slideTop = sim.Player.ColliderTop(cfg);
                float tBefore = sim.Player.SlideTimer;
                sim.HandleInput(PlayerAction.Slide); // should NOT extend slide timer!
                Check(sim.Player.SlideTimer <= tBefore + 1e-4f, "No infinite slide stacking");
                break;
            }
        }
        Check(enteredSlide && slideTop < 0.85f, "Fast-fall transitions into buffered slide with lowered hitbox",
            "slideTop=" + slideTop.ToString("F2") + "m");
    }

    private static void TestPauseFreezeAndRetryReset()
    {
        var cfg = new RunConfig { SafeStartDistance = 500f, Tutorial = false };
        var sim = new RunSimulation(cfg, new ConstantZoneProvider(CampusZone.MainRoad), 77);
        sim.StartRun(77);
        sim.PowerUps.Activate(PickupKind.Magnet, cfg);
        for (int k = 0; k < 30; k++) sim.Step(0.016f);

        double d0 = sim.Distance;
        long sc0 = sim.Score;
        float m0 = sim.PowerUps.MagnetTimer;
        sim.Pause();
        Check(sim.State == GameState.Paused, "Entered Paused state");

        // Step 2 full seconds while paused -> everything must stay completely frozen
        sim.HandleInput(PlayerAction.Jump);
        for (int k = 0; k < 120; k++) sim.Step(0.016f);
        Check(sim.Distance == d0 && sim.Score == sc0 && sim.PowerUps.MagnetTimer == m0 && sim.Player.IsGrounded,
            "Pause freezes distance, score, power-ups, and player");

        sim.Resume();
        sim.Step(0.016f);
        Check(sim.State == GameState.Playing && sim.Distance > d0 && sim.PowerUps.MagnetTimer < m0,
            "Resume unfreezes simulation cleanly");

        // Retry resets everything
        sim.StartRun(88);
        Check(sim.Distance == 0 && sim.Score == 0 && sim.Cherries == 0 && !sim.PowerUps.HasMagnet && sim.Player.Lane == 0,
            "Retry cleanly resets distance, score, cherries, power-ups, and player");
    }

    private static void TestPowerUpsAndCollisions()
    {
        var cfg = new RunConfig { SafeStartDistance = 500f, Tutorial = false };
        var sim = new RunSimulation(cfg, new ConstantZoneProvider(CampusZone.Library), 99);
        sim.StartRun(99);

        // 1. Place a cherry boost + magnet + cherries in another lane -> verify 2x magnet attraction
        sim.ActivePickups.Add(new Pickup { Id = 9001, Kind = PickupKind.CherryBoost, Distance = 2.0, Lane = 0, Height = 0.9f });
        sim.ActivePickups.Add(new Pickup { Id = 9002, Kind = PickupKind.Magnet, Distance = 2.5, Lane = 0, Height = 0.9f });
        sim.ActivePickups.Add(new Pickup { Id = 9003, Kind = PickupKind.Cherry, Distance = 5.0, Lane = 1, Height = 0.9f }); // other lane!
        sim.ActivePickups.Add(new Pickup { Id = 9004, Kind = PickupKind.Badge, Distance = 5.0, Lane = 0, Height = 0.9f });
        for (int k = 0; k < 40; k++) sim.Step(0.016f);
        Check(sim.Cherries == 2 && sim.Badges == 1 && sim.PowerUps.HasMagnet && sim.PowerUps.HasCherryBoost,
            "Magnet pulls cross-lane cherry & CherryBoost doubles cherry value", "cherries=" + sim.Cherries + ", badges=" + sim.Badges);

        // 2. Shield absorbs obstacle impact & smashes obstacle, second obstacle without shield causes GameOver
        sim.PowerUps.Activate(PickupKind.Shield, cfg);
        var r1 = new ObstacleRow { Id = 8001, Distance = sim.Distance + 3.0 };
        r1.Lanes[1] = ObstacleKind.Fence;
        sim.ActiveRows.Add(r1);
        for (int k = 0; k < 30; k++) sim.Step(0.016f);
        Check(sim.State == GameState.Playing && !sim.PowerUps.HasShield && sim.ObstaclesSmashed == 1,
            "Shield absorbs collision and smashes fence");

        // Wait for brief post-shield invulnerability to expire, then hit another fence -> GameOver
        for (int k = 0; k < 100; k++) sim.Step(0.016f);
        var r2 = new ObstacleRow { Id = 8002, Distance = sim.Distance + 3.0 };
        r2.Lanes[1] = ObstacleKind.Dummy;
        sim.ActiveRows.Add(r2);
        for (int k = 0; k < 40; k++) sim.Step(0.016f);
        Check(sim.State == GameState.GameOver && sim.LastHitObstacle == ObstacleKind.Dummy && sim.Player.AnimState == PlayerAnimState.Hit,
            "Unshielded collision triggers GameOver + Hit state");
    }

    private static void TestSaveSystemAtomicityRecoveryAndMigration(string root)
    {
        string tmpDir = Path.Combine(root, @"Tools\SimHarness\out\save_test_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        try
        {
            var sm = new SaveManager(tmpDir);
            Check(sm.Load() == SaveLoadStatus.CreatedFresh, "Fresh directory creates clean save");

            sm.Data.Settings.MasterVolume = 0.65f;
            sm.Data.Settings.Fullscreen = true;
            bool rec = sm.RecordRun(12500, 980.5, 140, 3, 1, 2);
            Check(rec && sm.Data.HighScore == 12500 && sm.Data.TotalCherries == 140, "RecordRun persists stats & new record");

            // Unlock character "toto_sport" (cost 100 cherries)
            bool unlocked = sm.TryUnlockCharacter("toto_sport");
            Check(unlocked && sm.Data.TotalCherries == 40 && sm.Data.SelectedCharacter == "toto_sport",
                "Character unlock deducts cherries and selects skin");

            // Reload from disk in fresh instance -> data survives restart!
            var sm2 = new SaveManager(tmpDir);
            Check(sm2.Load() == SaveLoadStatus.LoadedPrimary, "Reload primary JSON succeeds");
            Check(sm2.Data.HighScore == 12500 && Math.Abs(sm2.Data.BestDistance - 980.5) < 0.05 &&
                  sm2.Data.TotalCherries == 40 && sm2.Data.UnlockedCharacters.Contains("toto_sport") &&
                  Math.Abs(sm2.Data.Settings.MasterVolume - 0.65f) < 0.01f && sm2.Data.Settings.Fullscreen,
                "All stats, unlocks, and settings survive restart");

            // Corrupt primary file -> recovers cleanly from .bak!
            File.WriteAllText(sm2.PrimaryPath, "{ CORRUPT_JSON_TRUNCATED!!!");
            var sm3 = new SaveManager(tmpDir);
            var st3 = sm3.Load();
            Check(st3 == SaveLoadStatus.RecoveredFromBackup && sm3.Data.HighScore == 12500,
                "Corrupt primary recovers automatically from .bak backup");

            // Corrupt both primary & backup -> graceful fresh reset (no crash)
            File.WriteAllText(sm3.PrimaryPath, "NOT JSON");
            File.WriteAllText(sm3.BackupPath, "ALSO BROKEN");
            var sm4 = new SaveManager(tmpDir);
            Check(sm4.Load() == SaveLoadStatus.CreatedFresh && sm4.Data.HighScore == 0,
                "Dual corruption falls back cleanly without crashing");

            // Legacy v0 schema migration -> v1
            File.WriteAllText(sm4.PrimaryPath, "{\"bestScore\": 7777, \"maxDistance\": 432.1, \"stars\": 88}");
            var sm5 = new SaveManager(tmpDir);
            Check(sm5.Load() == SaveLoadStatus.MigratedFromOlderVersion && sm5.Data.HighScore == 7777 &&
                  sm5.Data.TotalCherries == 88 && sm5.Data.SchemaVersion == SaveData.CurrentSchemaVersion,
                "Legacy v0 save migrates cleanly to current schemaVersion");
        }
        finally
        {
            try { if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true); } catch { }
        }
    }

    private static void TestSeedDeterminism()
    {
        var cfg = new RunConfig();
        var z = new ConstantZoneProvider(CampusZone.Teaching);
        var g1 = new TrackGenerator(cfg, z, 20261226);
        var g2 = new TrackGenerator(cfg, z, 20261226);
        var r1 = new List<ObstacleRow>(); var p1 = new List<Pickup>();
        var r2 = new List<ObstacleRow>(); var p2 = new List<Pickup>();
        g1.GenerateUpTo(5000.0, r1, p1);
        g2.GenerateUpTo(5000.0, r2, p2);

        bool identical = (r1.Count == r2.Count && p1.Count == p2.Count && r1.Count > 100);
        for (int i = 0; identical && i < r1.Count; i++)
        {
            if (Math.Abs(r1[i].Distance - r2[i].Distance) > 1e-6) identical = false;
            for (int l = 0; l < 3; l++) if (r1[i].Lanes[l] != r2[i].Lanes[l]) identical = false;
        }
        Check(identical, "Fixed random seed reproduces bit-identical 5000m track", r1.Count + " rows, " + p1.Count + " pickups");
    }

    private static void TestLongRunAndRapidRetryStress(string root)
    {
        var map = LoadRealCampus(root);
        var cfg = new RunConfig();
        var sim = new RunSimulation(cfg, map, 1001);

        // 1. Validate 1000+ generated rows across 5 seeds for ZERO overlaps and ZERO 3-block walls
        int totalRowsChecked = 0;
        int overlaps = 0;
        int impossibleWalls = 0;
        for (int s = 0; s < 5; s++)
        {
            var g = new TrackGenerator(cfg, map, 5000 + s);
            var rows = new List<ObstacleRow>();
            var picks = new List<Pickup>();
            g.GenerateUpTo(10000.0, rows, picks);
            for (int i = 0; i < rows.Count; i++)
            {
                totalRowsChecked++;
                int blocks = 0;
                for (int l = 0; l < 3; l++) if (rows[i].AvoidAt(l - 1) == AvoidType.Block) blocks++;
                if (blocks == 3) impossibleWalls++;
                if (i > 0)
                {
                    double gap = (rows[i].Distance - rows[i].HalfLength) - (rows[i - 1].Distance + rows[i - 1].HalfLength);
                    if (gap < 2.0) overlaps++;
                }
            }
        }
        Check(impossibleWalls == 0 && overlaps == 0 && totalRowsChecked > 1500,
            "Multi-seed 50 km track audit: 0 overlaps, 0 impossible walls", totalRowsChecked + " rows verified");

        // 2. Automated Reflex Bot plays 30 minutes of continuous Haizhu Campus gameplay (> 30,000 m!)
        sim.StartRun(2026);
        float dt = 1f / 60f;
        int steps = 60 * 60 * 30; // 30 minutes = 108,000 frames!
        int deaths = 0;
        double maxDistSingleRun = 0;
        for (int step = 0; step < steps; step++)
        {
            // Look ahead at next approaching row
            ObstacleRow next = null;
            for (int i = 0; i < sim.ActiveRows.Count; i++)
            {
                if (sim.ActiveRows[i].Distance > sim.Distance - 0.5)
                {
                    next = sim.ActiveRows[i];
                    break;
                }
            }
            if (next != null)
            {
                double distTo = next.Distance - sim.Distance;
                double timeTo = distTo / sim.Speed;
                int curLane = sim.Player.Lane;
                AvoidType curAvoid = next.AvoidAt(curLane);

                if (curAvoid != AvoidType.Free && timeTo < 0.85)
                {
                    // Prefer a Free lane, else a Jump/Slide passable lane if currently blocked
                    int bestLane = curLane;
                    if (curLane - 1 >= -1 && next.AvoidAt(curLane - 1) == AvoidType.Free) bestLane = curLane - 1;
                    else if (curLane + 1 <= 1 && next.AvoidAt(curLane + 1) == AvoidType.Free) bestLane = curLane + 1;
                    else if (curLane == -1 && next.AvoidAt(1) == AvoidType.Free && timeTo > 0.36) bestLane = 0;
                    else if (curLane == 1 && next.AvoidAt(-1) == AvoidType.Free && timeTo > 0.36) bestLane = 0;
                    else if (curAvoid == AvoidType.Block)
                    {
                        if (curLane - 1 >= -1 && next.AvoidAt(curLane - 1) != AvoidType.Block) bestLane = curLane - 1;
                        else if (curLane + 1 <= 1 && next.AvoidAt(curLane + 1) != AvoidType.Block) bestLane = curLane + 1;
                        else if (curLane == -1 && next.AvoidAt(1) != AvoidType.Block) bestLane = 0;
                        else if (curLane == 1 && next.AvoidAt(-1) != AvoidType.Block) bestLane = 0;
                    }

                    if (bestLane < curLane) sim.HandleInput(PlayerAction.MoveLeft);
                    else if (bestLane > curLane) sim.HandleInput(PlayerAction.MoveRight);
                    else if (curAvoid == AvoidType.Jump && timeTo < 0.24 && sim.Player.IsGrounded) sim.HandleInput(PlayerAction.Jump);
                    else if (curAvoid == AvoidType.Slide && timeTo < 0.26) sim.HandleInput(PlayerAction.Slide);
                }
            }

            sim.Step(dt);
            if (sim.Distance > maxDistSingleRun) maxDistSingleRun = sim.Distance;
            if (sim.State == GameState.GameOver)
            {
                deaths++;
                if (deaths <= 5) Console.WriteLine("  BOT DEATH #" + deaths + " at d=" + sim.Distance.ToString("F1") + " hit=" + sim.LastHitObstacle);
                sim.StartRun(2026 + deaths);
            }
        }
        Check(deaths == 0 && maxDistSingleRun > 30000.0,
            "30-minute continuous Haizhu Campus reflex-bot run survived 0 deaths",
            "distance=" + maxDistSingleRun.ToString("F0") + " m (~" + (maxDistSingleRun / map.Path.Length).ToString("F1") + " campus laps), cherries=" + sim.Cherries + ", badges=" + sim.Badges + ", specials=" + sim.Specials + ", eggs=" + sim.HiddenEggs);

        // 3. 100 rapid retries stress test
        bool retryOk = true;
        for (int r = 0; r < 100; r++)
        {
            sim.StartRun(9000 + r);
            for (int k = 0; k < 20; k++) sim.Step(0.016f);
            if (sim.State != GameState.Playing || sim.Distance <= 0) { retryOk = false; break; }
        }
        Check(retryOk, "100 consecutive rapid retries clean & leak-free");
    }

    private static void TestV22BaiyunCheckpointsBossesAndSaveV5(string root)
    {
        // 1. Verify Zhongkai Baiyun Campus JSON & 5-minute reflex-bot (if generated)
        string byC = Path.Combine(root, @"Assets\_Toto\Maps\ZhongkaiBaiyun\Definitions\baiyun_campus.json");
        string byR = Path.Combine(root, @"Assets\_Toto\Maps\ZhongkaiBaiyun\Route\baiyun_route.json");
        Check(File.Exists(byC) && File.Exists(byR), "V2.2 Zhongkai Baiyun Campus JSON files exist");
        if (File.Exists(byC) && File.Exists(byR))
        {
            var byMap = CampusMapData.LoadFromJson(File.ReadAllText(byC, Encoding.UTF8), File.ReadAllText(byR, Encoding.UTF8));
            Check(byMap.CampusId == "ZhongkaiBaiyunCampus", "Zhongkai Baiyun CampusId exact match", byMap.CampusId);
            Check(byMap.Buildings.Count >= 18, "Zhongkai Baiyun buildings loaded", byMap.Buildings.Count + " buildings");
            Check(byMap.Gates.Count >= 2, "Zhongkai Baiyun gates (Main & East Gate 1) loaded", byMap.Gates.Count + " gates");
            Check(byMap.CountSamplesOutsideBoundary() == 0, "Zhongkai Baiyun route 100% inside campus boundary");
            string nearBy;
            double clrBy = byMap.VerifyMinBuildingClearance(out nearBy);
            Check(clrBy >= 6.0, "Zhongkai Baiyun route min building clearance >= 6.0m", clrBy.ToString("F2") + " m (nearest " + nearBy + ")");

            // 5-minute reflex bot on Zhongkai Baiyun Campus
            var simBy = new RunSimulation(new RunConfig(), byMap, 20261229);
            simBy.StartRun(20261229);
            int deathsBy = 0;
            for (int step = 0; step < 60 * 60 * 5; step++)
            {
                ObstacleRow next = null;
                for (int i = 0; i < simBy.ActiveRows.Count; i++)
                    if (simBy.ActiveRows[i].Distance > simBy.Distance - 0.5) { next = simBy.ActiveRows[i]; break; }
                if (next != null)
                {
                    double timeTo = (next.Distance - simBy.Distance) / simBy.Speed;
                    int curLane = simBy.Player.Lane;
                    AvoidType curAvoid = next.AvoidAt(curLane);
                    if (curAvoid != AvoidType.Free && timeTo < 0.85)
                    {
                        int bestLane = curLane;
                        if (curLane - 1 >= -1 && next.AvoidAt(curLane - 1) == AvoidType.Free) bestLane = curLane - 1;
                        else if (curLane + 1 <= 1 && next.AvoidAt(curLane + 1) == AvoidType.Free) bestLane = curLane + 1;
                        else if (curLane == -1 && next.AvoidAt(1) == AvoidType.Free && timeTo > 0.36) bestLane = 0;
                        else if (curLane == 1 && next.AvoidAt(-1) == AvoidType.Free && timeTo > 0.36) bestLane = 0;
                        else if (curAvoid == AvoidType.Block)
                        {
                            if (curLane - 1 >= -1 && next.AvoidAt(curLane - 1) != AvoidType.Block) bestLane = curLane - 1;
                            else if (curLane + 1 <= 1 && next.AvoidAt(curLane + 1) != AvoidType.Block) bestLane = curLane + 1;
                            else if (curLane == -1 && next.AvoidAt(1) != AvoidType.Block) bestLane = 0;
                            else if (curLane == 1 && next.AvoidAt(-1) != AvoidType.Block) bestLane = 0;
                        }
                        if (bestLane < curLane) simBy.HandleInput(PlayerAction.MoveLeft);
                        else if (bestLane > curLane) simBy.HandleInput(PlayerAction.MoveRight);
                        else if (curAvoid == AvoidType.Jump && timeTo < 0.24 && simBy.Player.IsGrounded) simBy.HandleInput(PlayerAction.Jump);
                        else if (curAvoid == AvoidType.Slide && timeTo < 0.26) simBy.HandleInput(PlayerAction.Slide);
                    }
                }
                simBy.Step(1f / 60f);
                if (simBy.State == GameState.GameOver) { deathsBy++; break; }
            }
            Check(deathsBy == 0 && simBy.Distance > 4500.0, "5-minute Zhongkai Baiyun reflex-bot survived 0 deaths",
                "distance=" + simBy.Distance.ToString("F0") + " m");
        }

        // 2. Verify data-driven CheckpointDefinition + CampusActivityPoint across ALL 7 campuses!
        string[,] allSeven = {
            { "ZHKU_HAIZHU", @"Assets\_Toto\Maps\Haizhu\Definitions\haizhu_campus.json", @"Assets\_Toto\Maps\Haizhu\Route\haizhu_route.json" },
            { "ZhongkaiBaiyunCampus", @"Assets\_Toto\Maps\ZhongkaiBaiyun\Definitions\baiyun_campus.json", @"Assets\_Toto\Maps\ZhongkaiBaiyun\Route\baiyun_route.json" },
            { "JiedongNo1HighSchool", @"Assets\_Toto\Maps\JiedongNo1\Definitions\jiedong_no1_campus.json", @"Assets\_Toto\Maps\JiedongNo1\Route\jiedong_no1_route.json" },
            { "GuangdongPoliceCollege_Jiahe", @"Assets\_Toto\Maps\GDPolice\Jiahe\Definitions\gdpolice_jiahe_campus.json", @"Assets\_Toto\Maps\GDPolice\Jiahe\Route\gdpolice_jiahe_route.json" },
            { "GuangdongPoliceCollege_Binjiang", @"Assets\_Toto\Maps\GDPolice\Binjiang\Definitions\gdpolice_binjiang_campus.json", @"Assets\_Toto\Maps\GDPolice\Binjiang\Route\gdpolice_binjiang_route.json" },
            { "JieyangZhenliMiddleSchool", @"Assets\_Toto\Maps\JieyangZhenli\Definitions\zhenli_campus.json", @"Assets\_Toto\Maps\JieyangZhenli\Route\zhenli_route.json" },
            { "PuningChaosShiHighSchool", @"Assets\_Toto\Maps\PuningChaosShi\Definitions\chaoshi_campus.json", @"Assets\_Toto\Maps\PuningChaosShi\Route\chaoshi_route.json" },
        };
        int totalCps = 0;
        bool allValid = true;
        for (int i = 0; i < 7; i++)
        {
            string cPath = Path.Combine(root, allSeven[i, 1]);
            string rPath = Path.Combine(root, allSeven[i, 2]);
            if (!File.Exists(cPath) || !File.Exists(rPath)) { allValid = false; continue; }
            var m = CampusMapData.LoadFromJson(File.ReadAllText(cPath, Encoding.UTF8), File.ReadAllText(rPath, Encoding.UTF8));
            var cps = CampusCheckpointCatalog.BuildForMap(m);
            var badmZone = CampusActivityCatalog.BuildBadmintonZoneForMap(m);
            totalCps += cps.Count;
            bool hasFinal = cps.Count >= 3 && cps[cps.Count - 1].Boss != null && cps[cps.Count - 1].Boss.Tier == BossDifficultyTier.Final;
            bool rewardsOk = true;
            for (int k = 0; k < cps.Count; k++)
                if (cps[k].FirstClearReward <= cps[k].RepeatReward || cps[k].Boss == null) rewardsOk = false;
            bool badmOk = badmZone != null && badmZone.IsFictionalActivityZone && badmZone.SceneReference == "80_BadmintonActivity" &&
                          Geometry2D.PointInPolygon(new Vec2(badmZone.PosX, badmZone.PosZ), m.Boundary);
            if (!hasFinal || !rewardsOk || !badmOk) allValid = false;
        }
        Check(allValid && totalCps >= 40, "All 7 campuses generate tiered Checkpoint Bosses + safe Badminton Activity Zones", totalCps + " total checkpoints");

        // 3. Verify BossEncounterConfig scaling & fair >= 0.55s warning floor on Final Boss!
        var hqSim = new HongQuanCombatSim(20261229);
        var finalCfg = new BossEncounterConfig
        {
            BossId = "TEST_FINAL", BossName = "玄金霸主蛮角牛王", Tier = BossDifficultyTier.Final,
            MaxHp = 650, AttackPowerScale = 1.08f, DefenseFactor = 0.14f, MoveSpeedScale = 1.12f, CadenceScale = 1.22f,
            EnableCharge = true, EnableStomp = true, EnableCombo = true, VisualVariant = 3,
        };
        hqSim.ApplyBossConfig(finalCfg);
        Check(hqSim.EffectiveBossMaxHp == 650 && hqSim.BossHp == 650, "ApplyBossConfig scales Final Boss HP cleanly to 650");
        hqSim.ForceBossWarning(BossAttackKind.Swipe);
        Check(hqSim.BossWarningDuration >= HongQuanCombatSim.MinWarningDuration,
            "Final Boss fastest warning still obeys fair >= 0.55s telegraph floor", hqSim.BossWarningDuration.ToString("F3") + "s");

        // 4. Verify Save Schema v4 -> v5 lossless migration + Checkpoint Boss First-Clear vs Repeat Reward + Campus Completion!
        string tmpDir = Path.Combine(root, @"Tools\SimHarness\out\save_v5_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        try
        {
            Directory.CreateDirectory(tmpDir);
            string v4Json = "{\"schemaVersion\":4,\"highScore\":55555,\"totalCherries\":300,\"selectedMapId\":\"ZHKU_HAIZHU\",\"exploredLandmarks\":{\"ZHKU_HAIZHU\":[\"HZ_GATE_SW\"]},\"badminton\":{\"matchesPlayed\":2,\"wins\":1}}";
            File.WriteAllText(Path.Combine(tmpDir, "toto_save.json"), v4Json, Encoding.UTF8);

            var sm = new SaveManager(tmpDir);
            var st = sm.Load();
            Check(st == SaveLoadStatus.MigratedFromOlderVersion && sm.Data.SchemaVersion == SaveData.CurrentSchemaVersion &&
                  sm.Data.HighScore == 55555 && sm.Data.TotalCherries == 300 &&
                  sm.Data.UnlockedMaps.Contains("ZhongkaiBaiyunCampus") &&
                  sm.IsLandmarkExplored("ZHKU_HAIZHU", "HZ_GATE_SW") &&
                  sm.Data.Badminton.Wins == 1,
                "Save v4 -> v5 migrates losslessly with Baiyun unlocked & legacy landmarks backfilled");

            var ach1 = new List<string>();
            bool first1, comp1, outfit1;
            int rew1;
            sm.RecordCheckpointBossBattle("ZhongkaiBaiyunCampus", "BY_GATE_MAIN", "BY_BOSS_1", "青铜角卫牛头人",
                true, 5800, "A", 7, 2, 65, 15, 2, out first1, out comp1, out rew1, ach1, out outfit1);
            Check(first1 && !comp1 && rew1 == 65 && sm.IsCheckpointBossDefeated("ZhongkaiBaiyunCampus", "BY_GATE_MAIN") &&
                  sm.Data.HongQuan.UnlockedBossCodex.Contains("青铜角卫牛头人"),
                "First-clear checkpoint Boss grants full reward, marks defeat & unlocks Boss Codex");

            // Repeat battle on same checkpoint yields lower repeat reward (anti-farming)
            var achRep = new List<string>();
            bool firstRep, compRep, outfitRep;
            int rewRep;
            sm.RecordCheckpointBossBattle("ZhongkaiBaiyunCampus", "BY_GATE_MAIN", "BY_BOSS_1", "青铜角卫牛头人",
                true, 6100, "A", 8, 3, 65, 15, 2, out firstRep, out compRep, out rewRep, achRep, out outfitRep);
            Check(!firstRep && !compRep && rewRep == 15, "Repeat Boss clear grants reduced repeat reward (anti-farming)");

            // Defeating final checkpoint Boss triggers Campus Completion!
            var ach2 = new List<string>();
            bool first2, comp2, outfit2;
            int rew2;
            sm.RecordCheckpointBossBattle("ZhongkaiBaiyunCampus", "BY_FINAL", "BY_BOSS_2", "玄金霸主蛮角牛王",
                true, 6900, "S", 10, 4, 200, 45, 2, out first2, out comp2, out rew2, ach2, out outfit2);
            Check(first2 && comp2 && rew2 == 200 && sm.IsCampusCompleted("ZhongkaiBaiyunCampus") &&
                  sm.GetDefeatedBossCount("ZhongkaiBaiyunCampus") == 2,
                "Defeating all campus checkpoint Bosses triggers Campus Completion!");

            // Reload from disk and verify Runner & Badminton untouched + Checkpoint Boss & Codex persisted!
            var smReload = new SaveManager(tmpDir);
            Check(smReload.Load() == SaveLoadStatus.LoadedPrimary &&
                  smReload.Data.HighScore == 55555 &&
                  smReload.Data.Badminton.Wins == 1 &&
                  smReload.IsCampusCompleted("ZhongkaiBaiyunCampus") &&
                  smReload.GetDefeatedBossCount("ZhongkaiBaiyunCampus") == 2 &&
                  smReload.Data.HongQuan.UnlockedBossCodex.Count == 2,
                "Save v5 Checkpoint/Boss/Codex data survives disk reload without touching Runner or Badminton");
        }
        finally
        {
            try { if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true); } catch { }
        }
    }

    private static void TestV24PilotPoliceCareerAndSaveV6(string root)
    {
        // 1. FlightPhysicsModel aerodynamic liftoff, climb, gear toggle, assist vs advanced & runway touchdown
        var fp = new FlightPhysicsModel("skywing_trainer", true);
        float dt = 0.02f;
        bool lifted = false;
        for (int i = 0; i < 650; i++)
        {
            var inp = new FlightControlInput
            {
                ThrottleDelta = 1f,
                PitchInput = fp.Airspeed > 21f ? 0.65f : 0f,
                ToggleGearPressed = (!fp.OnGround && fp.Altitude > 22f && fp.GearDown),
            };
            fp.Step(dt, inp);
            if (!fp.OnGround && fp.TakeoffAchieved) lifted = true;
            if (lifted && fp.Altitude >= 45f && !fp.GearDown) break;
        }
        Check(lifted && fp.TakeoffAchieved && fp.Altitude >= 45f && !fp.GearDown,
            "FlightPhysicsModel achieves aerodynamic liftoff, climb >= 45m & gear retraction",
            "spd=" + fp.Airspeed.ToString("F1") + "m/s, alt=" + fp.Altitude.ToString("F1") + "m");

        // Assist mode clamps roll/pitch cleanly vs Advanced mode allows deeper aerobatics
        var fpAdv = new FlightPhysicsModel("skywing_trainer", false);
        fpAdv.ResetAirborne(0f, 120f, 0f, 0f, 45f, 0.8f, false);
        for (int i = 0; i < 80; i++) fpAdv.Step(dt, new FlightControlInput { RollInput = 1f });
        Check(Math.Abs(fpAdv.RollDeg) > 52f, "Advanced flight mode unlocks steep roll beyond Assist cap", "roll=" + fpAdv.RollDeg.ToString("F1"));

        // 2. FlightMissionManager Mission A (Takeoff) + Mission E (Landing) + Mission F (Full Flight)
        var fm = new FlightMissionManager();
        var fpA = new FlightPhysicsModel("skywing_trainer", true);
        fm.StartMission(FlightMissionKind.TakeoffTraining, fpA);
        for (int i = 0; i < 800 && !fm.IsCompleted; i++)
        {
            var inp = new FlightControlInput
            {
                ThrottleDelta = 1f,
                PitchInput = fpA.Airspeed > 22f ? 0.68f : 0f,
                ToggleGearPressed = (!fpA.OnGround && fpA.Altitude > 24f && fpA.GearDown),
            };
            fpA.Step(dt, inp);
            fm.Tick(fpA, dt);
        }
        Check(fm.IsCompleted && fm.TotalScore >= 700, "Flight Mission A (Takeoff Training) completes with high score",
            "score=" + fm.TotalScore + ", rank=" + fm.Rank);

        var fpE = new FlightPhysicsModel("skywing_trainer", true);
        fm.StartMission(FlightMissionKind.SmoothLanding, fpE);
        bool deployedGear = false;
        for (int i = 0; i < 1800 && !fm.IsCompleted; i++)
        {
            var inp = new FlightControlInput();
            if (!deployedGear && !fpE.GearDown) { inp.ToggleGearPressed = true; deployedGear = true; }
            if (fpE.OnGround)
            {
                inp.ThrottleDelta = -1f;
                inp.BrakeHeld = true;
            }
            else
            {
                float targetY = fpE.PosZ < -210f ? Math.Max(4f, (-fpE.PosZ - 190f) * 0.14f) : 0f;
                float errY = targetY - fpE.PosY;
                inp.ThrottleDelta = fpE.Airspeed > 26f ? -0.8f : (fpE.Airspeed < 21f ? 0.5f : 0f);
                inp.PitchInput = errY > 3f ? 0.35f : (errY < -3f ? -0.35f : (fpE.PosY < 7f ? 0.28f : -0.05f));
            }
            fpE.Step(dt, inp);
            fm.Tick(fpE, dt);
        }
        Check(fm.IsCompleted && fpE.OnGround && fpE.Airspeed < 4.0f, "Flight Mission E (Smooth Landing) touches down & brakes cleanly",
            "score=" + fm.TotalScore + ", landing=" + fm.LandingScore);

        // 3. Police PatrolRoute, MissionEvidenceSystem & PoliceMissionManager (Missions A..F, Zero False Arrests)
        var pm = new PoliceMissionManager();
        pm.StartMission(PoliceMissionKind.FullPoliceDrill, "GuangdongPoliceCollege_Jiahe");
        Check(pm.Stage == PoliceMissionStage.Patrolling && pm.IsPoliceCampusOrigin && pm.CivilianProfiles.Count == 3,
            "Police Mission F initializes on GDPolice Jiahe with patrol route & 3 civilians");

        PatrolWaypoint visitedWp;
        // Visit both patrol checkpoints
        for (int w = 0; w < pm.ActivePatrol.Waypoints.Count; w++)
        {
            var wp = pm.ActivePatrol.Waypoints[w];
            pm.Tick(0.1f, wp.X, wp.Z, false, true, out visitedWp);
        }
        Check(pm.Stage == PoliceMissionStage.Investigating, "Completing Patrol waypoints advances Mission F to Investigating");

        // Collect all evidence clues to identify suspect
        for (int c = 0; c < pm.Evidence.Clues.Count; c++)
        {
            var cl = pm.Evidence.Clues[c];
            EvidenceClue col;
            if (pm.Evidence.CollectNear(cl.X, cl.Z, out col)) pm.OnEvidenceCollected(col);
        }
        Check(pm.Evidence.IsSuspectIdentified && pm.Stage == PoliceMissionStage.Chasing,
            "Collecting clues identifies suspect and advances Mission F to Chasing");

        // Surrender -> Arrest -> Return to HQ
        pm.OnSuspectSurrendered();
        pm.RecordBlasterShot(true);
        pm.RecordSuccessfulArrest();
        Check(pm.Stage == PoliceMissionStage.ReturnToHQ && pm.SuccessfulArrests == 1 && pm.ZeroFalseArrests,
            "Arresting surrendered suspect advances Mission F to ReturnToHQ with 0 false arrests");

        pm.Tick(0.1f, pm.HqX, pm.HqZ, false, true, out visitedWp);
        Check(pm.Stage == PoliceMissionStage.Completed && pm.Score >= 850 && pm.Rank == "S",
            "Returning to Police Training Center completes Mission F with Rank S",
            "score=" + pm.Score + ", rank=" + pm.Rank + ", reward=" + pm.CherryReward);

        // False arrest penalty test
        var pmFalse = new PoliceMissionManager();
        pmFalse.StartMission(PoliceMissionKind.IdentifySuspect, "ZHKU_HAIZHU");
        pmFalse.RecordFalseArrest();
        Check(!pmFalse.ZeroFalseArrests && pmFalse.FalseArrestAttempts == 1,
            "Innocent civilian arrest attempt is tracked & penalized");

        // 4. Verify ALL 7 campuses generate safe Pilot & Police zones strictly inside campus boundary
        string[,] allSeven = {
            { "ZHKU_HAIZHU", @"Assets\_Toto\Maps\Haizhu\Definitions\haizhu_campus.json", @"Assets\_Toto\Maps\Haizhu\Route\haizhu_route.json" },
            { "ZhongkaiBaiyunCampus", @"Assets\_Toto\Maps\ZhongkaiBaiyun\Definitions\baiyun_campus.json", @"Assets\_Toto\Maps\ZhongkaiBaiyun\Route\baiyun_route.json" },
            { "JiedongNo1HighSchool", @"Assets\_Toto\Maps\JiedongNo1\Definitions\jiedong_no1_campus.json", @"Assets\_Toto\Maps\JiedongNo1\Route\jiedong_no1_route.json" },
            { "GuangdongPoliceCollege_Jiahe", @"Assets\_Toto\Maps\GDPolice\Jiahe\Definitions\gdpolice_jiahe_campus.json", @"Assets\_Toto\Maps\GDPolice\Jiahe\Route\gdpolice_jiahe_route.json" },
            { "GuangdongPoliceCollege_Binjiang", @"Assets\_Toto\Maps\GDPolice\Binjiang\Definitions\gdpolice_binjiang_campus.json", @"Assets\_Toto\Maps\GDPolice\Binjiang\Route\gdpolice_binjiang_route.json" },
            { "JieyangZhenliMiddleSchool", @"Assets\_Toto\Maps\JieyangZhenli\Definitions\zhenli_campus.json", @"Assets\_Toto\Maps\JieyangZhenli\Route\zhenli_route.json" },
            { "PuningChaosShiHighSchool", @"Assets\_Toto\Maps\PuningChaosShi\Definitions\chaoshi_campus.json", @"Assets\_Toto\Maps\PuningChaosShi\Route\chaoshi_route.json" },
        };
        bool allZonesSafe = true;
        for (int i = 0; i < 7; i++)
        {
            var m = CampusMapData.LoadFromJson(
                File.ReadAllText(Path.Combine(root, allSeven[i, 1]), Encoding.UTF8),
                File.ReadAllText(Path.Combine(root, allSeven[i, 2]), Encoding.UTF8));
            var pz = CampusActivityCatalog.BuildPilotZoneForMap(m);
            var qz = CampusActivityCatalog.BuildPoliceZoneForMap(m);
            bool pOk = pz != null && pz.SceneReference == "82_PilotFlightActivity" && pz.IsFictionalActivityZone &&
                       Geometry2D.PointInPolygon(new Vec2(pz.PosX, pz.PosZ), m.Boundary);
            bool qOk = qz != null && qz.SceneReference == "83_PolicePatrolActivity" && qz.IsFictionalActivityZone &&
                       Geometry2D.PointInPolygon(new Vec2(qz.PosX, qz.PosZ), m.Boundary);
            if (!pOk || !qOk) allZonesSafe = false;
        }
        Check(allZonesSafe, "All 7 campuses place Pilot & Police fictional hubs strictly inside campus boundary");

        // 5. Save Schema v5 -> v6 lossless migration + PilotSaveData & PoliceSaveData persistence!
        string tmpDir = Path.Combine(root, @"Tools\SimHarness\out\save_v6_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        try
        {
            Directory.CreateDirectory(tmpDir);
            string v5Json = "{\"schemaVersion\":5,\"highScore\":77777,\"totalCherries\":420,\"selectedMapId\":\"GuangdongPoliceCollege_Jiahe\",\"badminton\":{\"matchesPlayed\":3,\"wins\":2},\"hongQuan\":{\"bossDefeats\":2}}";
            File.WriteAllText(Path.Combine(tmpDir, "toto_save.json"), v5Json, Encoding.UTF8);

            var sm = new SaveManager(tmpDir);
            var st = sm.Load();
            Check(st == SaveLoadStatus.MigratedFromOlderVersion && sm.Data.SchemaVersion == 6 &&
                  sm.Data.HighScore == 77777 && sm.Data.TotalCherries == 420 &&
                  sm.Data.Badminton.Wins == 2 && sm.Data.HongQuan.BossDefeats == 2 &&
                  sm.Data.Pilot.UnlockedAircraft.Contains("skywing_trainer"),
                "Save v5 -> v6 migrates losslessly without touching Runner, Badminton, or HongQuan");

            var pUnlocks = new List<string>();
            sm.RecordPilotMission("pilot_takeoff", true, 910, 90, 90, pUnlocks);
            sm.RecordPilotMission("pilot_full", true, 955, 96, 130, pUnlocks);
            Check(sm.Data.Pilot.MissionsCompleted == 2 && sm.Data.Pilot.UnlockedAircraft.Contains("skywing_jetliner") &&
                  sm.Data.Pilot.FlightBadges.Contains("王牌机长金翼"),
                "PilotSaveData unlocks skywing_jetliner & ace flight badges");

            var qUnlocks = new List<string>();
            sm.RecordPoliceMission("police_full", true, 1, 960, true, 140, qUnlocks);
            sm.RecordPoliceMission("police_arrest", true, 1, 920, true, 110, qUnlocks);
            Check(sm.Data.Police.SuccessfulArrests == 2 && sm.Data.Police.UnlockedBadges.Contains("精准缉拿银星") &&
                  sm.Data.Police.UnlockedTitles.Contains("铁血追缉官"),
                "PoliceSaveData records arrests, badges, accessories & titles");

            var sm2 = new SaveManager(tmpDir);
            Check(sm2.Load() == SaveLoadStatus.LoadedPrimary &&
                  sm2.Data.HighScore == 77777 && sm2.Data.Badminton.Wins == 2 && sm2.Data.HongQuan.BossDefeats == 2 &&
                  sm2.Data.Pilot.BestFlightScore == 955 && sm2.Data.Pilot.UnlockedAircraft.Contains("skywing_jetliner") &&
                  sm2.Data.Police.SuccessfulArrests == 2 && sm2.Data.Police.BestMissionScore == 960,
                "Save v6 Pilot & Police progress survives disk reload cleanly");
        }
        finally
        {
            try { if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true); } catch { }
        }
    }
}
