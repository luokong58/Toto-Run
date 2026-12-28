// Toto 快跑 V2.4 - 6-Mission Pilot Flight Mission Manager (pure C# 5, zero UnityEngine dependency).
using System;
using System.Collections.Generic;

namespace Toto.Sim
{
    public enum FlightMissionKind
    {
        TakeoffTraining = 0,     // A: 起飞训练
        RouteCheckpoints = 1,    // B: 航线检查点
        AerialSkyRings = 2,      // C: 穿越空中环形标记
        ScenicCircuit = 3,       // D: 指定航线飞行
        SmoothLanding = 4,       // E: 平稳着陆
        FullFlightTest = 5       // F: 完整飞行任务
    }

    public sealed class MissionWaypoint
    {
        public float X;
        public float Y;
        public float Z;
        public float Radius;
        public bool IsRing;
        public bool Passed;
        public string Label;
        public float FacingYawDeg;

        public MissionWaypoint(float x, float y, float z, float radius, bool isRing, string label, float facingYawDeg)
        {
            X = x;
            Y = y;
            Z = z;
            Radius = radius;
            IsRing = isRing;
            Passed = false;
            Label = label;
            FacingYawDeg = facingYawDeg;
        }
    }

    public sealed class FlightMissionDefinition
    {
        public FlightMissionKind Kind;
        public string MissionId;
        public string Code;
        public string DisplayName;
        public string ShortName;
        public string Description;
        public int BaseCherryReward;
        public float ParTimeSeconds;
    }

    public sealed class FlightMissionManager
    {
        public static readonly FlightMissionDefinition[] AllMissions =
        {
            new FlightMissionDefinition
            {
                Kind = FlightMissionKind.TakeoffTraining,
                MissionId = "pilot_takeoff",
                Code = "A",
                DisplayName = "任务 A · 起飞训练",
                ShortName = "A 起飞",
                Description = "推满油门沿跑道滑跑加速，拉升离地爬升至 40 米并按 G 收起起落架。",
                BaseCherryReward = 45,
                ParTimeSeconds = 35f
            },
            new FlightMissionDefinition
            {
                Kind = FlightMissionKind.RouteCheckpoints,
                MissionId = "pilot_checkpoints",
                Code = "B",
                DisplayName = "任务 B · 航线检查点",
                ShortName = "B 航点",
                Description = "从天翔岛跑道起飞，依次通过环岛 5 处大型航线检查点。",
                BaseCherryReward = 65,
                ParTimeSeconds = 85f
            },
            new FlightMissionDefinition
            {
                Kind = FlightMissionKind.AerialSkyRings,
                MissionId = "pilot_rings",
                Code = "C",
                DisplayName = "任务 C · 穿越空中环形标记",
                ShortName = "C 穿环",
                Description = "起飞后连续穿越 6 个高空金色环形标记，体验爬升盘旋与俯冲滑翔！",
                BaseCherryReward = 80,
                ParTimeSeconds = 95f
            },
            new FlightMissionDefinition
            {
                Kind = FlightMissionKind.ScenicCircuit,
                MissionId = "pilot_route",
                Code = "D",
                DisplayName = "任务 D · 指定航线飞行",
                ShortName = "D 航线",
                Description = "保持 35–160 m 巡航高度带，沿 6 个海岸观光航标完成指定环岛航线。",
                BaseCherryReward = 75,
                ParTimeSeconds = 100f
            },
            new FlightMissionDefinition
            {
                Kind = FlightMissionKind.SmoothLanding,
                MissionId = "pilot_landing",
                Code = "E",
                DisplayName = "任务 E · 平稳着陆",
                ShortName = "E 着陆",
                Description = "五边空中进近开局：按 G 放下起落架，穿过下滑道门平稳接地并按 Space 刹车停稳！",
                BaseCherryReward = 80,
                ParTimeSeconds = 55f
            },
            new FlightMissionDefinition
            {
                Kind = FlightMissionKind.FullFlightTest,
                MissionId = "pilot_full",
                Code = "F",
                DisplayName = "任务 F · 完整飞行任务",
                ShortName = "F 完整",
                Description = "全流程王牌机长考核：跑道起飞 → 收起落架 → 穿越 4 环绕场 → 放起落架 → 平稳着陆停稳！",
                BaseCherryReward = 110,
                ParTimeSeconds = 115f
            }
        };

