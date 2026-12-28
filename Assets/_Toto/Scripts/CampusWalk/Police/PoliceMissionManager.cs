// Toto 快跑 V2.4 - Pure C# 5 PoliceMissionManager: all 6 fictional Police Patrol & Arrest training missions A..F (zero UnityEngine dependency).
using System;
using System.Collections.Generic;

namespace Toto.Sim
{
    /// <summary>All 6 required Police Tactical Patrol & Arrest drill missions (A..F).</summary>
    public enum PoliceMissionKind
    {
        CampusPatrol = 0,            // A: police_patrol
        StolenItemInvestigation = 1, // B: police_investigate
        IdentifySuspect = 2,         // C: police_identify
        ChaseSuspect = 3,            // D: police_chase
        TacticalArrest = 4,          // E: police_arrest
        FullPoliceDrill = 5,         // F: police_full
    }

    public enum PoliceMissionStage
    {
        Patrolling = 0,
        Investigating = 1,
        Identifying = 2,
        Chasing = 3,
        Arresting = 4,
        ReturnToHQ = 5,
        Completed = 6,
        Failed = 7,
    }

    public sealed class PoliceMissionDescriptor
    {
        public PoliceMissionKind Kind;
        public string MissionId;
        public string ShortCode;
        public string Title;
        public string Subtitle;
        public string Briefing;
        public float ParTimeSeconds;
        public int BaseCherryReward;
    }

    /// <summary>Pure C# 5 state machine, scoring, stamina/HP & mission progression for Police Patrol & Arrest.</summary>
    public sealed class PoliceMissionManager
    {
        public const float MaxStamina = 100f;
        public const float MaxTacticalHp = 100f;
        public const float SprintStaminaDrainPerSec = 22f;
        public const float StaminaRegenPerSec = 17f;
        public const float HpRegenDelaySec = 5.0f;
        public const float HpRegenPerSec = 4.5f;

        public static readonly PoliceMissionDescriptor[] AllMissions = new PoliceMissionDescriptor[]
        {
            new PoliceMissionDescriptor
            {
                Kind = PoliceMissionKind.CampusPatrol,
                MissionId = "police_patrol",
                ShortCode = "A",
                Title = "校园巡逻",
                Subtitle = "任务 A · 顺序巡查 4 处演练哨点并返回警务中心",
                Briefing = "原创游戏化警务特训演练：沿演练场大道依次打卡 4 个治安巡逻哨点，最后返回警务训练中心报到。",
                ParTimeSeconds = 55f,
                BaseCherryReward = 45,
            },
            new PoliceMissionDescriptor
            {
                Kind = PoliceMissionKind.StolenItemInvestigation,
                MissionId = "police_investigate",
                ShortCode = "B",
                Title = "失窃物品调查",
                Subtitle = "任务 B · 勘察 3 条发光物证线索并找回演练手提箱",
                Briefing = "原创游戏化警务特训演练（虚构剧情）：根据演练场现场留下的 3 条线索逐一勘察，找回遗失的特训资料手提箱。",
                ParTimeSeconds = 60f,
                BaseCherryReward = 55,
            },
            new PoliceMissionDescriptor
            {
                Kind = PoliceMissionKind.IdentifySuspect,
                MissionId = "police_identify",
                ShortCode = "C",
                Title = "寻找任务目标",
                Subtitle = "任务 C · 收集线索甄别虚构演练目标（严禁误抓市民）",
                Briefing = "原创游戏化警务特训演练（虚构演练目标 NPC）：在 3 位普通市民中通过物证线索锁定真正的蒙面演练目标并实施逮捕，保持零误抓！",
                ParTimeSeconds = 75f,
                BaseCherryReward = 70,
            },
            new PoliceMissionDescriptor
            {
                Kind = PoliceMissionKind.ChaseSuspect,
                MissionId = "police_chase",
                ShortCode = "D",
                Title = "追踪虚构罪犯",
                Subtitle = "任务 D · 高速冲刺与战术压制追缉逃窜演练目标",
                Briefing = "原创游戏化警务特训演练（虚构演练目标 NPC）：目标正在演练场高速逃窜！按 Shift 冲刺追击，使用 [J/左键] 战术压制发射使其举手投降后按 [F] 逮捕。",
                ParTimeSeconds = 70f,
                BaseCherryReward = 75,
            },
            new PoliceMissionDescriptor
            {
                Kind = PoliceMissionKind.TacticalArrest,
                MissionId = "police_arrest",
                ShortCode = "E",
                Title = "战术逮捕任务",
                Subtitle = "任务 E · 迎战武装演练首领，躲避弹幕并压制缉拿",
                Briefing = "原创游戏化警务特训演练（虚构武装演练目标）：对手持有卡通演练发射器！灵活走位闪避橘色能量弹，连续战术命中耗尽其压制值后按 [F] 戴上手铐！",
                ParTimeSeconds = 85f,
                BaseCherryReward = 90,
            },
            new PoliceMissionDescriptor
            {
                Kind = PoliceMissionKind.FullPoliceDrill,
                MissionId = "police_full",
                ShortCode = "F",
                Title = "完整警务特训",
                Subtitle = "任务 F · 巡逻 → 取证 → 甄别 → 追缉压制 → 逮捕 → 凯旋报到",
                Briefing = "原创游戏化警务全流程特训（虚构演练目标 NPC）：依次完成 2 点巡逻、收集 2 条线索、甄别武装演练目标、压制并按 [F] 逮捕，最后返回警务训练中心报到！",
                ParTimeSeconds = 115f,
                BaseCherryReward = 110,
            },
        };

