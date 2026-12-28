// Toto 快跑 V2.4 - Unified CampusActivityDefinition (Badminton, HongQuanBoss, PilotFlight, PolicePatrol inside Campus Walk).
using System;
using System.Collections.Generic;

namespace Toto.Sim
{
    public enum CampusActivityType
    {
        Badminton = 0,
        HongQuanBoss = 1,
        PilotFlight = 2,
        PolicePatrol = 3,
    }

    public sealed class CampusActivityPoint
    {
        public string ActivityId;
        public string MapId;
        public CampusActivityType ActivityType;
        public string ActivityName;
        public string Subtitle;
        public string Description;
        public float PosX;
        public float PosZ;
        public float TriggerRadius = 10.5f;
        public string SceneReference;
        public int Reward = 40;
        public bool IsFictionalActivityZone = true;
    }

    public static class CampusActivityCatalog
    {
        /// <summary>Automatically places a clearly labeled fictionalized Badminton Activity Zone beside each campus's Gymnasium or Sports Field.</summary>
        public static CampusActivityPoint BuildBadmintonZoneForMap(CampusMapData map)
        {
            if (map == null) return null;

            Vec2 anchor = new Vec2(0, 0);
            string venueDesc = "游戏化校园羽毛球活动区（虚构室内球馆入口，非实测校舍内部）";
            bool foundAnchor = false;

            for (int i = 0; i < map.Buildings.Count; i++)
            {
                var b = map.Buildings[i];
                if (b.Type == "sports" && b.Footprint.Count >= 3)
                {
                    anchor = Geometry2D.Centroid(b.Footprint);
                    venueDesc = string.Format("位于 {0} 旁的游戏化羽毛球活动入口（进入原创 3D 室内羽毛球馆，不冒充真实建筑内部）。", b.Name);
                    foundAnchor = true;
                    break;
                }
            }

            if (!foundAnchor)
            {
                for (int i = 0; i < map.Areas.Count; i++)
                {
                    var a = map.Areas[i];
                    if (a.Type == "sportsfield" && a.Polygon.Count >= 3)
                    {
                        anchor = Geometry2D.Centroid(a.Polygon);
                        venueDesc = string.Format("位于 {0} 旁的游戏化校园羽毛球活动区（进入原创 3D 室内羽毛球馆自由练习或 AI 对战）。", a.Name);
                        foundAnchor = true;
                        break;
                    }
                }
            }

            Vec2 spot = SnapNearAnchorOrRoute(map, anchor, foundAnchor, 0.20, 6.5);

            return new CampusActivityPoint
            {
                ActivityId = map.CampusId + "_ACT_BADMINTON",
                MapId = map.CampusId,
                ActivityType = CampusActivityType.Badminton,
                ActivityName = "校园羽毛球活动区",
                Subtitle = "游戏化体育活动入口 · 自由练习 / 21分 AI 对战",
                Description = venueDesc,
                PosX = (float)spot.X,
                PosZ = (float)spot.Z,
                TriggerRadius = 10.5f,
                SceneReference = "80_BadmintonActivity",
                Reward = 45,
                IsFictionalActivityZone = true,
            };
        }

        /// <summary>Automatically places a clearly labeled fictionalized Aviation Experience Hub / Helipad inside every campus for Pilot Flight Experience.</summary>
        public static CampusActivityPoint BuildPilotZoneForMap(CampusMapData map)
        {
            if (map == null) return null;

            // Place near a wide plaza or open stretch ~36% along campus loop, strictly outside buildings and inside campus boundary!
            Vec2 anchor = new Vec2(0, 0);
            bool foundAnchor = false;
            for (int i = 0; i < map.Areas.Count; i++)
            {
                var a = map.Areas[i];
                if ((a.Type == "plaza" || a.Id.Contains("LAWN")) && a.Polygon.Count >= 3)
                {
                    anchor = Geometry2D.Centroid(a.Polygon);
                    foundAnchor = true;
                    break;
                }
            }
            Vec2 spot = SnapNearAnchorOrRoute(map, anchor, foundAnchor, 0.36, 5.0);

            return new CampusActivityPoint
            {
                ActivityId = map.CampusId + "_ACT_PILOT",
                MapId = map.CampusId,
                ActivityType = CampusActivityType.PilotFlight,
                ActivityName = "天翔飞行体验馆（航空停机坪）",
                Subtitle = "游戏化航空职业体验 · 换装飞行员与墨镜 · 6 大飞行任务",
                Description = "原创游戏化航空体验入口（不冒充真实校园建筑）。换上帅气航空制服与标志性墨镜，进入独立天翔岛机场驾驶 3D 卡通教练机，体验起飞、空中穿环、航线巡航与平稳着陆！",
                PosX = (float)spot.X,
                PosZ = (float)spot.Z,
                TriggerRadius = 10.5f,
                SceneReference = "82_PilotFlightActivity",
                Reward = 80,
                IsFictionalActivityZone = true,
            };
        }