        public FlightMissionKind ActiveKind { get; private set; }
        public FlightMissionDefinition ActiveDefinition { get; private set; }
        public List<MissionWaypoint> Waypoints { get; private set; }
        public int ActiveWaypointIndex { get; private set; }
        public int CheckpointsPassed { get; private set; }
        public int TotalCheckpoints { get; private set; }
        public string StageLabel { get; private set; }
        public string ObjectiveHint { get; private set; }
        public bool IsCompleted { get; private set; }
        public float ElapsedTime { get; private set; }

        public int TotalScore { get; private set; }
        public string Rank { get; private set; }
        public int LandingScore { get; private set; }
        public int TakeoffScore { get; private set; }
        public int StabilityScore { get; private set; }
        public int RouteScore { get; private set; }
        public int CherryReward { get; private set; }

        public bool GearRetractedAfterTakeoff { get; private set; }
        public bool GearDeployedForLanding { get; private set; }
        public float CruiseBandRatio { get; private set; }

        private float _cruiseBandGoodTime;
        private float _cruiseBandTotalTime;

        public FlightMissionManager()
        {
            Waypoints = new List<MissionWaypoint>();
            ActiveDefinition = AllMissions[5];
            ActiveKind = FlightMissionKind.FullFlightTest;
            StageLabel = "";
            ObjectiveHint = "";
            Rank = "C";
        }

        public static FlightMissionDefinition GetDefinition(int index)
        {
            if (index < 0) index = 0;
            if (index >= AllMissions.Length) index = AllMissions.Length - 1;
            return AllMissions[index];
        }

        public static FlightMissionDefinition GetDefinition(FlightMissionKind kind)
        {
            return GetDefinition((int)kind);
        }

        public void StartMission(int missionIndex, FlightPhysicsModel physics)
        {
            if (missionIndex < 0) missionIndex = 0;
            if (missionIndex >= AllMissions.Length) missionIndex = AllMissions.Length - 1;
            StartMission((FlightMissionKind)missionIndex, physics);
        }

