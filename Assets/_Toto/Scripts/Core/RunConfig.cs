// Toto 快跑 - run configuration, campus zones and difficulty curve (engine independent).
using System;

namespace Toto.Sim
{
    public enum CampusZone
    {
        SWGate = 0,     // 西南门起跑区
        MainRoad = 1,   // 校园主道路
        Teaching = 2,   // 教学楼区域
        Library = 3,    // 图书馆与公共活动区域
        Garden = 4,     // 校园庭院和绿化区域
        North = 5,      // 北门与滨江方向
        Connector = 6,  // 游戏化连接段
    }

    public static class ZoneInfo
    {
        public const int Count = 7;

        public static string DisplayName(CampusZone z)
        {
            switch (z)
            {
                case CampusZone.SWGate: return "西南门起跑区";
                case CampusZone.MainRoad: return "校园主道路";
                case CampusZone.Teaching: return "教学楼区域";
                case CampusZone.Library: return "图书馆与公共活动区域";
                case CampusZone.Garden: return "校园庭院与绿化区域";
                case CampusZone.North: return "北门与滨江方向";
                case CampusZone.Connector: return "环线连接路段";
                default: return z.ToString();
            }
        }

        public static bool TryParse(string s, out CampusZone zone)
        {
            switch (s)
            {
                case "SWGate": zone = CampusZone.SWGate; return true;
                case "MainRoad": zone = CampusZone.MainRoad; return true;
                case "Teaching": zone = CampusZone.Teaching; return true;
                case "Library": zone = CampusZone.Library; return true;
                case "Garden": zone = CampusZone.Garden; return true;
                case "North": zone = CampusZone.North; return true;
                case "Connector": zone = CampusZone.Connector; return true;
                default: zone = CampusZone.MainRoad; return false;
            }
        }
    }

    public interface IZoneProvider
    {
        CampusZone ZoneAt(double runDistance);
    }

    public sealed class ConstantZoneProvider : IZoneProvider
    {
        private readonly CampusZone _zone;
        public ConstantZoneProvider(CampusZone zone) { _zone = zone; }
        public CampusZone ZoneAt(double runDistance) { return _zone; }
    }

    /// <summary>All gameplay tuning in one place. Values are SI units (m, s, m/s).</summary>
    public sealed class RunConfig
    {
        // Lanes & movement
        public float LaneWidth = 2.6f;
        public float LaneChangeTime = 0.16f;     // seconds to move one lane
        public float Gravity = 32f;
        public float JumpHeight = 1.45f;
        public float FastFallSpeed = 24f;
        public float SlideDuration = 0.72f;
        public float InputBufferTime = 0.2f;
        public float LandStateTime = 0.12f;

        // Player hit box
        public float PlayerHalfWidth = 0.32f;
        public float PlayerHalfDepth = 0.3f;
        public float StandHeight = 1.6f;
        public float SlideHeight = 0.75f;

        // Speed / difficulty
        public float StartSpeed = 10f;
        public float MaxSpeed = 23f;
        public float SpeedRampDistance = 2600f;  // e-folding distance of the speed curve
        public float MinReactionTime = 0.6f;     // hard floor on time between obstacle rows
        public float HumanReactionTime = 0.28f;  // used by the feasibility model for lane shifts

        // Generation window
        public float SafeStartDistance = 60f;
        public float SpawnAhead = 180f;
        public float DespawnBehind = 25f;
        public bool Tutorial = true;
        public bool PoliceTheme = false; // Enables police-academy training obstacle weighting on GDPolice campuses

        // Pickups & power-ups
        public float PickupRadius = 0.95f;
        public float MagnetRadius = 11f;
        public float MagnetDuration = 10f;
        public float CherryBoostDuration = 12f;
        public float ShieldInvulnerableTime = 1.2f;
        public int CherryBoostMultiplier = 2;

        // Scoring
        public int PointsPerCherry = 10;
        public int PointsPerBadge = 200;
        public int PointsPerSpecial = 500;

        public float JumpVelocity { get { return (float)Math.Sqrt(2.0 * Gravity * JumpHeight); } }
        public float AirTime { get { return 2f * JumpVelocity / Gravity; } }

        /// <summary>Lanes the player can shift between two rows separated by gapTime seconds.</summary>
        public int MaxLaneShift(double gapTime)
        {
            double usable = gapTime - HumanReactionTime;
            if (usable <= 0) return 0;
            int shift = (int)Math.Floor(usable / LaneChangeTime);
            return Math.Max(0, Math.Min(2, shift));
        }
    }

    public struct DifficultyState
    {
        public float Speed;
        public float GapTimeMin;
        public float GapTimeMax;
        public int MaxObstaclesPerRow;
        public float ComboChance;      // chance of a tight multi-row combo pattern
        public float CherryLineChance;
        public int Tier;               // 0..4
    }

    public static class Difficulty
    {
        public static DifficultyState Evaluate(RunConfig cfg, double distance)
        {
            double d = Math.Max(0, distance);
            double t = 1.0 - Math.Exp(-d / cfg.SpeedRampDistance);
            var s = new DifficultyState();
            s.Speed = (float)(cfg.StartSpeed + (cfg.MaxSpeed - cfg.StartSpeed) * t);
            // Row spacing in time shrinks with distance, but never below the hard floor.
            float floor = Math.Max(cfg.MinReactionTime, cfg.AirTime + 0.2f);
            s.GapTimeMin = Math.Max(floor, (float)(2.0 - 1.05 * t));
            s.GapTimeMax = Math.Max(s.GapTimeMin + 0.25f, (float)(2.8 - 1.4 * t));
            s.Tier = (int)Math.Min(4, d / 600.0);
            s.MaxObstaclesPerRow = d < 250 ? 1 : 2;
            s.ComboChance = d < 500 ? 0f : (float)Math.Min(0.35, 0.08 + (d - 500) / 8000.0);
            s.CherryLineChance = 0.75f;
            return s;
        }
    }
}
