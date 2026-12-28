// Toto 快跑 V2.4 - Pure C# 5 PatrolRoute, SuspectAiState, NpcProfile & Fictional Police Tactical Training Grounds layout (zero UnityEngine dependency).
using System;
using System.Collections.Generic;

namespace Toto.Sim
{
    /// <summary>Exact 6-state AI lifecycle for fictional drill Suspect & Civilian NPCs.</summary>
    public enum SuspectAiState
    {
        Idle = 0,
        Patrol = 1,
        Alert = 2,
        Escape = 3,
        Surrender = 4,
        Arrested = 5,
    }

    /// <summary>Pure C# 5 2D XZ waypoint coordinate.</summary>
    public struct PatrolPoint2D
    {
        public float X;
        public float Z;

        public PatrolPoint2D(float x, float z)
        {
            X = x;
            Z = z;
        }
    }

    /// <summary>Axis-aligned XZ obstacle block inside the Fictional Police Tactical Training Precinct.</summary>
    public struct PrecinctObstacleRect
    {
        public string Id;
        public string Label;
        public float MinX;
        public float MaxX;
        public float MinZ;
        public float MaxZ;
        public float Height;

        public PrecinctObstacleRect(string id, string label, float minX, float maxX, float minZ, float maxZ, float height)
        {
            Id = id;
            Label = label;
            MinX = minX;
            MaxX = maxX;
            MinZ = minZ;
            MaxZ = maxZ;
            Height = height;
        }

        public bool Contains(float x, float z, float pad)
        {
            return x >= MinX - pad && x <= MaxX + pad && z >= MinZ - pad && z <= MaxZ + pad;
        }
    }

    /// <summary>Ordered checkpoint on a patrol route.</summary>
    public sealed class PatrolWaypoint
    {
        public string Id;
        public string Label;
        public float X;
        public float Z;
        public float Radius;
        public bool Visited;

        public PatrolWaypoint()
        {
            Id = "";
            Label = "";
            Radius = 5.5f;
        }

        public PatrolWaypoint(string id, string label, float x, float z, float radius)
        {
            Id = id;
            Label = label;
            X = x;
            Z = z;
            Radius = radius > 0.5f ? radius : 5.5f;
            Visited = false;
        }
    }

    /// <summary>Fictional NPC profile for drill suspects and innocent campus civilians.</summary>
    public sealed class NpcProfile
    {
        public string NpcId;
        public string DisplayName;
        public bool IsTargetSuspect;
        public bool IsArmed;
        public float PatrolSpeed;
        public float EscapeSpeed;
        public float MaxResolve;
        public int CostumeVariant;
        public string ClueDescription;
        public float SpawnX;
        public float SpawnZ;
        public List<PatrolPoint2D> RoutePoints;

        public NpcProfile()
        {
            NpcId = "";
            DisplayName = "";
            PatrolSpeed = 2.6f;
            EscapeSpeed = 7.4f;
            MaxResolve = 100f;
            ClueDescription = "";
            RoutePoints = new List<PatrolPoint2D>();
        }
    }

    /// <summary>Ordered patrol route with loop/linear traversal and proximity checkpoint verification.</summary>
    public sealed class PatrolRouteData
    {
        public const float PrecinctHalfExtent = 64f;
        public const float HqX = 0f;
        public const float HqZ = -48f;
        public const float HqRadius = 7.5f;

        public string RouteId;
        public string RouteName;
        public bool Loop;
        public List<PatrolWaypoint> Waypoints;
        public int CurrentIndex;

        public PatrolRouteData()
        {
            RouteId = "";
            RouteName = "";
            Loop = false;
            Waypoints = new List<PatrolWaypoint>();
            CurrentIndex = 0;
        }

        public PatrolRouteData(string routeId, string routeName, bool loop)
        {
            RouteId = routeId;
            RouteName = routeName;
            Loop = loop;
            Waypoints = new List<PatrolWaypoint>();
            CurrentIndex = 0;
        }

        public int TotalCount
        {
            get { return Waypoints != null ? Waypoints.Count : 0; }
        }

        public int VisitedCount
        {
            get
            {
                if (Waypoints == null) return 0;
                int count = 0;
                for (int i = 0; i < Waypoints.Count; i++)
                {
                    if (Waypoints[i] != null && Waypoints[i].Visited) count++;
                }
                return count;
            }
        }

        public bool IsComplete
        {
            get
            {
                if (Waypoints == null || Waypoints.Count == 0) return true;
                return VisitedCount >= Waypoints.Count;
            }
        }

        public void ResetVisits()
        {
            CurrentIndex = 0;
            if (Waypoints == null) return;
            for (int i = 0; i < Waypoints.Count; i++)
            {
                if (Waypoints[i] != null) Waypoints[i].Visited = false;
            }
        }