        public void StartMission(FlightMissionKind kind, FlightPhysicsModel physics)
        {
            ActiveKind = kind;
            ActiveDefinition = GetDefinition(kind);
            Waypoints.Clear();

            ActiveWaypointIndex = 0;
            CheckpointsPassed = 0;
            IsCompleted = false;
            ElapsedTime = 0f;

            TotalScore = 0;
            Rank = "C";
            LandingScore = 0;
            TakeoffScore = 0;
            StabilityScore = 0;
            RouteScore = 0;
            CherryReward = ActiveDefinition.BaseCherryReward;

            GearRetractedAfterTakeoff = false;
            GearDeployedForLanding = false;
            CruiseBandRatio = 1f;
            _cruiseBandGoodTime = 0f;
            _cruiseBandTotalTime = 0f;

            switch (kind)
            {
                case FlightMissionKind.TakeoffTraining:
                    if (physics != null) physics.ResetOnRunway(-165f);
                    Waypoints.Add(new MissionWaypoint(0f, 46f, 340f, 32f, true, "起飞爬升导引环", 0f));
                    break;

                case FlightMissionKind.RouteCheckpoints:
                    if (physics != null) physics.ResetOnRunway(-165f);
                    Waypoints.Add(new MissionWaypoint(0f, 50f, 320f, 28f, false, "航点 1 · 北端离场标", 0f));
                    Waypoints.Add(new MissionWaypoint(220f, 74f, 490f, 28f, false, "航点 2 · 东海湾航标", 52f));
                    Waypoints.Add(new MissionWaypoint(340f, 80f, 60f, 28f, false, "航点 3 · 灯塔岬角", 164f));
                    Waypoints.Add(new MissionWaypoint(170f, 68f, -320f, 28f, false, "航点 4 · 南礁湾航标", 205f));
                    Waypoints.Add(new MissionWaypoint(-120f, 60f, -150f, 28f, false, "航点 5 · 天翔岛凯旋标", 300f));
                    break;

                case FlightMissionKind.AerialSkyRings:
                    if (physics != null) physics.ResetOnRunway(-165f);
                    Waypoints.Add(new MissionWaypoint(0f, 42f, 250f, 16f, true, "空中金环 #1 · 离场爬升", 0f));
                    Waypoints.Add(new MissionWaypoint(80f, 66f, 480f, 16f, true, "空中金环 #2 · 云端仰角", 24f));
                    Waypoints.Add(new MissionWaypoint(245f, 84f, 410f, 16f, true, "空中金环 #3 · 右翼盘旋", 112f));
                    Waypoints.Add(new MissionWaypoint(275f, 70f, 120f, 16f, true, "空中金环 #4 · 海岸高速", 174f));
                    Waypoints.Add(new MissionWaypoint(155f, 56f, -145f, 16f, true, "空中金环 #5 · 弧线滑翔", 208f));
                    Waypoints.Add(new MissionWaypoint(-20f, 46f, -310f, 16f, true, "空中金环 #6 · 凯旋冲刺", 242f));
                    break;

                case FlightMissionKind.ScenicCircuit:
                    if (physics != null) physics.ResetOnRunway(-165f);
                    Waypoints.Add(new MissionWaypoint(0f, 62f, 320f, 26f, true, "航线点 1 · 跑道北巡航", 0f));
                    Waypoints.Add(new MissionWaypoint(-205f, 86f, 520f, 26f, true, "航线点 2 · 西海湾观景", 315f));
                    Waypoints.Add(new MissionWaypoint(-340f, 94f, 150f, 26f, true, "航线点 3 · 翡翠岛海岸", 200f));
                    Waypoints.Add(new MissionWaypoint(-245f, 80f, -250f, 26f, true, "航线点 4 · 日落海峡", 162f));
                    Waypoints.Add(new MissionWaypoint(40f, 70f, -420f, 26f, true, "航线点 5 · 南湾返航门", 118f));
                    Waypoints.Add(new MissionWaypoint(135f, 64f, -40f, 26f, true, "航线点 6 · 机场东通场", 14f));
                    break;

                case FlightMissionKind.SmoothLanding:
                    // Starts airborne on final approach: PosZ = -580, PosY = 62, Speed = 34 m/s, Throttle = 0.45
                    if (physics != null) physics.ResetAirborne(0f, 62f, -580f, 0f, 34f, 0.45f, false);
                    GearRetractedAfterTakeoff = true;
                    Waypoints.Add(new MissionWaypoint(0f, 40f, -395f, 22f, true, "下滑道进近门 #1", 0f));
                    Waypoints.Add(new MissionWaypoint(0f, 18f, -250f, 22f, true, "五边决断门 #2", 0f));
                    break;

                case FlightMissionKind.FullFlightTest:
                    if (physics != null) physics.ResetOnRunway(-165f);
                    Waypoints.Add(new MissionWaypoint(0f, 46f, 290f, 22f, true, "完整航线环 #1 · 起飞离场", 0f));
                    Waypoints.Add(new MissionWaypoint(240f, 74f, 120f, 24f, true, "完整航线环 #2 · 右三边巡航", 145f));
                    Waypoints.Add(new MissionWaypoint(165f, 56f, -540f, 24f, true, "完整航线环 #3 · 四边转弯", 215f));
                    Waypoints.Add(new MissionWaypoint(0f, 32f, -390f, 24f, true, "完整航线环 #4 · 五边下滑进近", 0f));
                    break;
            }

            TotalCheckpoints = Waypoints.Count;
            RefreshStageAndHint(physics);
        }

