// Toto 快跑 V2.2 - Data-driven per-campus CheckpointDefinition & Minotaur Boss encounter configuration (engine-independent Sim layer).
using System;
using System.Collections.Generic;

namespace Toto.Sim
{
    public enum BossDifficultyTier
    {
        Normal = 0,   // 普通 Boss
        Elite = 1,    // 精英 Boss
        Advanced = 2, // 高级 Boss
        Final = 3,    // 最终 Boss
    }

    public sealed class BossEncounterConfig
    {
        public string BossId = "BOSS_MINOTAUR_STD";
        public string BossName = "蛮角牛头人";
        public string BossTitle = "演武守卫";
        public BossDifficultyTier Tier = BossDifficultyTier.Normal;
        public int MaxHp = 480;
        public float AttackPowerScale = 1.0f;
        public float DefenseFactor = 0.0f;      // 0..0.20 modest armor mitigation
        public float MoveSpeedScale = 1.0f;
        public float CadenceScale = 1.0f;       // >1 = brisker rhythm, never < 0.55s warning!
        public bool EnableCharge = true;
        public bool EnableStomp = true;
        public bool EnableCombo = true;
        public int VisualVariant = 0;           // 0=Bronze/Crimson, 1=Cobalt/Steel, 2=Flame/Gold, 3=Obsidian/ImperialGold
        public string SkillsSummary = "挥击 · 重击砸地";

        public static string TierDisplayName(BossDifficultyTier tier)
        {
            switch (tier)
            {
                case BossDifficultyTier.Normal: return "普通 Boss";
                case BossDifficultyTier.Elite: return "精英 Boss";
                case BossDifficultyTier.Advanced: return "高级 Boss";
                case BossDifficultyTier.Final: return "最终 Boss";
                default: return "普通 Boss";
            }
        }
    }

    public sealed class CheckpointDefinition
    {
        public string CheckpointId;
        public string MapId;
        public string DisplayName;
        public string Category;
        public string Description;
        public float PosX;
        public float PosZ;
        public float PosY = .05f;
        public string BuildingId = "";
        public int Floor;
        public float InteractionRadius = 9.5f;
        public bool Verified = true;
        public bool IsUnlocked = true;
        public BossEncounterConfig Boss = new BossEncounterConfig();
        public int FirstClearReward = 80;
        public int RepeatReward = 20;
    }

    /// <summary>Builds authentic, map-independent checkpoints & tiered Minotaur Bosses for ANY CampusMapData without hardcoding a single campus.</summary>
    public static class CampusCheckpointCatalog
    {
        private static readonly string[] NormalNames = { "青铜角卫牛头人", "校门巡逻牛头人", "石桥力士牛头人" };
        private static readonly string[] EliteNames = { "铁甲双角牛头人", "玄钢重盾牛头人", "疾风冲锋牛头人" };
        private static readonly string[] AdvancedNames = { "赤焰战纹牛头人", "裂地雷蹄牛头人", "狂涛连击牛头人" };
        private static readonly string[] FinalNames = { "玄金霸主蛮角牛王", "镇校宗师蛮角牛王" };