        public PoliceMissionKind ActiveKind { get; private set; }
        public PoliceMissionDescriptor Descriptor { get; private set; }
        public PoliceMissionStage Stage { get; private set; }
        public PatrolRouteData ActivePatrol { get; private set; }
        public MissionEvidenceSystem Evidence { get; private set; }
        public List<NpcProfile> SuspectProfiles { get; private set; }
        public List<NpcProfile> CivilianProfiles { get; private set; }

        public float HqX { get { return PatrolRouteData.HqX; } }
        public float HqZ { get { return PatrolRouteData.HqZ; } }
        public float HqRadius { get { return PatrolRouteData.HqRadius; } }

        public float PlayerStamina { get; private set; }
        public float PlayerTacticalHp { get; private set; }
        public int FalseArrestAttempts { get; private set; }
        public int SuccessfulArrests { get; private set; }
        public int RequiredArrests { get; private set; }
        public int BlasterShotsFired { get; private set; }
        public int BlasterHitsLanded { get; private set; }
        public float ElapsedTime { get; private set; }
        public string FailureReason { get; private set; }

        // Final Settlement Metrics
        public int Score { get; private set; }
        public string Rank { get; private set; }
        public int CherryReward { get; private set; }
        public string TitleEarned { get; private set; }

        // Score Breakdown for Settlement HUD
        public int IdentificationScore { get; private set; }
        public int EvidenceScore { get; private set; }
        public int ZeroFalseArrestBonus { get; private set; }
        public int SpeedBonus { get; private set; }
        public int ArrestBonus { get; private set; }

        public string OriginMapId { get; private set; }

        private float _timeSinceDamaged;

        public bool IsPoliceCampusOrigin
        {
            get { return !string.IsNullOrEmpty(OriginMapId) && OriginMapId.StartsWith("GuangdongPoliceCollege"); }
        }

        public bool IsActive
        {
            get { return Stage != PoliceMissionStage.Completed && Stage != PoliceMissionStage.Failed; }
        }

        public bool IsFinished
        {
            get { return Stage == PoliceMissionStage.Completed || Stage == PoliceMissionStage.Failed; }
        }

        public bool ZeroFalseArrests
        {
            get { return FalseArrestAttempts == 0; }
        }

        public PoliceMissionManager()
        {
            Evidence = new MissionEvidenceSystem();
            SuspectProfiles = new List<NpcProfile>();
            CivilianProfiles = new List<NpcProfile>();
            OriginMapId = "GuangdongPoliceCollege_Jiahe";
            Rank = "C";
            TitleEarned = "见习特训警官";
            FailureReason = "";
            StartMission(PoliceMissionKind.FullPoliceDrill, OriginMapId);
        }

        public static PoliceMissionDescriptor GetDescriptor(PoliceMissionKind kind)
        {
            int idx = (int)kind;
            if (idx < 0 || idx >= AllMissions.Length) idx = 0;
            return AllMissions[idx];
        }

        public static PoliceMissionDescriptor GetDescriptor(int index)
        {
            if (index < 0) index = 0;
            if (index >= AllMissions.Length) index = AllMissions.Length - 1;
            return AllMissions[index];
        }