        /// <summary>Steps mission progression and returns true if a waypoint/ring was passed on this frame.</summary>
        public bool Tick(FlightPhysicsModel physics, float dt)
        {
            if (physics == null || IsCompleted) return false;
            if (dt > 0f) ElapsedTime += dt;

            if (physics.TakeoffAchieved && !physics.OnGround && !physics.GearDown)
                GearRetractedAfterTakeoff = true;
            if ((ActiveKind == FlightMissionKind.SmoothLanding ||
                (ActiveKind == FlightMissionKind.FullFlightTest && CheckpointsPassed >= TotalCheckpoints))
                && physics.GearDown)
                GearDeployedForLanding = true;

            // Track cruise altitude band (35-160 m) for ScenicCircuit (D)
            if (ActiveKind == FlightMissionKind.ScenicCircuit && !physics.OnGround && physics.TakeoffAchieved)
            {
                _cruiseBandTotalTime += dt;
                if (physics.Altitude >= 35f && physics.Altitude <= 160f)
                    _cruiseBandGoodTime += dt;
                CruiseBandRatio = _cruiseBandTotalTime > 0.1f ? (_cruiseBandGoodTime / _cruiseBandTotalTime) : 1f;
            }

            bool passedThisFrame = false;

            // Check active waypoint proximity
            if (ActiveWaypointIndex >= 0 && ActiveWaypointIndex < Waypoints.Count)
            {
                MissionWaypoint wp = Waypoints[ActiveWaypointIndex];
                if (!wp.Passed)
                {
                    float dx = physics.PosX - wp.X;
                    float dy = physics.PosY - wp.Y;
                    float dz = physics.PosZ - wp.Z;
                    float distSq = dx * dx + dy * dy + dz * dz;
                    // Friendly generous hit volume (1.15x visual radius) so fast passes never feel cheated
                    float hitR = wp.Radius * 1.15f;
                    if (distSq <= hitR * hitR)
                    {
                        wp.Passed = true;
                        CheckpointsPassed++;
                        ActiveWaypointIndex++;
                        passedThisFrame = true;
                    }
                }
            }

            // Evaluate mission-specific completion conditions
            bool completedNow = false;
            switch (ActiveKind)
            {
                case FlightMissionKind.TakeoffTraining:
                    // Complete once airborne >= 40m AND landing gear retracted!
                    if (physics.TakeoffAchieved && !physics.OnGround && physics.Altitude >= 40f && !physics.GearDown)
                    {
                        if (Waypoints.Count > 0 && !Waypoints[0].Passed)
                        {
                            Waypoints[0].Passed = true;
                            CheckpointsPassed = Waypoints.Count;
                            ActiveWaypointIndex = Waypoints.Count;
                        }
                        completedNow = true;
                    }
                    break;

                case FlightMissionKind.RouteCheckpoints:
                case FlightMissionKind.AerialSkyRings:
                case FlightMissionKind.ScenicCircuit:
                    if (CheckpointsPassed >= TotalCheckpoints && TotalCheckpoints > 0)
                        completedNow = true;
                    break;

                case FlightMissionKind.SmoothLanding:
                    if (physics.OnGround && FlightPhysicsModel.IsOnRunway(physics.PosX, physics.PosZ) && physics.Airspeed < 4.0f)
                        completedNow = true;
                    break;

                case FlightMissionKind.FullFlightTest:
                    if (CheckpointsPassed >= TotalCheckpoints &&
                        physics.TakeoffAchieved &&
                        physics.OnGround &&
                        FlightPhysicsModel.IsOnRunway(physics.PosX, physics.PosZ) &&
                        physics.Airspeed < 4.0f)
                        completedNow = true;
                    break;
            }

            if (completedNow)
            {
                FinalizeMission(physics);
            }
            else
            {
                RefreshStageAndHint(physics);
            }

            return passedThisFrame;
        }

