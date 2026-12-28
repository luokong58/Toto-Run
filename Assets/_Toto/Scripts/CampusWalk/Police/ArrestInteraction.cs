// Toto 快跑 V2.4 - ArrestInteraction: strict [F] interaction evaluator (Clue Collection, Zero-False-Arrest Protection, Stunned Suspect Arrest, HQ Report).
using System.Collections.Generic;
using UnityEngine;
using Toto.Sim;

namespace Toto.Runtime
{
    public enum ArrestOutcome
    {
        None = 0,
        EvidenceCollected = 1,
        Success = 2,
        WrongCivilian = 3,
        NotYetIdentified = 4,
        NeedStunFirst = 5,
        HqReported = 6,
    }

    public sealed class ArrestResult
    {
        public ArrestOutcome Outcome;
        public string Message;
        public SuspectNPCController TargetNpc;
        public EvidenceClue CollectedClue;
        public bool NewlyIdentifiedSuspect;
    }

    public sealed class InteractPromptInfo
    {
        public bool Visible;
        public string PromptText;
        public ArrestOutcome PreviewKind;
        public float TargetDistance;
    }

    public sealed class ArrestInteraction : MonoBehaviour
    {
        public const float EvidenceRange = 3.8f;
        public const float ArrestRange = 3.6f;
        public const float UnarmedCloseArrestRange = 2.6f;
        public const float HqReportRange = 8.5f;

        public ArrestResult LastResult { get; private set; }

        /// <summary>Evaluates contextual [F] prompt for the bottom-center HUD banner without modifying state.</summary>
        public InteractPromptInfo EvaluatePrompt(
            Vector3 playerPos,
            PoliceMissionManager missions,
            IList<SuspectNPCController> suspects,
            IList<SuspectNPCController> civilians)
        {
            var info = new InteractPromptInfo { Visible = false, PromptText = "", PreviewKind = ArrestOutcome.None, TargetDistance = float.MaxValue };
            if (missions == null || !missions.IsActive) return info;

            // Priority 0: Return to Police Training Center HQ check-in
            if (missions.Stage == PoliceMissionStage.ReturnToHQ)
            {
                float distHq = PatrolRouteData.Distance2D(playerPos.x, playerPos.z, missions.HqX, missions.HqZ);
                if (distHq <= HqReportRange)
                {
                    info.Visible = true;
                    info.PromptText = "[F] 返回警务训练中心报到";
                    info.PreviewKind = ArrestOutcome.HqReported;
                    info.TargetDistance = distHq;
                    return info;
                }
            }

            // Priority 1: Nearby uncollected EvidenceClue (<= 3.8 m)
            if (missions.Evidence != null && missions.Evidence.HasCollectibleNear(playerPos.x, playerPos.z, EvidenceRange, out EvidenceClue nearClue))
            {
                float d = PatrolRouteData.Distance2D(playerPos.x, playerPos.z, nearClue.X, nearClue.Z);
                info.Visible = true;
                info.PromptText = nearClue.IsBriefcase
                    ? string.Format("[F] 找回：{0}", nearClue.Title)
                    : string.Format("[F] 调查线索：{0}", nearClue.Title);
                info.PreviewKind = ArrestOutcome.EvidenceCollected;
                info.TargetDistance = d;
                return info;
            }

            // Priority 2: Nearest non-arrested NPC within arrest range (<= 3.6 m)
            SuspectNPCController nearestNpc = FindNearestInteractableNpc(playerPos, suspects, civilians, ArrestRange, out float npcDist);
            if (nearestNpc != null)
            {
                info.Visible = true;
                info.TargetDistance = npcDist;
                if (!nearestNpc.IsTargetSuspect)
                {
                    info.PromptText = string.Format("普通市民：{0}（请勿误抓）", nearestNpc.Profile.DisplayName);
                    info.PreviewKind = ArrestOutcome.WrongCivilian;
                }
                else if (missions.Evidence != null && !missions.Evidence.IsSuspectIdentified)
                {
                    info.PromptText = "[F] 目标身份未核验 — 请先收集现场线索！";
                    info.PreviewKind = ArrestOutcome.NotYetIdentified;
                }
                else if (CanArrestSuspect(nearestNpc, npcDist))
                {
                    info.PromptText = "[F] 立即逮捕目标！";
                    info.PreviewKind = ArrestOutcome.Success;
                }
                else
                {
                    info.PromptText = "目标逃窜中！按 [J / 左键] 战术射击压制后再按 [F] 逮捕";
                    info.PreviewKind = ArrestOutcome.NeedStunFirst;
                }
            }

            return info;
        }