        public void StartMission(int missionIndex, string originMapId)
        {
            if (missionIndex < 0) missionIndex = 0;
            if (missionIndex >= AllMissions.Length) missionIndex = AllMissions.Length - 1;
            StartMission((PoliceMissionKind)missionIndex, originMapId);
        }

        public void StartMission(PoliceMissionKind kind, string originMapId)
        {
            ActiveKind = kind;
            Descriptor = GetDescriptor(kind);
            if (!string.IsNullOrEmpty(originMapId)) OriginMapId = originMapId;

            PlayerStamina = MaxStamina;
            PlayerTacticalHp = MaxTacticalHp;
            FalseArrestAttempts = 0;
            SuccessfulArrests = 0;
            RequiredArrests = 0;
            BlasterShotsFired = 0;
            BlasterHitsLanded = 0;
            ElapsedTime = 0f;
            _timeSinceDamaged = HpRegenDelaySec;
            FailureReason = "";

            Score = 0;
            Rank = "C";
            CherryReward = 0;
            TitleEarned = "见习特训警官";
            IdentificationScore = 0;
            EvidenceScore = 0;
            ZeroFalseArrestBonus = 0;
            SpeedBonus = 0;
            ArrestBonus = 0;

            List<PatrolRouteData> routes = PatrolRouteData.BuildTrainingPrecinctRoutes();
            CivilianProfiles = PatrolRouteData.BuildInnocentCivilians();
            SuspectProfiles = new List<NpcProfile>();

            switch (kind)
            {
                case PoliceMissionKind.CampusPatrol:
                    ActivePatrol = routes[0];
                    ActivePatrol.ResetVisits();
                    Evidence.Reset(new List<EvidenceClue>(), 0, true);
                    RequiredArrests = 0;
                    Stage = PoliceMissionStage.Patrolling;
                    break;

                case PoliceMissionKind.StolenItemInvestigation:
                    ActivePatrol = new PatrolRouteData("none", "", false);
                    Evidence.Reset(BuildInvestigationClues(), 3, true);
                    RequiredArrests = 0;
                    Stage = PoliceMissionStage.Investigating;
                    break;

                case PoliceMissionKind.IdentifySuspect:
                    ActivePatrol = new PatrolRouteData("none", "", false);
                    Evidence.Reset(BuildIdentifyClues(), 2, false);
                    SuspectProfiles.Add(BuildPhantomSuspect(false, 100f, 6.8f, 0, -2f, 26f));
                    RequiredArrests = 1;
                    Stage = PoliceMissionStage.Investigating;
                    break;

                case PoliceMissionKind.ChaseSuspect:
                    ActivePatrol = new PatrolRouteData("none", "", false);
                    Evidence.Reset(new List<EvidenceClue>(), 0, true);
                    SuspectProfiles.Add(BuildRunnerSuspect(false, 100f, 8.6f, 2, 0f, -12f));
                    RequiredArrests = 1;
                    Stage = PoliceMissionStage.Chasing;
                    break;

                case PoliceMissionKind.TacticalArrest:
                    ActivePatrol = new PatrolRouteData("none", "", false);
                    Evidence.Reset(new List<EvidenceClue>(), 0, true);
                    SuspectProfiles.Add(BuildArmedBossSuspect(150f, 7.6f, 3, 0f, 12f));
                    RequiredArrests = 1;
                    Stage = PoliceMissionStage.Chasing;
                    break;

                case PoliceMissionKind.FullPoliceDrill:
                default:
                    ActivePatrol = routes[1]; // 2 patrol checkpoints
                    ActivePatrol.ResetVisits();
                    Evidence.Reset(BuildFullDrillClues(), 2, false);
                    SuspectProfiles.Add(BuildArmedBossSuspect(125f, 7.8f, 1, 28f, 38f));
                    RequiredArrests = 1;
                    Stage = PoliceMissionStage.Patrolling;
                    break;
            }
        }