        private void FinalizeMission(FlightPhysicsModel physics)
        {
            IsCompleted = true;

            TakeoffScore = ClampInt((int)Math.Round(physics.TakeoffAchieved ? Math.Max(65f, physics.TakeoffScore) : 85f), 0, 100);
            StabilityScore = ClampInt((int)Math.Round(physics.StabilityScore), 0, 100);

            float wpRatio = TotalCheckpoints > 0 ? ((float)CheckpointsPassed / (float)TotalCheckpoints) : 1f;
            float routeRaw = wpRatio * 90f + 10f;
            if (ActiveKind == FlightMissionKind.ScenicCircuit)
                routeRaw = wpRatio * 72f + CruiseBandRatio * 28f;
            else if (ActiveKind == FlightMissionKind.FullFlightTest)
                routeRaw = wpRatio * 80f + (GearRetractedAfterTakeoff ? 10f : 0f) + (GearDeployedForLanding ? 10f : 0f);
            else if (ActiveKind == FlightMissionKind.SmoothLanding)
                routeRaw = wpRatio * 75f + (GearDeployedForLanding ? 25f : 0f);
            RouteScore = ClampInt((int)Math.Round(routeRaw), 0, 100);

            bool hasLandingPhase = (ActiveKind == FlightMissionKind.SmoothLanding || ActiveKind == FlightMissionKind.FullFlightTest);
            if (hasLandingPhase)
            {
                float ls = physics.HasTouchedDown ? physics.LandingSmoothnessScore : 82f;
                LandingScore = ClampInt((int)Math.Round(ls), 0, 100);
            }
            else
            {
                // Non-landing aerial missions score cruise/climb smoothness cleanly
                LandingScore = ClampInt((int)Math.Round((StabilityScore + TakeoffScore) * 0.5f), 0, 100);
            }

            float par = ActiveDefinition.ParTimeSeconds;
            float timeRatio = ElapsedTime <= par ? 1.0f : Math.Max(0.45f, 1.0f - (ElapsedTime - par) / (par * 1.4f));
            int timeBonus = ClampInt((int)Math.Round(timeRatio * 100f), 40, 100);

            int total;
            if (hasLandingPhase)
            {
                total = (int)Math.Round(
                    TakeoffScore * 2.0f +
                    RouteScore * 2.5f +
                    StabilityScore * 2.0f +
                    LandingScore * 2.5f +
                    timeBonus * 1.0f);
            }
            else
            {
                total = (int)Math.Round(
                    TakeoffScore * 2.5f +
                    RouteScore * 3.5f +
                    StabilityScore * 2.5f +
                    timeBonus * 1.5f);
            }

            TotalScore = ClampInt(total, 100, 1000);
            if (TotalScore >= 880) Rank = "S";
            else if (TotalScore >= 740) Rank = "A";
            else if (TotalScore >= 580) Rank = "B";
            else Rank = "C";

            int rankBonus = Rank == "S" ? 45 : (Rank == "A" ? 25 : (Rank == "B" ? 12 : 0));
            CherryReward = ActiveDefinition.BaseCherryReward + rankBonus;

            StageLabel = "任务圆满完成！";
            ObjectiveHint = string.Format("综合评级 {0} · 总分 {1} / 1000", Rank, TotalScore);
        }

