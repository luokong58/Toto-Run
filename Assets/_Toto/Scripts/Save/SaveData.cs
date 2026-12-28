// Toto 快跑 V2.4 - Persistent save schema v6 (Runner + Campus Walk + Checkpoints/Bosses + Badminton + Hong Quan + Pilot + Police), lossless migration & atomic JSON storage.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Toto.Sim
{
    public sealed class GameSettingsData
    {
        public float MasterVolume = 0.85f;
        public float MusicVolume = 0.70f;
        public float SfxVolume = 0.90f;
        public int ResolutionWidth = 1920;
        public int ResolutionHeight = 1080;
        public bool Fullscreen = false;
        public int QualityLevel = 2; // 0=低, 1=中, 2=高, 3=极致
        public bool TutorialEnabled = true;

        // Campus Walk camera & accessibility settings (V2.0)
        public float MouseSensitivity = 1.0f;
        public bool InvertCameraY = false;
        public float WalkCameraDistance = 5.5f;
        public float WalkCameraSpeed = 1.0f;
        public bool CameraShakeEnabled = true;

        // Badminton custom keybindings (V2.1)
        public string BadmKeyNormal = "J";
        public string BadmKeySmash = "K";
        public string BadmKeyDrop = "L";
        public string BadmKeyClear = "U";
        public string BadmKeyDash = "Space";

        public GameSettingsData Clone()
        {
            return new GameSettingsData
            {
                MasterVolume = MasterVolume,
                MusicVolume = MusicVolume,
                SfxVolume = SfxVolume,
                ResolutionWidth = ResolutionWidth,
                ResolutionHeight = ResolutionHeight,
                Fullscreen = Fullscreen,
                QualityLevel = QualityLevel,
                TutorialEnabled = TutorialEnabled,
                MouseSensitivity = MouseSensitivity,
                InvertCameraY = InvertCameraY,
                WalkCameraDistance = WalkCameraDistance,
                WalkCameraSpeed = WalkCameraSpeed,
                CameraShakeEnabled = CameraShakeEnabled,
                BadmKeyNormal = BadmKeyNormal,
                BadmKeySmash = BadmKeySmash,
                BadmKeyDrop = BadmKeyDrop,
                BadmKeyClear = BadmKeyClear,
                BadmKeyDash = BadmKeyDash,
            };
        }
    }

    public sealed class BadmintonSaveData
    {
        public int MatchesPlayed;
        public int Wins;
        public int CurrentWinStreak;
        public int BestWinStreak;
        public int BestScore;
        public int BestScoreDiff;
        public int TotalSmashes;
        public int TotalPerfectHits;
        public int OutfitProgress;
        public List<string> UnlockedAchievements = new List<string>();

        public void EnsureValid()
        {
            if (MatchesPlayed < 0) MatchesPlayed = 0;
            if (Wins < 0) Wins = 0;
            if (CurrentWinStreak < 0) CurrentWinStreak = 0;
            if (BestWinStreak < 0) BestWinStreak = 0;
            if (BestScore < 0) BestScore = 0;
            if (TotalSmashes < 0) TotalSmashes = 0;
            if (TotalPerfectHits < 0) TotalPerfectHits = 0;
            if (OutfitProgress < 0) OutfitProgress = 0;
            if (UnlockedAchievements == null) UnlockedAchievements = new List<string>();
        }

        public Dictionary<string, object> ToDictionary()
        {
            EnsureValid();
            var ach = new List<object>(UnlockedAchievements.Count);
            foreach (var a in UnlockedAchievements) ach.Add(a);
            return new Dictionary<string, object>
            {
                { "matchesPlayed", MatchesPlayed },
                { "wins", Wins },
                { "currentWinStreak", CurrentWinStreak },
                { "bestWinStreak", BestWinStreak },
                { "bestScore", BestScore },
                { "bestScoreDiff", BestScoreDiff },
                { "totalSmashes", TotalSmashes },
                { "totalPerfectHits", TotalPerfectHits },
                { "outfitProgress", OutfitProgress },
                { "unlockedAchievements", ach },
            };
        }

        public static BadmintonSaveData FromDict(Dictionary<string, object> d)
        {
            var b = new BadmintonSaveData();
            if (d == null) return b;
            b.MatchesPlayed = JsonAccess.Int(d, "matchesPlayed", 0);
            b.Wins = JsonAccess.Int(d, "wins", 0);
            b.CurrentWinStreak = JsonAccess.Int(d, "currentWinStreak", 0);
            b.BestWinStreak = JsonAccess.Int(d, "bestWinStreak", 0);
            b.BestScore = JsonAccess.Int(d, "bestScore", 0);
            b.BestScoreDiff = JsonAccess.Int(d, "bestScoreDiff", 0);
            b.TotalSmashes = JsonAccess.Int(d, "totalSmashes", 0);
            b.TotalPerfectHits = JsonAccess.Int(d, "totalPerfectHits", 0);
            b.OutfitProgress = JsonAccess.Int(d, "outfitProgress", 0);
            b.UnlockedAchievements = JsonAccess.StrList(d, "unlockedAchievements");
            b.EnsureValid();
            return b;
        }
    }

    public sealed class HongQuanSaveData
    {
        public int ChallengesPlayed;
        public int BossDefeats;
        public int BestScore;
        public string BestRank = "";
        public int MaxCombo;
        public int TotalParries;
        public List<string> UnlockedMoves = new List<string> { "工字冲拳", "铁桥双推掌", "沉桥格挡", "梅花步闪避" };
        public List<string> UnlockedBossCodex = new List<string>();
        public List<string> UnlockedAchievements = new List<string>();
        public List<string> UnlockedRewards = new List<string>();

        public void EnsureValid()
        {
            if (ChallengesPlayed < 0) ChallengesPlayed = 0;
            if (BossDefeats < 0) BossDefeats = 0;
            if (BestScore < 0) BestScore = 0;
            if (MaxCombo < 0) MaxCombo = 0;
            if (TotalParries < 0) TotalParries = 0;
            if (BestRank == null) BestRank = "";
            if (UnlockedMoves == null || UnlockedMoves.Count == 0)
                UnlockedMoves = new List<string> { "工字冲拳", "铁桥双推掌", "沉桥格挡", "梅花步闪避" };
            if (UnlockedBossCodex == null) UnlockedBossCodex = new List<string>();
            if (UnlockedAchievements == null) UnlockedAchievements = new List<string>();
            if (UnlockedRewards == null) UnlockedRewards = new List<string>();
        }

        public Dictionary<string, object> ToDictionary()
        {
            EnsureValid();
            var moves = new List<object>(UnlockedMoves.Count);
            foreach (var m in UnlockedMoves) moves.Add(m);
            var codex = new List<object>(UnlockedBossCodex.Count);
            foreach (var c in UnlockedBossCodex) codex.Add(c);
            var ach = new List<object>(UnlockedAchievements.Count);
            foreach (var a in UnlockedAchievements) ach.Add(a);
            var rew = new List<object>(UnlockedRewards.Count);
            foreach (var r in UnlockedRewards) rew.Add(r);
            return new Dictionary<string, object>
            {
                { "challengesPlayed", ChallengesPlayed },
                { "bossDefeats", BossDefeats },
                { "bestScore", BestScore },
                { "bestRank", BestRank },
                { "maxCombo", MaxCombo },
                { "totalParries", TotalParries },
                { "unlockedMoves", moves },
                { "unlockedBossCodex", codex },
                { "unlockedAchievements", ach },
                { "unlockedRewards", rew },
            };
        }

        public static HongQuanSaveData FromDict(Dictionary<string, object> d)
        {
            var h = new HongQuanSaveData();
            if (d == null) return h;
            h.ChallengesPlayed = JsonAccess.Int(d, "challengesPlayed", 0);
            h.BossDefeats = JsonAccess.Int(d, "bossDefeats", 0);
            h.BestScore = JsonAccess.Int(d, "bestScore", 0);
            h.BestRank = JsonAccess.Str(d, "bestRank", "");
            h.MaxCombo = JsonAccess.Int(d, "maxCombo", 0);
            h.TotalParries = JsonAccess.Int(d, "totalParries", 0);
            var mv = JsonAccess.StrList(d, "unlockedMoves");
            if (mv.Count > 0) h.UnlockedMoves = mv;
            h.UnlockedBossCodex = JsonAccess.StrList(d, "unlockedBossCodex");
            h.UnlockedAchievements = JsonAccess.StrList(d, "unlockedAchievements");
            h.UnlockedRewards = JsonAccess.StrList(d, "unlockedRewards");
            h.EnsureValid();
            return h;
        }
    }

    /// <summary>Per-campus checkpoint check-in and Boss defeat progression (V2.2).</summary>
    public sealed class MapCheckpointRecord
    {
        public List<string> CheckedInIds = new List<string>();
        public List<string> ChallengedBossIds = new List<string>();
        public List<string> DefeatedBossIds = new List<string>();
        public Dictionary<string, int> BossBestScores = new Dictionary<string, int>();

        public void EnsureValid()
        {
            if (CheckedInIds == null) CheckedInIds = new List<string>();
            if (ChallengedBossIds == null) ChallengedBossIds = new List<string>();
            if (DefeatedBossIds == null) DefeatedBossIds = new List<string>();
            if (BossBestScores == null) BossBestScores = new Dictionary<string, int>();
        }

        public Dictionary<string, object> ToDictionary()
        {
            EnsureValid();
            var ci = new List<object>(CheckedInIds.Count); foreach (var x in CheckedInIds) ci.Add(x);
            var ch = new List<object>(ChallengedBossIds.Count); foreach (var x in ChallengedBossIds) ch.Add(x);
            var df = new List<object>(DefeatedBossIds.Count); foreach (var x in DefeatedBossIds) df.Add(x);
            var sc = new Dictionary<string, object>(BossBestScores.Count);
            foreach (var kv in BossBestScores) sc[kv.Key] = kv.Value;
            return new Dictionary<string, object>
            {
                { "checkedInIds", ci },
                { "challengedBossIds", ch },
                { "defeatedBossIds", df },
                { "bossBestScores", sc },
            };
        }

        public static MapCheckpointRecord FromDict(Dictionary<string, object> d)
        {
            var r = new MapCheckpointRecord();
            if (d == null) return r;
            r.CheckedInIds = JsonAccess.StrList(d, "checkedInIds");
            r.ChallengedBossIds = JsonAccess.StrList(d, "challengedBossIds");
            r.DefeatedBossIds = JsonAccess.StrList(d, "defeatedBossIds");
            var sc = JsonAccess.Obj(JsonAccess.Get(d, "bossBestScores"));
            if (sc != null)
            {
                foreach (var kv in sc)
                    r.BossBestScores[kv.Key] = JsonAccess.Int(sc, kv.Key, 0);
            }
            r.EnsureValid();
            return r;
        }
    }

    public sealed class CheckpointSaveData
    {
        public Dictionary<string, MapCheckpointRecord> Maps = new Dictionary<string, MapCheckpointRecord>();
        public List<string> CompletedCampuses = new List<string>();

        public void EnsureValid()
        {
            if (Maps == null) Maps = new Dictionary<string, MapCheckpointRecord>();
            if (CompletedCampuses == null) CompletedCampuses = new List<string>();
            foreach (var kv in Maps) if (kv.Value != null) kv.Value.EnsureValid();
        }

        public MapCheckpointRecord GetOrCreate(string mapId)
        {
            EnsureValid();
            if (string.IsNullOrEmpty(mapId)) mapId = "ZHKU_HAIZHU";
            MapCheckpointRecord rec;
            if (!Maps.TryGetValue(mapId, out rec) || rec == null)
            {
                rec = new MapCheckpointRecord();
                Maps[mapId] = rec;
            }
            return rec;
        }

        public Dictionary<string, object> ToDictionary()
        {
            EnsureValid();
            var m = new Dictionary<string, object>(Maps.Count);
            foreach (var kv in Maps) if (kv.Value != null) m[kv.Key] = kv.Value.ToDictionary();
            var cc = new List<object>(CompletedCampuses.Count);
            foreach (var c in CompletedCampuses) cc.Add(c);
            return new Dictionary<string, object>
            {
                { "maps", m },
                { "completedCampuses", cc },
            };
        }

        public static CheckpointSaveData FromDict(Dictionary<string, object> d)
        {
            var c = new CheckpointSaveData();
            if (d == null) return c;
            var m = JsonAccess.Obj(JsonAccess.Get(d, "maps"));
            if (m != null)
            {
                foreach (var kv in m)
                    c.Maps[kv.Key] = MapCheckpointRecord.FromDict(JsonAccess.Obj(kv.Value));
            }
            c.CompletedCampuses = JsonAccess.StrList(d, "completedCampuses");
            c.EnsureValid();
            return c;
        }
    }

    public sealed class CharacterUnlockInfo
    {
        public string Id;
        public string Name;
        public string Description;
        public int CherryCost;
        public int BadgeCost;
    }

    public static class CharacterSkins
    {
        public static readonly CharacterUnlockInfo[] All =
        {
            new CharacterUnlockInfo { Id = "toto_classic",   Name = "经典 Toto",       Description = "红衣黄星绿短裤，黑框眼镜低模本尊！",             CherryCost = 0,   BadgeCost = 0 },
            new CharacterUnlockInfo { Id = "toto_sport",     Name = "田径 Toto",       Description = "海珠校区400米跑道运动套装。",                   CherryCost = 100, BadgeCost = 0 },
            new CharacterUnlockInfo { Id = "toto_scholar",   Name = "学霸 Toto",       Description = "图书馆通宵自习限定学院风配色。",                 CherryCost = 250, BadgeCost = 2 },
            new CharacterUnlockInfo { Id = "toto_champion",  Name = "车厘子冠军 Toto", Description = "仲恺海珠跑酷传奇绯红礼装。",                   CherryCost = 500, BadgeCost = 5 },
            new CharacterUnlockInfo { Id = "toto_badminton", Name = "羽球战袍 Toto",   Description = "在校园体育羽毛球活动中取胜或积累进度解锁！",     CherryCost = 180, BadgeCost = 0 },
            new CharacterUnlockInfo { Id = "toto_hongquan",  Name = "洪拳宗师 Toto",   Description = "在校园打卡点击败牛头人 Boss 解锁的岭南武道服！", CherryCost = 300, BadgeCost = 0 },
        };

        public static CharacterUnlockInfo Find(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return All[0];
        }
    }

    /// <summary>Pilot Flight Experience persistent save data (V2.4).</summary>
    public sealed class PilotSaveData
    {
        public int MissionsPlayed;
        public int MissionsCompleted;
        public int BestFlightScore;
        public int BestLandingScore;
        public List<string> UnlockedAircraft = new List<string> { "skywing_trainer" };
        public List<string> UnlockedPilotOutfits = new List<string> { "pilot_cadet" };
        public List<string> FlightBadges = new List<string>();
        public List<string> CompletedMissionIds = new List<string>();

        public void EnsureValid()
        {
            if (MissionsPlayed < 0) MissionsPlayed = 0;
            if (MissionsCompleted < 0) MissionsCompleted = 0;
            if (BestFlightScore < 0) BestFlightScore = 0;
            if (BestLandingScore < 0) BestLandingScore = 0;
            if (UnlockedAircraft == null) UnlockedAircraft = new List<string>();
            if (!UnlockedAircraft.Contains("skywing_trainer")) UnlockedAircraft.Insert(0, "skywing_trainer");
            if (UnlockedPilotOutfits == null) UnlockedPilotOutfits = new List<string>();
            if (!UnlockedPilotOutfits.Contains("pilot_cadet")) UnlockedPilotOutfits.Insert(0, "pilot_cadet");
            if (FlightBadges == null) FlightBadges = new List<string>();
            if (CompletedMissionIds == null) CompletedMissionIds = new List<string>();
        }

        public Dictionary<string, object> ToDictionary()
        {
            EnsureValid();
            var ac = new List<object>(UnlockedAircraft.Count); foreach (var x in UnlockedAircraft) ac.Add(x);
            var of = new List<object>(UnlockedPilotOutfits.Count); foreach (var x in UnlockedPilotOutfits) of.Add(x);
            var bg = new List<object>(FlightBadges.Count); foreach (var x in FlightBadges) bg.Add(x);
            var cm = new List<object>(CompletedMissionIds.Count); foreach (var x in CompletedMissionIds) cm.Add(x);
            return new Dictionary<string, object>
            {
                { "missionsPlayed", MissionsPlayed },
                { "missionsCompleted", MissionsCompleted },
                { "bestFlightScore", BestFlightScore },
                { "bestLandingScore", BestLandingScore },
                { "unlockedAircraft", ac },
                { "unlockedPilotOutfits", of },
                { "flightBadges", bg },
                { "completedMissionIds", cm },
            };
        }

        public static PilotSaveData FromDict(Dictionary<string, object> d)
        {
            var p = new PilotSaveData();
            if (d == null) { p.EnsureValid(); return p; }
            p.MissionsPlayed = JsonAccess.Int(d, "missionsPlayed", 0);
            p.MissionsCompleted = JsonAccess.Int(d, "missionsCompleted", 0);
            p.BestFlightScore = JsonAccess.Int(d, "bestFlightScore", 0);
            p.BestLandingScore = JsonAccess.Int(d, "bestLandingScore", 0);
            p.UnlockedAircraft = JsonAccess.StrList(d, "unlockedAircraft");
            p.UnlockedPilotOutfits = JsonAccess.StrList(d, "unlockedPilotOutfits");
            p.FlightBadges = JsonAccess.StrList(d, "flightBadges");
            p.CompletedMissionIds = JsonAccess.StrList(d, "completedMissionIds");
            p.EnsureValid();
            return p;
        }
    }

    /// <summary>Police Patrol & Arrest persistent save data (V2.4).</summary>
    public sealed class PoliceSaveData
    {
        public int PatrolMissionsPlayed;
        public int SuccessfulArrests;
        public int MissionsCompleted;
        public int BestMissionScore;
        public List<string> UnlockedBadges = new List<string>();
        public List<string> UnlockedAccessories = new List<string> { "police_cap_std" };
        public List<string> UnlockedAchievements = new List<string>();
        public List<string> UnlockedTitles = new List<string> { "实习巡逻警官" };
        public List<string> CompletedMissionIds = new List<string>();

        public void EnsureValid()
        {
            if (PatrolMissionsPlayed < 0) PatrolMissionsPlayed = 0;
            if (SuccessfulArrests < 0) SuccessfulArrests = 0;
            if (MissionsCompleted < 0) MissionsCompleted = 0;
            if (BestMissionScore < 0) BestMissionScore = 0;
            if (UnlockedBadges == null) UnlockedBadges = new List<string>();
            if (UnlockedAccessories == null) UnlockedAccessories = new List<string>();
            if (!UnlockedAccessories.Contains("police_cap_std")) UnlockedAccessories.Insert(0, "police_cap_std");
            if (UnlockedAchievements == null) UnlockedAchievements = new List<string>();
            if (UnlockedTitles == null) UnlockedTitles = new List<string>();
            if (!UnlockedTitles.Contains("实习巡逻警官")) UnlockedTitles.Insert(0, "实习巡逻警官");
            if (CompletedMissionIds == null) CompletedMissionIds = new List<string>();
        }

        public Dictionary<string, object> ToDictionary()
        {
            EnsureValid();
            var bg = new List<object>(UnlockedBadges.Count); foreach (var x in UnlockedBadges) bg.Add(x);
            var ac = new List<object>(UnlockedAccessories.Count); foreach (var x in UnlockedAccessories) ac.Add(x);
            var ah = new List<object>(UnlockedAchievements.Count); foreach (var x in UnlockedAchievements) ah.Add(x);
            var ti = new List<object>(UnlockedTitles.Count); foreach (var x in UnlockedTitles) ti.Add(x);
            var cm = new List<object>(CompletedMissionIds.Count); foreach (var x in CompletedMissionIds) cm.Add(x);
            return new Dictionary<string, object>
            {
                { "patrolMissionsPlayed", PatrolMissionsPlayed },
                { "successfulArrests", SuccessfulArrests },
                { "missionsCompleted", MissionsCompleted },
                { "bestMissionScore", BestMissionScore },
                { "unlockedBadges", bg },
                { "unlockedAccessories", ac },
                { "unlockedAchievements", ah },
                { "unlockedTitles", ti },
                { "completedMissionIds", cm },
            };
        }

        public static PoliceSaveData FromDict(Dictionary<string, object> d)
        {
            var p = new PoliceSaveData();
            if (d == null) { p.EnsureValid(); return p; }
            p.PatrolMissionsPlayed = JsonAccess.Int(d, "patrolMissionsPlayed", 0);
            p.SuccessfulArrests = JsonAccess.Int(d, "successfulArrests", 0);
            p.MissionsCompleted = JsonAccess.Int(d, "missionsCompleted", 0);
            p.BestMissionScore = JsonAccess.Int(d, "bestMissionScore", 0);
            p.UnlockedBadges = JsonAccess.StrList(d, "unlockedBadges");
            p.UnlockedAccessories = JsonAccess.StrList(d, "unlockedAccessories");
            p.UnlockedAchievements = JsonAccess.StrList(d, "unlockedAchievements");
            p.UnlockedTitles = JsonAccess.StrList(d, "unlockedTitles");
            p.CompletedMissionIds = JsonAccess.StrList(d, "completedMissionIds");
            p.EnsureValid();
            return p;
        }
    }

    public sealed class SaveData
    {
        public const int CurrentSchemaVersion = 6;

        public static readonly string[] DefaultUnlockedMaps =
        {
            "ZHKU_HAIZHU",
            "ZhongkaiBaiyunCampus",
            "GuangdongPoliceCollege_Jiahe",
            "GuangdongPoliceCollege_Binjiang",
            "JiedongNo1HighSchool",
            "JieyangZhenliMiddleSchool",
            "PuningChaosShiHighSchool",
        };

        public int SchemaVersion = CurrentSchemaVersion;
        public long HighScore;
        public double BestDistance;
        public int TotalCherries;
        public int TotalBadges;
        public int TotalSpecials;
        public int TotalHiddenEggs;
        public int TotalRuns;
        public string SelectedCharacter = "toto_classic";
        public List<string> UnlockedCharacters = new List<string> { "toto_classic" };
        public string SelectedMapId = "ZHKU_HAIZHU";
        public List<string> UnlockedMaps = new List<string>(DefaultUnlockedMaps);
        public Dictionary<string, long> MapHighScores = new Dictionary<string, long>();
        public Dictionary<string, List<string>> ExploredLandmarks = new Dictionary<string, List<string>>();
        public CheckpointSaveData Checkpoints = new CheckpointSaveData();
        public BadmintonSaveData Badminton = new BadmintonSaveData();
        public HongQuanSaveData HongQuan = new HongQuanSaveData();
        public PilotSaveData Pilot = new PilotSaveData();
        public PoliceSaveData Police = new PoliceSaveData();
        public GameSettingsData Settings = new GameSettingsData();
        public string LastSavedUtc = "";

        public void EnsureValid()
        {
            if (SchemaVersion <= 0) SchemaVersion = CurrentSchemaVersion;
            if (HighScore < 0) HighScore = 0;
            if (BestDistance < 0 || double.IsNaN(BestDistance) || double.IsInfinity(BestDistance)) BestDistance = 0;
            if (TotalCherries < 0) TotalCherries = 0;
            if (TotalBadges < 0) TotalBadges = 0;
            if (TotalSpecials < 0) TotalSpecials = 0;
            if (TotalHiddenEggs < 0) TotalHiddenEggs = 0;
            if (TotalRuns < 0) TotalRuns = 0;
            if (UnlockedCharacters == null) UnlockedCharacters = new List<string>();
            if (!UnlockedCharacters.Contains("toto_classic")) UnlockedCharacters.Insert(0, "toto_classic");
            if (string.IsNullOrEmpty(SelectedCharacter) || !UnlockedCharacters.Contains(SelectedCharacter))
                SelectedCharacter = "toto_classic";
            if (UnlockedMaps == null) UnlockedMaps = new List<string>();
            for (int i = 0; i < DefaultUnlockedMaps.Length; i++)
                if (!UnlockedMaps.Contains(DefaultUnlockedMaps[i])) UnlockedMaps.Add(DefaultUnlockedMaps[i]);
            if (string.IsNullOrEmpty(SelectedMapId) || !UnlockedMaps.Contains(SelectedMapId))
                SelectedMapId = "ZHKU_HAIZHU";
            if (MapHighScores == null) MapHighScores = new Dictionary<string, long>();
            if (HighScore > 0 && MapHighScores.Count == 0)
                MapHighScores["ZHKU_HAIZHU"] = HighScore;
            if (ExploredLandmarks == null) ExploredLandmarks = new Dictionary<string, List<string>>();
            if (Checkpoints == null) Checkpoints = new CheckpointSaveData();
            Checkpoints.EnsureValid();
            // Backfill legacy v3/v4 ExploredLandmarks into CheckpointSaveData cleanly without losing anything
            foreach (var kv in ExploredLandmarks)
            {
                if (kv.Value == null) continue;
                var rec = Checkpoints.GetOrCreate(kv.Key);
                for (int i = 0; i < kv.Value.Count; i++)
                    if (!rec.CheckedInIds.Contains(kv.Value[i])) rec.CheckedInIds.Add(kv.Value[i]);
            }
            if (Badminton == null) Badminton = new BadmintonSaveData();
            Badminton.EnsureValid();
            if (HongQuan == null) HongQuan = new HongQuanSaveData();
            HongQuan.EnsureValid();
            if (Pilot == null) Pilot = new PilotSaveData();
            Pilot.EnsureValid();
            if (Police == null) Police = new PoliceSaveData();
            Police.EnsureValid();
            if (Settings == null) Settings = new GameSettingsData();
            Settings.MasterVolume = Clamp01(Settings.MasterVolume);
            Settings.MusicVolume = Clamp01(Settings.MusicVolume);
            Settings.SfxVolume = Clamp01(Settings.SfxVolume);
            Settings.MouseSensitivity = Clamp(Settings.MouseSensitivity, 0.2f, 3.0f);
            Settings.WalkCameraDistance = Clamp(Settings.WalkCameraDistance, 2.5f, 11.0f);
            Settings.WalkCameraSpeed = Clamp(Settings.WalkCameraSpeed, 0.3f, 2.5f);
            if (string.IsNullOrEmpty(Settings.BadmKeyNormal)) Settings.BadmKeyNormal = "J";
            if (string.IsNullOrEmpty(Settings.BadmKeySmash)) Settings.BadmKeySmash = "K";
            if (string.IsNullOrEmpty(Settings.BadmKeyDrop)) Settings.BadmKeyDrop = "L";
            if (string.IsNullOrEmpty(Settings.BadmKeyClear)) Settings.BadmKeyClear = "U";
            if (string.IsNullOrEmpty(Settings.BadmKeyDash)) Settings.BadmKeyDash = "Space";
            if (Settings.ResolutionWidth < 640) Settings.ResolutionWidth = 1280;
            if (Settings.ResolutionHeight < 480) Settings.ResolutionHeight = 720;
            if (Settings.QualityLevel < 0) Settings.QualityLevel = 0;
            if (Settings.QualityLevel > 3) Settings.QualityLevel = 3;
        }

        private static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
        private static float Clamp(float v, float lo, float hi) { return v < lo ? lo : (v > hi ? hi : v); }

        public Dictionary<string, object> ToDictionary()
        {
            EnsureValid();
            var unlocked = new List<object>(UnlockedCharacters.Count);
            foreach (var c in UnlockedCharacters) unlocked.Add(c);
            var unlockedMaps = new List<object>(UnlockedMaps.Count);
            foreach (var m in UnlockedMaps) unlockedMaps.Add(m);
            var mapScores = new Dictionary<string, object>(MapHighScores.Count);
            foreach (var kv in MapHighScores) mapScores[kv.Key] = kv.Value;
            var explored = new Dictionary<string, object>(ExploredLandmarks.Count);
            foreach (var kv in ExploredLandmarks)
            {
                var ids = new List<object>();
                if (kv.Value != null) foreach (var id in kv.Value) ids.Add(id);
                explored[kv.Key] = ids;
            }
            return new Dictionary<string, object>
            {
                { "schemaVersion", SchemaVersion },
                { "highScore", HighScore },
                { "bestDistance", Math.Round(BestDistance, 2) },
                { "totalCherries", TotalCherries },
                { "totalBadges", TotalBadges },
                { "totalSpecials", TotalSpecials },
                { "totalHiddenEggs", TotalHiddenEggs },
                { "totalRuns", TotalRuns },
                { "selectedCharacter", SelectedCharacter },
                { "unlockedCharacters", unlocked },
                { "selectedMapId", SelectedMapId },
                { "unlockedMaps", unlockedMaps },
                { "mapHighScores", mapScores },
                { "exploredLandmarks", explored },
                { "checkpoints", Checkpoints.ToDictionary() },
                { "badminton", Badminton.ToDictionary() },
                { "hongQuan", HongQuan.ToDictionary() },
                { "pilot", Pilot.ToDictionary() },
                { "police", Police.ToDictionary() },
                { "lastSavedUtc", LastSavedUtc },
                { "settings", new Dictionary<string, object>
                {
                    { "masterVolume", Math.Round(Settings.MasterVolume, 3) },
                    { "musicVolume", Math.Round(Settings.MusicVolume, 3) },
                    { "sfxVolume", Math.Round(Settings.SfxVolume, 3) },
                    { "resolutionWidth", Settings.ResolutionWidth },
                    { "resolutionHeight", Settings.ResolutionHeight },
                    { "fullscreen", Settings.Fullscreen },
                    { "qualityLevel", Settings.QualityLevel },
                    { "tutorialEnabled", Settings.TutorialEnabled },
                    { "mouseSensitivity", Math.Round(Settings.MouseSensitivity, 3) },
                    { "invertCameraY", Settings.InvertCameraY },
                    { "walkCameraDistance", Math.Round(Settings.WalkCameraDistance, 2) },
                    { "walkCameraSpeed", Math.Round(Settings.WalkCameraSpeed, 3) },
                    { "cameraShakeEnabled", Settings.CameraShakeEnabled },
                    { "badmKeyNormal", Settings.BadmKeyNormal },
                    { "badmKeySmash", Settings.BadmKeySmash },
                    { "badmKeyDrop", Settings.BadmKeyDrop },
                    { "badmKeyClear", Settings.BadmKeyClear },
                    { "badmKeyDash", Settings.BadmKeyDash },
                }}
            };
        }

        public static SaveData FromJson(string json, out bool migrated)
        {
            migrated = false;
            var root = JsonAccess.Obj(MiniJson.Parse(json));
            if (root == null) throw new FormatException("Save root is not an object");

            int version = JsonAccess.Int(root, "schemaVersion", 0);
            if (version > CurrentSchemaVersion)
                throw new FormatException("Unsupported future save schemaVersion: " + version);

            var data = new SaveData();
            if (version == 0)
            {
                migrated = true;
                data.SchemaVersion = CurrentSchemaVersion;
                data.HighScore = (long)Math.Round(JsonAccess.Num(root, "bestScore", JsonAccess.Num(root, "highScore", 0)));
                data.BestDistance = JsonAccess.Num(root, "maxDistance", JsonAccess.Num(root, "bestDistance", 0));
                data.TotalCherries = JsonAccess.Int(root, "cherries", JsonAccess.Int(root, "stars", JsonAccess.Int(root, "totalStars", 0)));
            }
            else
            {
                if (version < CurrentSchemaVersion) migrated = true;
                data.SchemaVersion = CurrentSchemaVersion;
                data.HighScore = (long)Math.Round(JsonAccess.Num(root, "highScore", 0));
                data.BestDistance = JsonAccess.Num(root, "bestDistance", 0);
                data.TotalCherries = JsonAccess.Int(root, "totalCherries", JsonAccess.Int(root, "totalStars", 0));
                data.TotalBadges = JsonAccess.Int(root, "totalBadges", 0);
                data.TotalSpecials = JsonAccess.Int(root, "totalSpecials", 0);
                data.TotalHiddenEggs = JsonAccess.Int(root, "totalHiddenEggs", 0);
                data.TotalRuns = JsonAccess.Int(root, "totalRuns", 0);
                data.SelectedCharacter = JsonAccess.Str(root, "selectedCharacter", "toto_classic");
                data.UnlockedCharacters = JsonAccess.StrList(root, "unlockedCharacters");
                data.SelectedMapId = JsonAccess.Str(root, "selectedMapId", "ZHKU_HAIZHU");
                var uMaps = JsonAccess.StrList(root, "unlockedMaps");
                if (uMaps.Count > 0) data.UnlockedMaps = uMaps;
                var ms = JsonAccess.Obj(JsonAccess.Get(root, "mapHighScores"));
                if (ms != null)
                {
                    foreach (var kv in ms)
                        data.MapHighScores[kv.Key] = (long)Math.Round(JsonAccess.Num(ms, kv.Key, 0));
                }
                var ex = JsonAccess.Obj(JsonAccess.Get(root, "exploredLandmarks"));
                if (ex != null)
                {
                    foreach (var kv in ex)
                    {
                        var list = JsonAccess.StrList(ex, kv.Key);
                        if (list.Count > 0) data.ExploredLandmarks[kv.Key] = list;
                    }
                }
                data.Checkpoints = CheckpointSaveData.FromDict(JsonAccess.Obj(JsonAccess.Get(root, "checkpoints")));
                data.Badminton = BadmintonSaveData.FromDict(JsonAccess.Obj(JsonAccess.Get(root, "badminton")));
                data.HongQuan = HongQuanSaveData.FromDict(JsonAccess.Obj(JsonAccess.Get(root, "hongQuan")));
                data.Pilot = PilotSaveData.FromDict(JsonAccess.Obj(JsonAccess.Get(root, "pilot")));
                data.Police = PoliceSaveData.FromDict(JsonAccess.Obj(JsonAccess.Get(root, "police")));
                data.LastSavedUtc = JsonAccess.Str(root, "lastSavedUtc", "");

                var s = JsonAccess.Obj(JsonAccess.Get(root, "settings"));
                if (s != null)
                {
                    data.Settings.MasterVolume = (float)JsonAccess.Num(s, "masterVolume", 0.85);
                    data.Settings.MusicVolume = (float)JsonAccess.Num(s, "musicVolume", 0.70);
                    data.Settings.SfxVolume = (float)JsonAccess.Num(s, "sfxVolume", 0.90);
                    data.Settings.ResolutionWidth = JsonAccess.Int(s, "resolutionWidth", 1920);
                    data.Settings.ResolutionHeight = JsonAccess.Int(s, "resolutionHeight", 1080);
                    data.Settings.Fullscreen = JsonAccess.Bool(s, "fullscreen", false);
                    data.Settings.QualityLevel = JsonAccess.Int(s, "qualityLevel", 2);
                    data.Settings.TutorialEnabled = JsonAccess.Bool(s, "tutorialEnabled", true);
                    data.Settings.MouseSensitivity = (float)JsonAccess.Num(s, "mouseSensitivity", 1.0);
                    data.Settings.InvertCameraY = JsonAccess.Bool(s, "invertCameraY", false);
                    data.Settings.WalkCameraDistance = (float)JsonAccess.Num(s, "walkCameraDistance", 5.5);
                    data.Settings.WalkCameraSpeed = (float)JsonAccess.Num(s, "walkCameraSpeed", 1.0);
                    data.Settings.CameraShakeEnabled = JsonAccess.Bool(s, "cameraShakeEnabled", true);
                    data.Settings.BadmKeyNormal = JsonAccess.Str(s, "badmKeyNormal", "J");
                    data.Settings.BadmKeySmash = JsonAccess.Str(s, "badmKeySmash", "K");
                    data.Settings.BadmKeyDrop = JsonAccess.Str(s, "badmKeyDrop", "L");
                    data.Settings.BadmKeyClear = JsonAccess.Str(s, "badmKeyClear", "U");
                    data.Settings.BadmKeyDash = JsonAccess.Str(s, "badmKeyDash", "Space");
                }
            }
            data.EnsureValid();
            return data;
        }
    }

    public enum SaveLoadStatus
    {
        LoadedPrimary,
        RecoveredFromBackup,
        CreatedFresh,
        MigratedFromOlderVersion,
    }

    public sealed class SaveManager
    {
        public string SaveDirectory { get; private set; }
        public string PrimaryPath { get { return Path.Combine(SaveDirectory, "toto_save.json"); } }
        public string BackupPath { get { return Path.Combine(SaveDirectory, "toto_save.json.bak"); } }
        public string TempPath { get { return Path.Combine(SaveDirectory, "toto_save.json.tmp"); } }

        public SaveData Data { get; private set; }
        public SaveLoadStatus LastLoadStatus { get; private set; }
        public string LastError { get; private set; }

        public SaveManager(string directory)
        {
            if (string.IsNullOrEmpty(directory)) throw new ArgumentException("Save directory cannot be empty");
            SaveDirectory = directory;
            Data = new SaveData();
        }

        public SaveLoadStatus Load()
        {
            LastError = "";
            SaveData loaded;
            bool migrated;
            if (TryReadFile(PrimaryPath, out loaded, out migrated))
            {
                Data = loaded;
                LastLoadStatus = migrated ? SaveLoadStatus.MigratedFromOlderVersion : SaveLoadStatus.LoadedPrimary;
                if (migrated) Save();
                return LastLoadStatus;
            }
            if (TryReadFile(BackupPath, out loaded, out migrated))
            {
                Data = loaded;
                LastLoadStatus = SaveLoadStatus.RecoveredFromBackup;
                Save();
                return LastLoadStatus;
            }
            Data = new SaveData();
            Data.EnsureValid();
            LastLoadStatus = SaveLoadStatus.CreatedFresh;
            return LastLoadStatus;
        }

        private bool TryReadFile(string path, out SaveData data, out bool migrated)
        {
            data = null;
            migrated = false;
            if (!File.Exists(path)) return false;
            try
            {
                string text = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(text)) return false;
                data = SaveData.FromJson(text, out migrated);
                return true;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                return false;
            }
        }

        public bool Save()
        {
            try
            {
                Directory.CreateDirectory(SaveDirectory);
                Data.SchemaVersion = SaveData.CurrentSchemaVersion;
                Data.LastSavedUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
                Data.EnsureValid();

                string json = MiniJson.Serialize(Data.ToDictionary(), true);
                File.WriteAllText(TempPath, json, new UTF8Encoding(false));

                if (File.Exists(PrimaryPath))
                {
                    File.Copy(PrimaryPath, BackupPath, true);
                    File.Delete(PrimaryPath);
                }
                File.Move(TempPath, PrimaryPath);
                LastError = "";
                return true;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                try { if (File.Exists(TempPath)) File.Delete(TempPath); } catch { }
                return false;
            }
        }

        public bool TryUnlockCharacter(string charId)
        {
            var info = CharacterSkins.Find(charId);
            if (info == null || info.Id != charId) return false;
            if (Data.UnlockedCharacters.Contains(charId)) return true;
            if (Data.TotalCherries < info.CherryCost || Data.TotalBadges < info.BadgeCost) return false;
            Data.TotalCherries -= info.CherryCost;
            Data.TotalBadges -= info.BadgeCost;
            Data.UnlockedCharacters.Add(charId);
            Data.SelectedCharacter = charId;
            Save();
            return true;
        }

        public bool SelectCharacter(string charId)
        {
            if (!Data.UnlockedCharacters.Contains(charId)) return false;
            Data.SelectedCharacter = charId;
            Save();
            return true;
        }

        public bool SelectMap(string mapId)
        {
            if (string.IsNullOrEmpty(mapId) || !Data.UnlockedMaps.Contains(mapId)) return false;
            Data.SelectedMapId = mapId;
            Save();
            return true;
        }

        public bool TryUnlockMap(string mapId, int cherryCost)
        {
            if (string.IsNullOrEmpty(mapId)) return false;
            if (Data.UnlockedMaps.Contains(mapId)) return true;
            if (Data.TotalCherries < cherryCost) return false;
            Data.TotalCherries -= Math.Max(0, cherryCost);
            Data.UnlockedMaps.Add(mapId);
            Data.SelectedMapId = mapId;
            Save();
            return true;
        }

        public long GetMapHighScore(string mapId)
        {
            long v;
            return !string.IsNullOrEmpty(mapId) && Data.MapHighScores.TryGetValue(mapId, out v) ? v : 0;
        }

        public bool IsLandmarkExplored(string mapId, string landmarkId)
        {
            if (string.IsNullOrEmpty(mapId) || string.IsNullOrEmpty(landmarkId)) return false;
            List<string> list;
            if (Data.ExploredLandmarks.TryGetValue(mapId, out list) && list != null && list.Contains(landmarkId)) return true;
            var rec = Data.Checkpoints.GetOrCreate(mapId);
            return rec.CheckedInIds.Contains(landmarkId);
        }

        public int GetExploredLandmarkCount(string mapId)
        {
            if (string.IsNullOrEmpty(mapId)) return 0;
            var rec = Data.Checkpoints.GetOrCreate(mapId);
            List<string> list;
            int legacy = Data.ExploredLandmarks.TryGetValue(mapId, out list) && list != null ? list.Count : 0;
            return Math.Max(legacy, rec.CheckedInIds.Count);
        }

        public bool MarkLandmarkExplored(string mapId, string landmarkId)
        {
            if (string.IsNullOrEmpty(mapId) || string.IsNullOrEmpty(landmarkId)) return false;
            List<string> list;
            if (!Data.ExploredLandmarks.TryGetValue(mapId, out list) || list == null)
            {
                list = new List<string>();
                Data.ExploredLandmarks[mapId] = list;
            }
            var rec = Data.Checkpoints.GetOrCreate(mapId);
            bool newly = false;
            if (!list.Contains(landmarkId)) { list.Add(landmarkId); newly = true; }
            if (!rec.CheckedInIds.Contains(landmarkId)) { rec.CheckedInIds.Add(landmarkId); newly = true; }
            if (newly) Save();
            return newly;
        }

        public void MarkBossChallenged(string mapId, string checkpointId)
        {
            if (string.IsNullOrEmpty(mapId) || string.IsNullOrEmpty(checkpointId)) return;
            var rec = Data.Checkpoints.GetOrCreate(mapId);
            if (!rec.ChallengedBossIds.Contains(checkpointId))
            {
                rec.ChallengedBossIds.Add(checkpointId);
                Save();
            }
        }

        public bool IsCheckpointBossDefeated(string mapId, string checkpointId)
        {
            if (string.IsNullOrEmpty(mapId) || string.IsNullOrEmpty(checkpointId)) return false;
            return Data.Checkpoints.GetOrCreate(mapId).DefeatedBossIds.Contains(checkpointId);
        }

        public int GetDefeatedBossCount(string mapId)
        {
            if (string.IsNullOrEmpty(mapId)) return 0;
            return Data.Checkpoints.GetOrCreate(mapId).DefeatedBossIds.Count;
        }

        public bool IsCampusCompleted(string mapId)
        {
            return !string.IsNullOrEmpty(mapId) && Data.Checkpoints.CompletedCampuses.Contains(mapId);
        }

        public bool RecordRun(long score, double distance, int cherries, int badges, int specials, int hiddenEggs, string mapId = null)
        {
            bool newRecord = score > Data.HighScore;
            if (score > Data.HighScore) Data.HighScore = score;
            if (!string.IsNullOrEmpty(mapId))
            {
                long prevMap = GetMapHighScore(mapId);
                if (score > prevMap) Data.MapHighScores[mapId] = score;
            }
            if (distance > Data.BestDistance) Data.BestDistance = distance;
            Data.TotalCherries += Math.Max(0, cherries);
            Data.TotalBadges += Math.Max(0, badges);
            Data.TotalSpecials += Math.Max(0, specials);
            Data.TotalHiddenEggs += Math.Max(0, hiddenEggs);
            Data.TotalRuns++;
            Save();
            return newRecord;
        }

        public void RecordBadmintonMatch(bool won, int playerScore, int aiScore, int perfectHits, int cherryReward, int smashes, int difficulty, List<string> newAchievements, out bool unlockedOutfit)
        {
            unlockedOutfit = false;
            var b = Data.Badminton;
            b.MatchesPlayed++;
            b.TotalPerfectHits += Math.Max(0, perfectHits);
            b.TotalSmashes += Math.Max(0, smashes);
            if (playerScore > b.BestScore) b.BestScore = playerScore;
            int diff = playerScore - aiScore;
            if (diff > b.BestScoreDiff) b.BestScoreDiff = diff;
            if (won)
            {
                b.Wins++;
                b.CurrentWinStreak++;
                if (b.CurrentWinStreak > b.BestWinStreak) b.BestWinStreak = b.CurrentWinStreak;
                b.OutfitProgress = Math.Min(3, b.OutfitProgress + 2);
            }
            else
            {
                b.CurrentWinStreak = 0;
                b.OutfitProgress = Math.Min(3, b.OutfitProgress + 1);
            }

            Data.TotalCherries += Math.Max(0, cherryReward);

            TryAddAch(b.UnlockedAchievements, newAchievements, "初登羽球馆", b.MatchesPlayed >= 1);
            TryAddAch(b.UnlockedAchievements, newAchievements, "羽球首胜", b.Wins >= 1);
            TryAddAch(b.UnlockedAchievements, newAchievements, "连胜三场", b.BestWinStreak >= 3);
            TryAddAch(b.UnlockedAchievements, newAchievements, "暴力扣杀王", b.TotalSmashes >= 5);
            TryAddAch(b.UnlockedAchievements, newAchievements, "困难大师", won && difficulty >= 3);

            if ((won || b.OutfitProgress >= 3) && !Data.UnlockedCharacters.Contains("toto_badminton"))
            {
                Data.UnlockedCharacters.Add("toto_badminton");
                unlockedOutfit = true;
            }
            Save();
        }

        public void RecordHongQuanBattle(bool defeatedBoss, int battleScore, string rank, int maxCombo, int parries, int cherryReward, List<string> newAchievements, out bool unlockedOutfit)
        {
            bool isFirstClear, campusCompletedNow;
            int granted;
            RecordCheckpointBossBattle(null, null, null, null, defeatedBoss, battleScore, rank, maxCombo, parries, cherryReward, Math.Max(15, cherryReward / 4), 0, out isFirstClear, out campusCompletedNow, out granted, newAchievements, out unlockedOutfit);
        }

        /// <summary>Records a per-checkpoint Hong Quan Boss battle with higher first-clear reward vs modest repeat reward, Boss Codex unlock, and Campus Completion detection!</summary>
        public void RecordCheckpointBossBattle(
            string mapId, string checkpointId, string bossId, string bossDisplayName,
            bool defeatedBoss, int battleScore, string rank, int maxCombo, int parries,
            int firstClearReward, int repeatReward, int totalCheckpointsOnMap,
            out bool isFirstClear, out bool campusCompletedNow, out int grantedReward,
            List<string> newAchievements, out bool unlockedOutfit)
        {
            isFirstClear = false;
            campusCompletedNow = false;
            unlockedOutfit = false;
            var h = Data.HongQuan;
            h.ChallengesPlayed++;
            h.TotalParries += Math.Max(0, parries);
            if (maxCombo > h.MaxCombo) h.MaxCombo = maxCombo;
            if (battleScore > h.BestScore)
            {
                h.BestScore = battleScore;
                if (!string.IsNullOrEmpty(rank)) h.BestRank = rank;
            }

            if (!string.IsNullOrEmpty(mapId) && !string.IsNullOrEmpty(checkpointId))
                MarkBossChallenged(mapId, checkpointId);

            if (defeatedBoss)
            {
                h.BossDefeats++;
                if (!string.IsNullOrEmpty(mapId) && !string.IsNullOrEmpty(checkpointId))
                {
                    MarkLandmarkExplored(mapId, checkpointId);
                    var rec = Data.Checkpoints.GetOrCreate(mapId);
                    if (!rec.DefeatedBossIds.Contains(checkpointId))
                    {
                        rec.DefeatedBossIds.Add(checkpointId);
                        isFirstClear = true;
                    }
                    int prevBest;
                    if (!rec.BossBestScores.TryGetValue(checkpointId, out prevBest) || battleScore > prevBest)
                        rec.BossBestScores[checkpointId] = battleScore;

                    if (totalCheckpointsOnMap > 0 && rec.DefeatedBossIds.Count >= totalCheckpointsOnMap && !Data.Checkpoints.CompletedCampuses.Contains(mapId))
                    {
                        Data.Checkpoints.CompletedCampuses.Add(mapId);
                        campusCompletedNow = true;
                    }
                }
                else
                {
                    isFirstClear = true;
                }

                string codexEntry = !string.IsNullOrEmpty(bossDisplayName) ? bossDisplayName : (!string.IsNullOrEmpty(bossId) ? bossId : "蛮角牛头人");
                if (!h.UnlockedBossCodex.Contains(codexEntry)) h.UnlockedBossCodex.Add(codexEntry);

                if (!h.UnlockedMoves.Contains("虎鹤双形四连击")) h.UnlockedMoves.Add("虎鹤双形四连击");
                if (!h.UnlockedRewards.Contains("岭南洪拳武道服")) h.UnlockedRewards.Add("岭南洪拳武道服");
                if (!Data.UnlockedCharacters.Contains("toto_hongquan"))
                {
                    Data.UnlockedCharacters.Add("toto_hongquan");
                    unlockedOutfit = true;
                }
                grantedReward = isFirstClear ? Math.Max(20, firstClearReward) : Math.Max(10, repeatReward);
            }
            else
            {
                grantedReward = Math.Max(10, battleScore / 150);
            }

            Data.TotalCherries += grantedReward;

            TryAddAch(h.UnlockedAchievements, newAchievements, "初入演武场", h.ChallengesPlayed >= 1);
            TryAddAch(h.UnlockedAchievements, newAchievements, "降伏蛮角牛头人", h.BossDefeats >= 1);
            TryAddAch(h.UnlockedAchievements, newAchievements, "洪拳连击高手", h.MaxCombo >= 6);
            TryAddAch(h.UnlockedAchievements, newAchievements, "铁桥化劲大师", h.TotalParries >= 3);
            TryAddAch(h.UnlockedAchievements, newAchievements, "S级武道宗师", defeatedBoss && rank == "S");
            TryAddAch(h.UnlockedAchievements, newAchievements, "校园制霸宗师", Data.Checkpoints.CompletedCampuses.Count >= 1);
            Save();
        }

        public void RecordPilotMission(
            string missionId, bool completed, int flightScore, int landingScore,
            int cherryReward, List<string> newUnlocks)
        {
            var p = Data.Pilot;
            p.MissionsPlayed++;
            if (flightScore > p.BestFlightScore) p.BestFlightScore = flightScore;
            if (landingScore > p.BestLandingScore) p.BestLandingScore = landingScore;
            if (completed)
            {
                p.MissionsCompleted++;
                if (!string.IsNullOrEmpty(missionId) && !p.CompletedMissionIds.Contains(missionId))
                    p.CompletedMissionIds.Add(missionId);
            }
            Data.TotalCherries += Math.Max(0, cherryReward);

            TryAddAch(p.FlightBadges, newUnlocks, "见习飞翼徽章", p.MissionsCompleted >= 1);
            TryAddAch(p.FlightBadges, newUnlocks, "平稳着陆之星", landingScore >= 80);
            TryAddAch(p.FlightBadges, newUnlocks, "王牌机长金翼", p.CompletedMissionIds.Count >= 3 || flightScore >= 850);
            TryAddAch(p.UnlockedPilotOutfits, newUnlocks, "pilot_captain", p.MissionsCompleted >= 2);
            TryAddAch(p.UnlockedPilotOutfits, newUnlocks, "pilot_ace_shades", flightScore >= 900);
            TryAddAch(p.UnlockedAircraft, newUnlocks, "skywing_jetliner", p.MissionsCompleted >= 2 || flightScore >= 800);
            Save();
        }

        public void RecordPoliceMission(
            string missionId, bool completed, int arrestsMade, int missionScore, bool zeroFalseArrests,
            int cherryReward, List<string> newUnlocks)
        {
            var p = Data.Police;
            p.PatrolMissionsPlayed++;
            p.SuccessfulArrests += Math.Max(0, arrestsMade);
            if (missionScore > p.BestMissionScore) p.BestMissionScore = missionScore;
            if (completed)
            {
                p.MissionsCompleted++;
                if (!string.IsNullOrEmpty(missionId) && !p.CompletedMissionIds.Contains(missionId))
                    p.CompletedMissionIds.Add(missionId);
            }
            Data.TotalCherries += Math.Max(0, cherryReward);
            if (completed && arrestsMade > 0) Data.TotalBadges += 1;

            TryAddAch(p.UnlockedBadges, newUnlocks, "校园巡逻铜盾", p.MissionsCompleted >= 1);
            TryAddAch(p.UnlockedBadges, newUnlocks, "精准缉拿银星", p.SuccessfulArrests >= 1 && zeroFalseArrests);
            TryAddAch(p.UnlockedBadges, newUnlocks, "金盾战术宗师", p.CompletedMissionIds.Count >= 3 || missionScore >= 880);
            TryAddAch(p.UnlockedAccessories, newUnlocks, "police_gold_badge", p.SuccessfulArrests >= 1);
            TryAddAch(p.UnlockedAccessories, newUnlocks, "police_tactical_belt", p.MissionsCompleted >= 2);
            TryAddAch(p.UnlockedAchievements, newUnlocks, "初任警官", p.PatrolMissionsPlayed >= 1);
            TryAddAch(p.UnlockedAchievements, newUnlocks, "零误抓神探", completed && zeroFalseArrests && arrestsMade >= 1);
            TryAddAch(p.UnlockedAchievements, newUnlocks, "全能特训警官", p.CompletedMissionIds.Count >= 4);
            TryAddAch(p.UnlockedTitles, newUnlocks, "校园神探", p.MissionsCompleted >= 1);
            TryAddAch(p.UnlockedTitles, newUnlocks, "铁血追缉官", p.SuccessfulArrests >= 2);
            TryAddAch(p.UnlockedTitles, newUnlocks, "王牌警官", p.CompletedMissionIds.Count >= 3 && zeroFalseArrests);
            Save();
        }

        private static void TryAddAch(List<string> store, List<string> newly, string name, bool condition)
        {
            if (!condition || store.Contains(name)) return;
            store.Add(name);
            if (newly != null) newly.Add(name);
        }
    }
}