        /// <summary>Steps mission timer, stamina/HP regeneration, patrol checkpoint visits, and HQ arrival.</summary>
        public bool Tick(float dt, float playerX, float playerZ, bool sprinting, bool moving, out PatrolWaypoint justVisitedWaypoint)
        {
            justVisitedWaypoint = null;
            if (!IsActive || dt <= 0f) return false;

            ElapsedTime += dt;

            // Stamina drain while actively sprinting, smooth regen otherwise
            if (sprinting && moving)
            {
                PlayerStamina -= SprintStaminaDrainPerSec * dt;
                if (PlayerStamina < 0f) PlayerStamina = 0f;
            }
            else
            {
                PlayerStamina += StaminaRegenPerSec * dt;
                if (PlayerStamina > MaxStamina) PlayerStamina = MaxStamina;
            }

            // Gentle out-of-combat Tactical Shield recovery
            _timeSinceDamaged += dt;
            if (_timeSinceDamaged >= HpRegenDelaySec && PlayerTacticalHp < MaxTacticalHp)
            {
                PlayerTacticalHp += HpRegenPerSec * dt;
                if (PlayerTacticalHp > MaxTacticalHp) PlayerTacticalHp = MaxTacticalHp;
            }

            bool stageChanged = false;

            if (Stage == PoliceMissionStage.Patrolling && ActivePatrol != null)
            {
                if (ActivePatrol.VisitNear(playerX, playerZ, out justVisitedWaypoint))
                {
                    if (ActivePatrol.IsComplete)
                    {
                        if (ActiveKind == PoliceMissionKind.CampusPatrol)
                        {
                            Stage = PoliceMissionStage.ReturnToHQ;
                            stageChanged = true;
                        }
                        else if (ActiveKind == PoliceMissionKind.FullPoliceDrill)
                        {
                            Stage = PoliceMissionStage.Investigating;
                            stageChanged = true;
                        }
                    }
                }
            }
            else if (Stage == PoliceMissionStage.ReturnToHQ)
            {
                // Auto-complete smoothly upon walking right onto the HQ arrival pad (<= 5.5 m)
                float distHq = PatrolRouteData.Distance2D(playerX, playerZ, HqX, HqZ);
                if (distHq <= 5.5f)
                {
                    CompleteMission();
                    stageChanged = true;
                }
            }

            return stageChanged;
        }

        public bool OnEvidenceCollected(EvidenceClue clue)
        {
            if (!IsActive || clue == null) return false;

            if (ActiveKind == PoliceMissionKind.StolenItemInvestigation)
            {
                if (Evidence.AllCollected)
                {
                    CompleteMission();
                    return true;
                }
                return false;
            }

            if (Evidence.IsSuspectIdentified && (Stage == PoliceMissionStage.Investigating || Stage == PoliceMissionStage.Identifying))
            {
                Stage = PoliceMissionStage.Chasing;
                return true;
            }

            return false;
        }

        public void OnSuspectIdentified()
        {
            if (!IsActive) return;
            if (!Evidence.IsSuspectIdentified)
                Evidence.MarkSuspectIdentifiedByVisualScan("目视锁定虚构演练目标");
            if (Stage == PoliceMissionStage.Investigating || Stage == PoliceMissionStage.Identifying)
                Stage = PoliceMissionStage.Chasing;
        }

        public void OnSuspectSurrendered()
        {
            if (!IsActive) return;
            if (Stage == PoliceMissionStage.Chasing || Stage == PoliceMissionStage.Identifying)
                Stage = PoliceMissionStage.Arresting;
        }

        public void RecordBlasterShot(bool hitTarget)
        {
            BlasterShotsFired++;
            if (hitTarget) BlasterHitsLanded++;
        }

        public void RecordFalseArrest()
        {
            if (!IsActive) return;
            FalseArrestAttempts++;
        }

        public bool RecordSuccessfulArrest()
        {
            if (!IsActive) return false;
            SuccessfulArrests++;
            if (SuccessfulArrests >= RequiredArrests)
            {
                if (ActiveKind == PoliceMissionKind.FullPoliceDrill)
                {
                    Stage = PoliceMissionStage.ReturnToHQ;
                }
                else
                {
                    CompleteMission();
                }
                return true;
            }
            return false;
        }

        public bool TryCompleteAtHQ(float playerX, float playerZ)
        {
            if (Stage != PoliceMissionStage.ReturnToHQ) return false;
            float dist = PatrolRouteData.Distance2D(playerX, playerZ, HqX, HqZ);
            if (dist <= HqRadius + 1.5f)
            {
                CompleteMission();
                return true;
            }
            return false;
        }