        private void RefreshStageAndHint(FlightPhysicsModel physics)
        {
            if (physics == null) return;

            switch (ActiveKind)
            {
                case FlightMissionKind.TakeoffTraining:
                    if (physics.OnGround)
                    {
                        StageLabel = "阶段 1/3 · 跑道加速起飞";
                        ObjectiveHint = physics.Airspeed < 24f
                            ? "按住 W 推满油门沿跑道滑跑加速（目标 > 95 km/h）"
                            : "速度达标！按 ↓ 拉起机头平滑离地！";
                    }
                    else if (physics.Altitude < 40f)
                    {
                        StageLabel = "阶段 2/3 · 爬升至 40 米";
                        ObjectiveHint = string.Format("保持正仰角稳步爬升至 40 m（当前 {0:F0} m）", physics.Altitude);
                    }
                    else
                    {
                        StageLabel = "阶段 3/3 · 收起起落架";
                        ObjectiveHint = "高度已达标！按 G 键收起起落架即可完成起飞训练！";
                    }
                    break;

                case FlightMissionKind.RouteCheckpoints:
                    if (physics.OnGround && !physics.TakeoffAchieved)
                    {
                        StageLabel = "起飞离场";
                        ObjectiveHint = "按 W 推油门起飞，依次通过环岛 5 个航线检查点！";
                    }
                    else
                    {
                        MissionWaypoint wp = GetActiveWaypoint();
                        StageLabel = string.Format("航线检查点 ({0}/{1})", CheckpointsPassed, TotalCheckpoints);
                        ObjectiveHint = wp != null ? ("前往：" + wp.Label) : "全部检查点已通过！";
                    }
                    break;

                case FlightMissionKind.AerialSkyRings:
                    if (physics.OnGround && !physics.TakeoffAchieved)
                    {
                        StageLabel = "起飞挑战空中金环";
                        ObjectiveHint = "按 W 加速并按 ↓ 拉升起飞，穿越 6 个金色高空环！";
                    }
                    else
                    {
                        MissionWaypoint wp = GetActiveWaypoint();
                        StageLabel = string.Format("空中穿环 ({0}/{1})", CheckpointsPassed, TotalCheckpoints);
                        ObjectiveHint = wp != null ? ("对准穿环：" + wp.Label) : "全部金环已穿越！";
                    }
                    break;

                case FlightMissionKind.ScenicCircuit:
                    if (physics.OnGround && !physics.TakeoffAchieved)
                    {
                        StageLabel = "起飞进入巡航航线";
                        ObjectiveHint = "起飞后保持 35–160 m 巡航高度带，依次飞过 6 个海湾航标！";
                    }
                    else
                    {
                        MissionWaypoint wp = GetActiveWaypoint();
                        bool inBand = physics.Altitude >= 35f && physics.Altitude <= 160f;
                        StageLabel = string.Format("指定航线 ({0}/{1}) · {2}", CheckpointsPassed, TotalCheckpoints, inBand ? "高度达标" : "调整至 35-160m");
                        ObjectiveHint = wp != null ? ("航线目标：" + wp.Label) : "航线已完成！";
                    }
                    break;

                case FlightMissionKind.SmoothLanding:
                    if (!physics.OnGround)
                    {
                        if (!physics.GearDown)
                        {
                            StageLabel = "五边进近 · 请放下起落架";
                            ObjectiveHint = "先按 G 放下起落架！按 S 收小油门穿过下滑道门对准跑道！";
                        }
                        else if (ActiveWaypointIndex < Waypoints.Count)
                        {
                            StageLabel = string.Format("五边进近 ({0}/{1})", CheckpointsPassed, TotalCheckpoints);
                            ObjectiveHint = "穿过下滑道门，接地前轻按 ↓ 拉平机头轻柔触地！";
                        }
                        else
                        {
                            StageLabel = "拉平触地";
                            ObjectiveHint = "保持机翼水平轻柔接地，接地后按住 Space 刹车！";
                        }
                    }
                    else
                    {
                        StageLabel = "跑道刹车停稳";
                        ObjectiveHint = FlightPhysicsModel.IsOnRunway(physics.PosX, physics.PosZ)
                            ? "已触地！收油门 (S) 并按住 Space 刹车减速至完全停稳！"
                            : "请将飞机滑回中央主跑道并按 Space 刹车停稳！";
                    }
                    break;

                case FlightMissionKind.FullFlightTest:
                    if (physics.OnGround && !physics.TakeoffAchieved)
                    {
                        StageLabel = "阶段 1/4 · 跑道起飞";
                        ObjectiveHint = "按 W 推油门滑跑，速度 > 95 km/h 时按 ↓ 拉起离地！";
                    }
                    else if (CheckpointsPassed < TotalCheckpoints)
                    {
                        MissionWaypoint wp = GetActiveWaypoint();
                        if (!GearRetractedAfterTakeoff && physics.GearDown && physics.Altitude > 12f)
                        {
                            StageLabel = string.Format("阶段 2/4 · 收起起落架并穿环 ({0}/{1})", CheckpointsPassed, TotalCheckpoints);
                            ObjectiveHint = "按 G 收起起落架减少阻力，并飞向 " + (wp != null ? wp.Label : "下一航环");
                        }
                        else
                        {
                            StageLabel = string.Format("阶段 2/4 · 绕场穿环 ({0}/{1})", CheckpointsPassed, TotalCheckpoints);
                            ObjectiveHint = wp != null ? ("飞向：" + wp.Label) : "准备对准跑道着陆！";
                        }
                    }
                    else if (!physics.OnGround)
                    {
                        if (!physics.GearDown)
                        {
                            StageLabel = "阶段 3/4 · 放下起落架准备着陆";
                            ObjectiveHint = "航线穿环完成！按 G 放下起落架，收油门对准主跑道进近！";
                        }
                        else
                        {
                            StageLabel = "阶段 4/4 · 平稳着陆";
                            ObjectiveHint = "对准中央主跑道轻柔拉平接地，落地后按 Space 刹车停稳！";
                        }
                    }
                    else
                    {
                        StageLabel = "阶段 4/4 · 刹车停稳";
                        ObjectiveHint = FlightPhysicsModel.IsOnRunway(physics.PosX, physics.PosZ)
                            ? "成功接地！收油门 (S) 并按住 Space 刹车停稳完成全部任务！"
                            : "滑回中央主跑道并按住 Space 刹车停稳！";
                    }
                    break;
            }
        }