        /// <summary>Automatically places a clearly labeled fictionalized Police Tactical Patrol & Training Center (featured on GDPolice Jiahe & Binjiang, fictional drill on other campuses).</summary>
        public static CampusActivityPoint BuildPoliceZoneForMap(CampusMapData map)
        {
            if (map == null) return null;

            bool isPoliceCampus = map.CampusId != null && map.CampusId.StartsWith("GuangdongPoliceCollege");
            Vec2 anchor = new Vec2(0, 0);
            bool foundAnchor = false;
            // Anchor near main gate plaza (~10% along route) on Police Campuses or ~62% along route on other campuses so it never overlaps Badminton or Pilot!
            double routeFrac = isPoliceCampus ? 0.10 : 0.62;
            if (isPoliceCampus && map.Gates.Count > 0)
            {
                anchor = map.Gates[0].Position;
                foundAnchor = true;
            }
            Vec2 spot = SnapNearAnchorOrRoute(map, anchor, foundAnchor, routeFrac, 4.5);

            string title = isPoliceCampus ? "警官学院警务训练中心" : "校园警务特训演练站（虚构剧情）";
            string desc = isPoliceCampus
                ? "游戏化警务战术实训入口（不冒充真实校舍内部，所有嫌犯均为原创虚构演练 NPC）。换上原创卡通警官制服与警徽，执行巡逻、线索勘察、目标识别、战术追缉与互动逮捕特训！"
                : "纯虚构卡通警务演练剧情入口（绝不暗示真实学校发生犯罪事件，所有人物均为原创虚构演练角色）。换上警官制服开启巡逻勘察与追缉逮捕挑战，完成后自动返回原校园位置！";

            return new CampusActivityPoint
            {
                ActivityId = map.CampusId + "_ACT_POLICE",
                MapId = map.CampusId,
                ActivityType = CampusActivityType.PolicePatrol,
                ActivityName = title,
                Subtitle = "游戏化警官职业体验 · 巡逻 / 线索调查 / 追逐 / 战术逮捕",
                Description = desc,
                PosX = (float)spot.X,
                PosZ = (float)spot.Z,
                TriggerRadius = 10.5f,
                SceneReference = "83_PolicePatrolActivity",
                Reward = 85,
                IsFictionalActivityZone = true,
            };
        }

        private static Vec2 SnapNearAnchorOrRoute(CampusMapData map, Vec2 anchor, bool hasAnchor, double fallbackRouteFrac, double nudgeDist)
        {
            Vec2 spot = anchor;
            if (map.Path != null && map.Path.Length > 10.0)
            {
                double bestD = double.MaxValue;
                Vec2 best = map.Path.PositionAt(Math.Min(map.Path.Length - 2.0, map.Path.Length * fallbackRouteFrac));
                if (hasAnchor)
                {
                    for (double s = 0; s < map.Path.Length; s += 3.5)
                    {
                        Vec2 rp = map.Path.PositionAt(s);
                        double d = Vec2.Distance(rp, anchor);
                        if (d < bestD) { bestD = d; best = rp; }
                    }
                    Vec2 dir = (anchor - best).Normalized;
                    Vec2 nudged = best + dir * Math.Min(nudgeDist, bestD * 0.45);
                    spot = IsSafeWalkSpot(map, nudged) ? nudged : best;
                }
                else
                {
                    spot = best;
                }
            }
            return spot;
        }

        private static bool IsSafeWalkSpot(CampusMapData map, Vec2 p)
        {
            if (map.Boundary.Count >= 3 && !Geometry2D.PointInPolygon(p, map.Boundary)) return false;
            for (int i = 0; i < map.Buildings.Count; i++)
            {
                var b = map.Buildings[i];
                if (b.CampusPart == "south" || b.Footprint.Count < 3) continue;
                if (Geometry2D.SignedDistanceToPolygon(p, b.Footprint) < 2.2) return false;
            }
            return true;
        }
    }
}