        public static float DistanceTo(float x, float z, PatrolWaypoint wp)
        {
            if (wp == null) return float.MaxValue;
            float dx = x - wp.X;
            float dz = z - wp.Z;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        public static float Distance2D(float ax, float az, float bx, float bz)
        {
            float dx = ax - bx;
            float dz = az - bz;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Returns the current active waypoint (next unvisited in linear mode, or CurrentIndex in loop mode).</summary>
        public PatrolWaypoint SampleNextWaypoint()
        {
            if (Waypoints == null || Waypoints.Count == 0) return null;

            if (Loop)
            {
                if (CurrentIndex < 0 || CurrentIndex >= Waypoints.Count)
                    CurrentIndex = 0;
                return Waypoints[CurrentIndex];
            }

            for (int i = 0; i < Waypoints.Count; i++)
            {
                int idx = (CurrentIndex + i) % Waypoints.Count;
                if (Waypoints[idx] != null && !Waypoints[idx].Visited)
                {
                    CurrentIndex = idx;
                    return Waypoints[idx];
                }
            }
            return null;
        }

        public float DistanceToCurrent(float x, float z)
        {
            PatrolWaypoint next = SampleNextWaypoint();
            return DistanceTo(x, z, next);
        }

        /// <summary>Marks the current active waypoint visited when within its trigger radius.</summary>
        public bool VisitNear(float x, float z)
        {
            PatrolWaypoint ignored;
            return VisitNear(x, z, out ignored);
        }

        /// <summary>Marks the current active waypoint visited when within its trigger radius and outputs it.</summary>
        public bool VisitNear(float x, float z, out PatrolWaypoint visitedWaypoint)
        {
            visitedWaypoint = null;
            if (Waypoints == null || Waypoints.Count == 0) return false;

            PatrolWaypoint current = SampleNextWaypoint();
            if (current != null && DistanceTo(x, z, current) <= current.Radius)
            {
                current.Visited = true;
                visitedWaypoint = current;
                if (Loop)
                {
                    CurrentIndex = (CurrentIndex + 1) % Waypoints.Count;
                }
                else
                {
                    CurrentIndex = Math.Min(Waypoints.Count - 1, CurrentIndex + 1);
                }
                return true;
            }

            return false;
        }

        /// <summary>Returns the 4 obstacle-free-avenue quadrant training blocks inside [-65..65] x [-65..65].</summary>
        public static List<PrecinctObstacleRect> GetTrainingPrecinctObstacles()
        {
            var list = new List<PrecinctObstacleRect>(4);
            list.Add(new PrecinctObstacleRect("Block_NW", "战术模拟教学楼", -32f, -15f, 15f, 32f, 9.5f));
            list.Add(new PrecinctObstacleRect("Block_NE", "警务实训演练馆", 15f, 32f, 15f, 32f, 10.5f));
            list.Add(new PrecinctObstacleRect("Block_SW", "情报研判演练楼", -32f, -15f, -31f, -15f, 8.8f));
            list.Add(new PrecinctObstacleRect("Block_SE", "特勤装备保障楼", 15f, 32f, -31f, -15f, 9.2f));
            return list;
        }

        /// <summary>Checks whether an XZ position is strictly inside precinct bounds and outside all 4 quadrant buildings.</summary>
        public static bool IsPointWalkable(float x, float z, float padding)
        {
            float limit = PrecinctHalfExtent - padding;
            if (x < -limit || x > limit || z < -limit || z > limit) return false;

            // Keep HQ rear facade arch pillars clear (HQ arch sits at z = -54..-58, x = -12..12)
            if (z < -53.2f && x > -12.5f && x < 12.5f) return false;

            List<PrecinctObstacleRect> obs = GetTrainingPrecinctObstacles();
            for (int i = 0; i < obs.Count; i++)
            {
                if (obs[i].Contains(x, z, padding)) return false;
            }
            return true;
        }

        /// <summary>Factory building clean, obstacle-free fictional Police Tactical Training Grounds routes around HQ (0, -48).</summary>
        public static List<PatrolRouteData> BuildTrainingPrecinctRoutes()
        {
            var routes = new List<PatrolRouteData>(4);

            // 0: Standard 4-checkpoint full precinct patrol (Mission A)
            var patrol4 = new PatrolRouteData("precinct_patrol_4", "警务演练场四点标准巡逻线", false);
            patrol4.Waypoints.Add(new PatrolWaypoint("wp_west", "西区大道巡防哨点", -40f, -6f, 5.8f));
            patrol4.Waypoints.Add(new PatrolWaypoint("wp_north", "北区战术广场哨点", 0f, 40f, 5.8f));
            patrol4.Waypoints.Add(new PatrolWaypoint("wp_east", "东区综合巡防哨点", 40f, -6f, 5.8f));
            patrol4.Waypoints.Add(new PatrolWaypoint("wp_center", "中央星徽广场哨点", 0f, -10f, 5.8f));
            routes.Add(patrol4);

            // 1: Compact 2-checkpoint patrol opening for Full Police Drill (Mission F)
            var patrol2 = new PatrolRouteData("precinct_patrol_2", "特训联勤前哨巡防线", false);
            patrol2.Waypoints.Add(new PatrolWaypoint("wp_f1", "西侧大道警戒点", -38f, -2f, 5.8f));
            patrol2.Waypoints.Add(new PatrolWaypoint("wp_f2", "中央广场指挥点", 0f, 18f, 5.8f));
            routes.Add(patrol2);

            // 2: Outer perimeter tactical escape loop (completely clear along x=±40, z=±40/-38)
            var outerEscape = new PatrolRouteData("suspect_outer_escape", "外环战术追逐环线", true);
            outerEscape.Waypoints.Add(new PatrolWaypoint("esc_ne", "东北环路口", 40f, 40f, 4.5f));
            outerEscape.Waypoints.Add(new PatrolWaypoint("esc_nw", "西北环路口", -40f, 40f, 4.5f));
            outerEscape.Waypoints.Add(new PatrolWaypoint("esc_sw", "西南环路口", -40f, -38f, 4.5f));
            outerEscape.Waypoints.Add(new PatrolWaypoint("esc_se", "东南环路口", 40f, -38f, 4.5f));
            routes.Add(outerEscape);

            // 3: Central cross avenue patrol loop
            var crossLoop = new PatrolRouteData("suspect_cross_loop", "中轴交叉巡游路线", true);
            crossLoop.Waypoints.Add(new PatrolWaypoint("cr_n", "北中轴口", 0f, 38f, 4.0f));
            crossLoop.Waypoints.Add(new PatrolWaypoint("cr_e", "东大道口", 38f, 0f, 4.0f));
            crossLoop.Waypoints.Add(new PatrolWaypoint("cr_s", "南中轴口", 0f, -18f, 4.0f));
            crossLoop.Waypoints.Add(new PatrolWaypoint("cr_w", "西大道口", -38f, 0f, 4.0f));
            routes.Add(crossLoop);

            return routes;
        }

        /// <summary>Convenience helper returning the 3 friendly innocent Civilian NPCs patrolling safe precinct plazas.</summary>
        public static List<NpcProfile> BuildInnocentCivilians()
        {
            var list = new List<NpcProfile>(3);

            var civ1 = new NpcProfile();
            civ1.NpcId = "civ_student_lin";
            civ1.DisplayName = "热心同学 · 小林（普通市民）";
            civ1.IsTargetSuspect = false;
            civ1.IsArmed = false;
            civ1.PatrolSpeed = 2.1f;
            civ1.EscapeSpeed = 2.1f;
            civ1.MaxResolve = 100f;
            civ1.CostumeVariant = 0; // Mint green sweater
            civ1.ClueDescription = "普通校园演练观摩市民，未佩戴任何蒙面标识。";
            civ1.SpawnX = -10f;
            civ1.SpawnZ = -22f;
            civ1.RoutePoints.Add(new PatrolPoint2D(-10f, -22f));
            civ1.RoutePoints.Add(new PatrolPoint2D(-10f, -4f));
            civ1.RoutePoints.Add(new PatrolPoint2D(-2f, -4f));
            civ1.RoutePoints.Add(new PatrolPoint2D(-2f, -22f));
            list.Add(civ1);

            var civ2 = new NpcProfile();
            civ2.NpcId = "civ_runner_chen";
            civ2.DisplayName = "慢跑市民 · 阿晨（普通市民）";
            civ2.IsTargetSuspect = false;
            civ2.IsArmed = false;
            civ2.PatrolSpeed = 2.4f;
            civ2.EscapeSpeed = 2.4f;
            civ2.MaxResolve = 100f;
            civ2.CostumeVariant = 1; // Sky blue sweater
            civ2.ClueDescription = "在中央广场周边散步的演练场普通市民。";
            civ2.SpawnX = 11f;
            civ2.SpawnZ = 8f;
            civ2.RoutePoints.Add(new PatrolPoint2D(11f, 8f));
            civ2.RoutePoints.Add(new PatrolPoint2D(36f, 8f));
            civ2.RoutePoints.Add(new PatrolPoint2D(36f, -6f));
            civ2.RoutePoints.Add(new PatrolPoint2D(11f, -6f));
            list.Add(civ2);

            var civ3 = new NpcProfile();
            civ3.NpcId = "civ_volunteer_su";
            civ3.DisplayName = "志愿向导 · 小苏（普通市民）";
            civ3.IsTargetSuspect = false;
            civ3.IsArmed = false;
            civ3.PatrolSpeed = 2.0f;
            civ3.EscapeSpeed = 2.0f;
            civ3.MaxResolve = 100f;
            civ3.CostumeVariant = 2; // Warm coral pastel sweater
            civ3.ClueDescription = "北区广场演练志愿者，绝非目标嫌犯。";
            civ3.SpawnX = -9f;
            civ3.SpawnZ = 24f;
            civ3.RoutePoints.Add(new PatrolPoint2D(-9f, 24f));
            civ3.RoutePoints.Add(new PatrolPoint2D(9f, 24f));
            civ3.RoutePoints.Add(new PatrolPoint2D(9f, 38f));
            civ3.RoutePoints.Add(new PatrolPoint2D(-9f, 38f));
            list.Add(civ3);

            return list;
        }
    }
}