        public void ApplyPlayerDamage(float damage)
        {
            if (!IsActive || damage <= 0f) return;
            _timeSinceDamaged = 0f;
            PlayerTacticalHp -= damage;
            if (PlayerTacticalHp <= 0f)
            {
                PlayerTacticalHp = 0f;
                FailMission("战术护盾耗尽！演练暂时中止，可点击再战一次重新部署。");
            }
        }

        public void CompleteMission()
        {
            if (IsFinished) return;
            Stage = PoliceMissionStage.Completed;
            ComputeFinalScore(true);
        }

        public void FailMission(string reason)
        {
            if (IsFinished) return;
            Stage = PoliceMissionStage.Failed;
            FailureReason = string.IsNullOrEmpty(reason) ? "警务特训未完成" : reason;
            ComputeFinalScore(false);
        }

        public int ComputeFinalScore(bool succeeded)
        {
            // 1. Identification Accuracy (0..200)
            int idBase = succeeded ? 200 : (Evidence.IsSuspectIdentified ? 110 : 40);
            IdentificationScore = Math.Max(0, idBase - FalseArrestAttempts * 75);

            // 2. Evidence & Patrol Completion (0..200)
            float patrolFrac = (ActivePatrol != null && ActivePatrol.TotalCount > 0)
                ? (float)ActivePatrol.VisitedCount / (float)ActivePatrol.TotalCount
                : 1f;
            float evFrac = (Evidence != null && Evidence.TotalCount > 0)
                ? (float)Evidence.CollectedCount / (float)Evidence.TotalCount
                : 1f;
            EvidenceScore = (int)Math.Round(((patrolFrac + evFrac) * 0.5f) * 200f);

            // 3. Zero False Arrests Bonus (0 or 150)
            ZeroFalseArrestBonus = (succeeded && FalseArrestAttempts == 0) ? 150 : 0;

            // 4. Arrest / Completion Bonus (0..350)
            if (RequiredArrests > 0)
            {
                float arrestFrac = Math.Min(1f, (float)SuccessfulArrests / (float)RequiredArrests);
                ArrestBonus = (int)Math.Round(arrestFrac * 350f);
            }
            else
            {
                ArrestBonus = succeeded ? 350 : (int)Math.Round(((patrolFrac + evFrac) * 0.5f) * 180f);
            }

            // 5. Speed & Tactical Shield Integrity Bonus (0..100)
            float par = Descriptor != null && Descriptor.ParTimeSeconds > 10f ? Descriptor.ParTimeSeconds : 60f;
            float timeRatio = ElapsedTime <= par ? 1f : Math.Max(0.20f, 1f - (ElapsedTime - par) / (par * 1.4f));
            float hpRatio = Math.Max(0f, Math.Min(1f, PlayerTacticalHp / MaxTacticalHp));
            SpeedBonus = succeeded ? (int)Math.Round((timeRatio * 65f) + (hpRatio * 35f)) : 0;

            int total = IdentificationScore + EvidenceScore + ZeroFalseArrestBonus + ArrestBonus + SpeedBonus;
            if (!succeeded && total > 320) total = 320;
            if (total < 0) total = 0;
            if (total > 1000) total = 1000;
            Score = total;

            if (!succeeded)
            {
                Rank = "C";
                TitleEarned = "见习特训警官";
                CherryReward = 15;
                return Score;
            }

            int baseRew = Descriptor != null ? Descriptor.BaseCherryReward : 60;
            if (Score >= 880)
            {
                Rank = "S";
                TitleEarned = "王牌神探警官";
                CherryReward = baseRew + 50 + (ZeroFalseArrests ? 20 : 0);
            }
            else if (Score >= 720)
            {
                Rank = "A";
                TitleEarned = "铁血追缉警官";
                CherryReward = baseRew + 30 + (ZeroFalseArrests ? 15 : 0);
            }
            else if (Score >= 540)
            {
                Rank = "B";
                TitleEarned = "校园巡逻先锋";
                CherryReward = baseRew + 15;
            }
            else
            {
                Rank = "C";
                TitleEarned = "见习特训警官";
                CherryReward = baseRew;
            }

            return Score;
        }

        public string GetStageDisplayName()
        {
            switch (Stage)
            {
                case PoliceMissionStage.Patrolling: return "巡逻执勤";
                case PoliceMissionStage.Investigating: return "勘察取证";
                case PoliceMissionStage.Identifying: return "目标甄别";
                case PoliceMissionStage.Chasing: return "战术追缉";
                case PoliceMissionStage.Arresting: return "实施逮捕";
                case PoliceMissionStage.ReturnToHQ: return "返回报到";
                case PoliceMissionStage.Completed: return "演练完成";
                case PoliceMissionStage.Failed: return "演练中止";
                default: return "警务特训";
            }
        }