        /// <summary>Executes [F] interaction cleanly against HQ check-in, Evidence clues, Suspects and Civilians.</summary>
        public ArrestResult TryInteract(
            Vector3 playerPos,
            PoliceMissionManager missions,
            IList<SuspectNPCController> suspects,
            IList<SuspectNPCController> civilians)
        {
            var result = new ArrestResult { Outcome = ArrestOutcome.None, Message = "" };
            if (missions == null || !missions.IsActive)
            {
                LastResult = result;
                return result;
            }

            // Priority 0: HQ Check-In when Stage == ReturnToHQ
            if (missions.Stage == PoliceMissionStage.ReturnToHQ && missions.TryCompleteAtHQ(playerPos.x, playerPos.z))
            {
                result.Outcome = ArrestOutcome.HqReported;
                result.Message = "★ 已向警务训练中心报到，特训任务圆满完成！";
                LastResult = result;
                return result;
            }

            // Priority 1: Collect nearby uncollected EvidenceClue (<= 3.8 m)
            if (missions.Evidence != null)
            {
                bool wasIdentified = missions.Evidence.IsSuspectIdentified;
                if (missions.Evidence.CollectNear(playerPos.x, playerPos.z, EvidenceRange, out EvidenceClue clue))
                {
                    missions.OnEvidenceCollected(clue);
                    result.Outcome = ArrestOutcome.EvidenceCollected;
                    result.CollectedClue = clue;
                    result.NewlyIdentifiedSuspect = !wasIdentified && missions.Evidence.IsSuspectIdentified;
                    result.Message = clue.IsBriefcase
                        ? string.Format("★ 成功找回【{0}】！{1}", clue.Title, clue.Description)
                        : string.Format("★ 调查线索【{0}】：{1}", clue.Title, clue.Description);
                    LastResult = result;
                    return result;
                }
            }

            // Priority 2: Evaluate nearest non-arrested NPC within arrest range (<= 3.6 m)
            SuspectNPCController nearestNpc = FindNearestInteractableNpc(playerPos, suspects, civilians, ArrestRange, out float npcDist);
            if (nearestNpc == null)
            {
                LastResult = result;
                return result;
            }

            result.TargetNpc = nearestNpc;

            // STRICT ZERO-FALSE-ARREST PROTECTION on Innocent Civilians!
            if (!nearestNpc.IsTargetSuspect)
            {
                missions.RecordFalseArrest();
                result.Outcome = ArrestOutcome.WrongCivilian;
                result.Message = "⚠ 严禁误抓普通市民！请先通过线索确认任务目标！";
                LastResult = result;
                return result;
            }

            // Target suspect MUST be identified via clues/intel first
            if (missions.Evidence != null && !missions.Evidence.IsSuspectIdentified)
            {
                result.Outcome = ArrestOutcome.NotYetIdentified;
                result.Message = "请先收集线索识别目标身份！";
                LastResult = result;
                return result;
            }

            // Identified suspect in arrestable state -> Tactical Takedown & Handcuff Arrest!
            if (CanArrestSuspect(nearestNpc, npcDist))
            {
                nearestNpc.ApplyArrested();
                missions.RecordSuccessfulArrest();
                result.Outcome = ArrestOutcome.Success;
                result.Message = string.Format("★ 战术逮捕成功！已将【{0}】佩戴手铐归案！", nearestNpc.Profile.DisplayName);
                LastResult = result;
                return result;
            }

            // Suspect still full resolve & actively fleeing
            result.Outcome = ArrestOutcome.NeedStunFirst;
            result.Message = "目标正在剧烈逃窜！按 [J / 左键] 战术射击压制后再按 [F] 逮捕！";
            LastResult = result;
            return result;
        }

        private static bool CanArrestSuspect(SuspectNPCController npc, float dist)
        {
            if (npc == null || !npc.IsTargetSuspect || npc.IsArrested) return false;
            if (npc.State == SuspectAiState.Surrender) return true;

            if (npc.State == SuspectAiState.Escape || npc.State == SuspectAiState.Alert)
            {
                if (npc.ResolveRatio <= 0.35f) return true;
                if (!npc.IsArmed && dist <= UnarmedCloseArrestRange) return true;
                return false;
            }

            // Close ambush arrest on identified unarmed suspect still patrolling
            if (!npc.IsArmed && dist <= UnarmedCloseArrestRange) return true;
            return false;
        }

        private static SuspectNPCController FindNearestInteractableNpc(
            Vector3 playerPos,
            IList<SuspectNPCController> suspects,
            IList<SuspectNPCController> civilians,
            float maxRange,
            out float bestDist)
        {
            bestDist = float.MaxValue;
            SuspectNPCController best = null;

            if (suspects != null)
            {
                for (int i = 0; i < suspects.Count; i++)
                {
                    var npc = suspects[i];
                    if (npc == null || npc.IsArrested) continue;
                    float d = PatrolRouteData.Distance2D(playerPos.x, playerPos.z, npc.WorldPos.x, npc.WorldPos.z);
                    if (d <= maxRange && d < bestDist)
                    {
                        bestDist = d;
                        best = npc;
                    }
                }
            }

            if (civilians != null)
            {
                for (int i = 0; i < civilians.Count; i++)
                {
                    var npc = civilians[i];
                    if (npc == null || npc.IsArrested) continue;
                    float d = PatrolRouteData.Distance2D(playerPos.x, playerPos.z, npc.WorldPos.x, npc.WorldPos.z);
                    if (d <= maxRange && d < bestDist)
                    {
                        bestDist = d;
                        best = npc;
                    }
                }
            }

            return best;
        }
    }
}