        public static List<CheckpointDefinition> BuildForMap(CampusMapData map)
        {
            var result = new List<CheckpointDefinition>();
            if (map == null) return result;
            var usedIds = new HashSet<string>();

            // 1. Campus Gates
            for (int i = 0; i < map.Gates.Count; i++)
            {
                var g = map.Gates[i];
                if (!usedIds.Add(g.Id)) continue;
                Vec2 safe = OffsetInwardSafe(map, g.Position, g.FacingDeg, 5.0);
                string desc = string.IsNullOrEmpty(g.Notes)
                    ? string.Format("{0}主要出入口（数据来源：{1}）。", map.Name, string.IsNullOrEmpty(g.Source) ? "校园实测资料" : g.Source)
                    : g.Notes;
                result.Add(MakeCheckpoint(map.CampusId, g.Id, g.Name, "校门", desc, safe, g.Verified));
            }

            // 2. Named Campus Landmarks (excluding repetitive hoops/goals and gate duplicates)
            for (int i = 0; i < map.Landmarks.Count; i++)
            {
                var lm = map.Landmarks[i];
                if (lm.Id.Contains("_HOOP_") || lm.Id.Contains("_SOCCER_GOAL_")) continue;
                bool dupGate = false;
                for (int g = 0; g < map.Gates.Count; g++)
                    if (map.Gates[g].Name == lm.Name || Vec2.Distance(map.Gates[g].Position, lm.Position) < 14.0) { dupGate = true; break; }
                if (dupGate || !usedIds.Add(lm.Id)) continue;
                Vec2 safe = OffsetInwardSafe(map, lm.Position, lm.FacingDeg, 3.8);
                string desc = !string.IsNullOrEmpty(lm.Description) ? lm.Description
                    : (!string.IsNullOrEmpty(lm.Notes) ? lm.Notes
                    : string.Format("{0}校园地标（来源：{1}）。", map.Name, string.IsNullOrEmpty(lm.Source) ? "公开校园资料" : lm.Source));
                result.Add(MakeCheckpoint(map.CampusId, lm.Id, lm.Name, "地标", desc, safe, lm.Verified));
            }

            // 3. Key Verified Buildings (up to 6 per campus, placed safely outside walls!)
            int addedBldgs = 0;
            for (int i = 0; i < map.Buildings.Count && addedBldgs < 6; i++)
            {
                var b = map.Buildings[i];
                if (!b.Verified || b.CampusPart == "south" || b.Footprint.Count < 3) continue;
                if (!usedIds.Add(b.Id)) continue;
                Vec2 approach = ComputeBuildingApproach(map, b);
                string cat = BuildingCategory(b.Type);
                string desc = !string.IsNullOrEmpty(b.Notes) ? b.Notes
                    : string.Format("{0}已核实校园建筑：{1}（类别：{2}；来源：{3}）。", map.Name, b.Name, cat, string.IsNullOrEmpty(b.Source) ? "公开矢量与规划资料" : b.Source);
                result.Add(MakeCheckpoint(map.CampusId, b.Id, b.Name, cat, desc, approach, true));
                addedBldgs++;
            }

            // 4. Verified Sports Track / Main Plaza / Pond (up to 2)
            int addedAreas = 0;
            for (int i = 0; i < map.Areas.Count && addedAreas < 2; i++)
            {
                var a = map.Areas[i];
                if (a.Polygon.Count < 3) continue;
                if (!(a.Id.Contains("TRACK") || a.Id.Contains("PLAZA_CENTRAL") || a.Id.Contains("GARDEN_POND"))) continue;
                if (!usedIds.Add(a.Id)) continue;
                Vec2 c = Geometry2D.Centroid(a.Polygon);
                Vec2 safe = SnapSafe(map, c);
                string cat = a.Id.Contains("TRACK") ? "操场" : (a.Type == "water" ? "景观" : "广场");
                string desc = string.Format("{0}校园公共空间：{1}（来源：{2}）。", map.Name, a.Name, string.IsNullOrEmpty(a.Source) ? "航拍与规划核验" : a.Source);
                result.Add(MakeCheckpoint(map.CampusId, a.Id, a.Name, cat, desc, safe, a.Verified));
                addedAreas++;
            }

            // Assign progressive Boss difficulty tiers (Normal -> Elite -> Advanced -> Final Boss on the last checkpoint!)
            int n = result.Count;
            for (int i = 0; i < n; i++)
            {
                BossDifficultyTier tier;
                if (n <= 1 || i == n - 1) tier = BossDifficultyTier.Final;
                else if (i == 0) tier = BossDifficultyTier.Normal;
                else if (i * 3 < n) tier = BossDifficultyTier.Normal;
                else if (i * 3 < n * 2) tier = BossDifficultyTier.Elite;
                else tier = BossDifficultyTier.Advanced;

                AssignBossProfile(result[i], i, tier, map.Name);
            }

            return result;
        }

        private static void AssignBossProfile(CheckpointDefinition cp, int index, BossDifficultyTier tier, string campusName)
        {
            var cfg = new BossEncounterConfig();
            cfg.BossId = cp.MapId + "_BOSS_" + cp.CheckpointId;
            cfg.Tier = tier;
            cfg.BossTitle = cp.DisplayName + " · " + BossEncounterConfig.TierDisplayName(tier);

            switch (tier)
            {
                case BossDifficultyTier.Normal:
                    cfg.BossName = NormalNames[index % NormalNames.Length];
                    cfg.MaxHp = 420;
                    cfg.AttackPowerScale = 0.85f;
                    cfg.DefenseFactor = 0.0f;
                    cfg.MoveSpeedScale = 0.92f;
                    cfg.CadenceScale = 0.88f;
                    cfg.EnableCharge = false;
                    cfg.EnableStomp = false;
                    cfg.EnableCombo = false;
                    cfg.VisualVariant = 0;
                    cfg.SkillsSummary = "普通挥击 · 重击砸地 · 稳健格挡";
                    cp.FirstClearReward = 65;
                    cp.RepeatReward = 15;
                    break;
                case BossDifficultyTier.Elite:
                    cfg.BossName = EliteNames[index % EliteNames.Length];
                    cfg.MaxHp = 510;
                    cfg.AttackPowerScale = 0.95f;
                    cfg.DefenseFactor = 0.06f;
                    cfg.MoveSpeedScale = 1.00f;
                    cfg.CadenceScale = 1.00f;
                    cfg.EnableCharge = true;
                    cfg.EnableStomp = false;
                    cfg.EnableCombo = true;
                    cfg.VisualVariant = 1;
                    cfg.SkillsSummary = "挥击 · 重击 · 蛮角冲撞 · 连环狂击";
                    cp.FirstClearReward = 95;
                    cp.RepeatReward = 22;
                    break;
                case BossDifficultyTier.Advanced:
                    cfg.BossName = AdvancedNames[index % AdvancedNames.Length];
                    cfg.MaxHp = 580;
                    cfg.AttackPowerScale = 1.02f;
                    cfg.DefenseFactor = 0.10f;
                    cfg.MoveSpeedScale = 1.06f;
                    cfg.CadenceScale = 1.12f;
                    cfg.EnableCharge = true;
                    cfg.EnableStomp = true;
                    cfg.EnableCombo = true;
                    cfg.VisualVariant = 2;
                    cfg.SkillsSummary = "全五式技能 · 震地践踏 · 快节奏连段";
                    cp.FirstClearReward = 130;
                    cp.RepeatReward = 30;
                    break;
                default: // Final
                    cfg.BossName = FinalNames[index % FinalNames.Length];
                    cfg.MaxHp = 650;
                    cfg.AttackPowerScale = 1.08f;
                    cfg.DefenseFactor = 0.14f;
                    cfg.MoveSpeedScale = 1.12f;
                    cfg.CadenceScale = 1.22f;
                    cfg.EnableCharge = true;
                    cfg.EnableStomp = true;
                    cfg.EnableCombo = true;
                    cfg.VisualVariant = 3;
                    cfg.SkillsSummary = "三阶段全技宗师 · 冲撞 + 震地 + 三连狂击";
                    cp.FirstClearReward = 200;
                    cp.RepeatReward = 45;
                    break;
            }
            cp.Boss = cfg;
        }