        public string GetObjectiveText()
        {
            switch (Stage)
            {
                case PoliceMissionStage.Patrolling:
                    {
                        PatrolWaypoint wp = ActivePatrol != null ? ActivePatrol.SampleNextWaypoint() : null;
                        int vis = ActivePatrol != null ? ActivePatrol.VisitedCount : 0;
                        int tot = ActivePatrol != null ? ActivePatrol.TotalCount : 0;
                        string nextName = wp != null ? wp.Label : "巡逻点";
                        return string.Format("巡逻进度 {0}/{1}：前往【{2}】", vis, tot, nextName);
                    }
                case PoliceMissionStage.Investigating:
                    if (ActiveKind == PoliceMissionKind.StolenItemInvestigation)
                        return string.Format("勘察物证 {0}/{1}：按 [F] 调查发光线索并找回演练手提箱", Evidence.CollectedCount, Evidence.TotalCount);
                    return string.Format("收集线索 {0}/{1}：按 [F] 调查现场线索确认演练目标身份", Evidence.CollectedCount, Math.Max(1, Evidence.RequiredCluesToIdentify));
                case PoliceMissionStage.Identifying:
                    return "已锁定线索特征：甄别蒙面虚构演练目标（切勿误抓普通市民！）";
                case PoliceMissionStage.Chasing:
                    return "追缉虚构演练目标！按 [J / 左键] 战术压制发射耗尽其压制值";
                case PoliceMissionStage.Arresting:
                    return "目标已举手投降！靠近并按 [F] 实施战术逮捕与佩戴手铐";
                case PoliceMissionStage.ReturnToHQ:
                    return "任务目标已达成！返回南侧【警务训练中心 HQ】报到";
                case PoliceMissionStage.Completed:
                    return "★ 原创警务特训演练圆满完成！";
                case PoliceMissionStage.Failed:
                    return FailureReason;
                default:
                    return "执行警务特训演练";
            }
        }

        public string GetFlavorNotice()
        {
            if (IsPoliceCampusOrigin)
                return "警官学院原创游戏化警务特训演练（虚构演练目标 NPC）";
            return "原创游戏化警务特训剧情演练（纯虚构演练目标，非真实校园事件）";
        }

        private static List<EvidenceClue> BuildInvestigationClues()
        {
            var clues = new List<EvidenceClue>(4);
            clues.Add(new EvidenceClue("inv_1", "遗落的演练胸牌", "在西侧广场发现演练人员遗落的蓝色战术证章，指向中央大道方向。", -22f, -4f, 4.0f, false, false));
            clues.Add(new EvidenceClue("inv_2", "彩色粉笔足迹标记", "中央星徽广场留有醒目的演练荧光鞋印，延伸向东区实训馆旁。", 4f, 8f, 4.0f, false, false));
            clues.Add(new EvidenceClue("inv_3", "加密演练纸条", "纸条标注：特训手提箱已藏于北区战术广场北端标志点附近。", 34f, 4f, 4.0f, false, false));
            clues.Add(new EvidenceClue("inv_briefcase", "失窃的特训资料手提箱", "成功找回全部演练档案手提箱，封条完好无损！", 0f, 40f, 4.2f, true, true));
            return clues;
        }

        private static List<EvidenceClue> BuildIdentifyClues()
        {
            var clues = new List<EvidenceClue>(3);
            clues.Add(new EvidenceClue("id_1", "蒙面帽纤维线索", "演练目标头戴深色针织蒙面帽与眼罩，与普通市民装束截然不同。", -14f, -12f, 4.0f, false, false));
            clues.Add(new EvidenceClue("id_2", "绯红战术袖标", "目击记录：目标身穿绯红黑色特训服，正于北区大道附近徘徊。", 14f, 4f, 4.0f, false, false));
            clues.Add(new EvidenceClue("id_3", "演练目标电子画像", "指挥中心比对完成：锁定代号【绯影演练员】为唯一合法逮捕目标！", 0f, 14f, 4.0f, true, false));
            return clues;
        }