        public MissionWaypoint GetActiveWaypoint()
        {
            if (ActiveWaypointIndex >= 0 && ActiveWaypointIndex < Waypoints.Count)
                return Waypoints[ActiveWaypointIndex];
            return null;
        }

        /// <summary>Gets current navigation target coordinates (active waypoint, or runway touchdown zone when landing).</summary>
        public bool TryGetNavigationTarget(out float tx, out float ty, out float tz, out string label)
        {
            MissionWaypoint wp = GetActiveWaypoint();
            if (wp != null)
            {
                tx = wp.X;
                ty = wp.Y;
                tz = wp.Z;
                label = wp.Label;
                return true;
            }
            if (ActiveKind == FlightMissionKind.SmoothLanding || ActiveKind == FlightMissionKind.FullFlightTest)
            {
                tx = 0f;
                ty = 2f;
                tz = -60f;
                label = "天翔主跑道着陆区";
                return true;
            }
            tx = 0f; ty = 45f; tz = 0f; label = "";
            return false;
        }

        public float DistanceToActiveTarget(FlightPhysicsModel physics)
        {
            if (physics == null) return 0f;
            float tx, ty, tz;
            string lbl;
            if (!TryGetNavigationTarget(out tx, out ty, out tz, out lbl)) return 0f;
            float dx = tx - physics.PosX;
            float dy = ty - physics.PosY;
            float dz = tz - physics.PosZ;
            return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        /// <summary>Returns relative horizontal bearing in [-180, +180] degrees from aircraft heading to target (+ right, - left).</summary>
        public float RelativeBearingDeg(FlightPhysicsModel physics)
        {
            if (physics == null) return 0f;
            float tx, ty, tz;
            string lbl;
            if (!TryGetNavigationTarget(out tx, out ty, out tz, out lbl)) return 0f;
            float dx = tx - physics.PosX;
            float dz = tz - physics.PosZ;
            if (dx * dx + dz * dz < 1f) return 0f;
            float targetHeading = (float)(Math.Atan2(dx, dz) * (180.0 / Math.PI));
            targetHeading = FlightPhysicsModel.NormalizeAngle360(targetHeading);
            float rel = targetHeading - physics.HeadingDeg;
            while (rel > 180f) rel -= 360f;
            while (rel < -180f) rel += 360f;
            return rel;
        }

        private static int ClampInt(int v, int lo, int hi)
        {
            return v < lo ? lo : (v > hi ? hi : v);
        }
    }
}