        private static CheckpointDefinition MakeCheckpoint(string mapId, string id, string name, string cat, string desc, Vec2 pos, bool verified)
        {
            return new CheckpointDefinition
            {
                CheckpointId = id,
                MapId = mapId,
                DisplayName = name,
                Category = cat,
                Description = desc,
                PosX = (float)pos.X,
                PosZ = (float)pos.Z,
                InteractionRadius = 9.5f,
                Verified = verified,
                IsUnlocked = true,
            };
        }

        private static string BuildingCategory(string type)
        {
            switch (type)
            {
                case "admin": return "行政楼";
                case "library": return "图书馆";
                case "teaching": return "教学楼";
                case "lab": return "实验/科技楼";
                case "sports": return "体育场馆";
                case "dorm": return "宿舍区";
                case "canteen": return "生活区";
                default: return "校舍";
            }
        }

        private static Vec2 OffsetInwardSafe(CampusMapData map, Vec2 origin, float facingDeg, double offset)
        {
            double rad = facingDeg * Math.PI / 180.0;
            Vec2 dir = new Vec2(Math.Sin(rad), Math.Cos(rad));
            Vec2 cand = origin + dir * offset;
            if (IsSafe(map, cand)) return cand;
            return SnapSafe(map, origin);
        }

        private static Vec2 ComputeBuildingApproach(CampusMapData map, CampusBuilding b)
        {
            Vec2 center = Geometry2D.Centroid(b.Footprint);
            if (map.Path != null && map.Path.Length > 10.0)
            {
                double bestD = double.MaxValue;
                Vec2 best = center;
                for (double s = 0; s < map.Path.Length; s += 4.0)
                {
                    Vec2 rp = map.Path.PositionAt(s);
                    double d = Vec2.Distance(rp, center);
                    if (d < bestD) { bestD = d; best = rp; }
                }
                Vec2 toward = (center - best).Normalized;
                for (double f = 0.6; f >= 0.0; f -= 0.2)
                {
                    Vec2 cand = best + toward * (bestD * f);
                    if (IsSafe(map, cand)) return cand;
                }
                return best;
            }
            return SnapSafe(map, center);
        }

        private static Vec2 SnapSafe(CampusMapData map, Vec2 raw)
        {
            if (IsSafe(map, raw)) return raw;
            if (map.Path != null && map.Path.Length > 4.0)
            {
                double bestD = double.MaxValue;
                Vec2 best = raw;
                for (double s = 0; s < map.Path.Length; s += 5.0)
                {
                    Vec2 p = map.Path.PositionAt(s);
                    double d = Vec2.Distance(p, raw);
                    if (d < bestD) { bestD = d; best = p; }
                }
                return best;
            }
            return raw;
        }

        private static bool IsSafe(CampusMapData map, Vec2 p)
        {
            if (map.Boundary.Count >= 3 && !Geometry2D.PointInPolygon(p, map.Boundary)) return false;
            for (int i = 0; i < map.Buildings.Count; i++)
            {
                var b = map.Buildings[i];
                if (b.CampusPart == "south" || b.Footprint.Count < 3) continue;
                if (Geometry2D.SignedDistanceToPolygon(p, b.Footprint) < 2.0) return false;
            }
            return true;
        }
    }
}