        private static List<EvidenceClue> BuildFullDrillClues()
        {
            var clues = new List<EvidenceClue>(2);
            clues.Add(new EvidenceClue("full_1", "演练信号发射器", "截获虚构演练目标无线电信号，目标位于东北环道一带。", -12f, 10f, 4.0f, false, false));
            clues.Add(new EvidenceClue("full_2", "目标武装演练档案", "确认【紫金幻影演练员】携带卡通能量发射器，请压制后再实施逮捕！", 12f, 22f, 4.0f, true, false));
            return clues;
        }

        private static NpcProfile BuildPhantomSuspect(bool armed, float maxResolve, float escapeSpeed, int variant, float spawnX, float spawnZ)
        {
            var p = new NpcProfile();
            p.NpcId = "suspect_phantom";
            p.DisplayName = "绯影演练员（虚构目标）";
            p.IsTargetSuspect = true;
            p.IsArmed = armed;
            p.PatrolSpeed = 2.8f;
            p.EscapeSpeed = escapeSpeed;
            p.MaxResolve = maxResolve;
            p.CostumeVariant = variant;
            p.ClueDescription = "头戴蒙面帽、身着绯红黑装的原创虚构演练目标。";
            p.SpawnX = spawnX;
            p.SpawnZ = spawnZ;
            p.RoutePoints.Add(new PatrolPoint2D(0f, 38f));
            p.RoutePoints.Add(new PatrolPoint2D(40f, 38f));
            p.RoutePoints.Add(new PatrolPoint2D(40f, 0f));
            p.RoutePoints.Add(new PatrolPoint2D(40f, -38f));
            p.RoutePoints.Add(new PatrolPoint2D(-40f, -38f));
            p.RoutePoints.Add(new PatrolPoint2D(-40f, 0f));
            p.RoutePoints.Add(new PatrolPoint2D(-40f, 38f));
            return p;
        }

        private static NpcProfile BuildRunnerSuspect(bool armed, float maxResolve, float escapeSpeed, int variant, float spawnX, float spawnZ)
        {
            var p = new NpcProfile();
            p.NpcId = "suspect_dasher";
            p.DisplayName = "疾风演练员（虚构目标）";
            p.IsTargetSuspect = true;
            p.IsArmed = armed;
            p.PatrolSpeed = 3.2f;
            p.EscapeSpeed = escapeSpeed;
            p.MaxResolve = maxResolve;
            p.CostumeVariant = variant;
            p.ClueDescription = "高速奔跑的蔚蓝金纹虚构逃窜演练目标。";
            p.SpawnX = spawnX;
            p.SpawnZ = spawnZ;
            p.RoutePoints.Add(new PatrolPoint2D(0f, 40f));
            p.RoutePoints.Add(new PatrolPoint2D(40f, 40f));
            p.RoutePoints.Add(new PatrolPoint2D(40f, -38f));
            p.RoutePoints.Add(new PatrolPoint2D(-40f, -38f));
            p.RoutePoints.Add(new PatrolPoint2D(-40f, 40f));
            return p;
        }

        private static NpcProfile BuildArmedBossSuspect(float maxResolve, float escapeSpeed, int variant, float spawnX, float spawnZ)
        {
            var p = new NpcProfile();
            p.NpcId = "suspect_tactical_boss";
            p.DisplayName = variant == 3 ? "暗影教官（武装虚构目标）" : "紫金幻影（武装虚构目标）";
            p.IsTargetSuspect = true;
            p.IsArmed = true;
            p.PatrolSpeed = 3.0f;
            p.EscapeSpeed = escapeSpeed;
            p.MaxResolve = maxResolve;
            p.CostumeVariant = variant;
            p.ClueDescription = "配备卡通战术能量发射器的高警觉虚构演练目标，注意走位躲避弹丸！";
            p.SpawnX = spawnX;
            p.SpawnZ = spawnZ;
            p.RoutePoints.Add(new PatrolPoint2D(40f, 40f));
            p.RoutePoints.Add(new PatrolPoint2D(-40f, 40f));
            p.RoutePoints.Add(new PatrolPoint2D(-40f, 0f));
            p.RoutePoints.Add(new PatrolPoint2D(-40f, -38f));
            p.RoutePoints.Add(new PatrolPoint2D(40f, -38f));
            p.RoutePoints.Add(new PatrolPoint2D(40f, 0f));
            return p;
        }
    }
}
