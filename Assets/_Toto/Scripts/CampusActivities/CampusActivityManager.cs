// Toto 快跑 V2.4 - Unified CampusActivityManager: bridges Campus Walk <-> Badminton, HongQuan Boss, Pilot Flight & Police Patrol with exact return state & Default career restoration!
using UnityEngine;
using UnityEngine.SceneManagement;
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class CampusReturnContext
    {
        public bool HasContext;
        public string MapId;
        public string WalkSceneName;
        public Vector3 ReturnPosition;
        public float ReturnYaw;
        public CampusActivityType ActivityType;
        public CheckpointDefinition ActiveCheckpoint;
        public int TotalCheckpointsOnMap;
        public CampusActivityPoint ActiveActivityZone;
        public string PendingReturnToast;
        public bool PendingCampusCompletedBanner;
    }

    public sealed class CampusActivityManager
    {
        public const string BadmintonSceneName = "80_BadmintonActivity";
        public const string HongQuanBossSceneName = "81_HongQuanBossArena";
        public const string PilotFlightSceneName = "82_PilotFlightActivity";
        public const string PolicePatrolSceneName = "83_PolicePatrolActivity";

        public CampusReturnContext ReturnContext { get; private set; }
        public int SelectedBadmintonDifficulty { get; set; }
        public int SelectedPilotMissionIndex { get; set; }
        public bool PilotAssistMode { get; set; }
        public string SelectedAircraftId { get; set; }
        public int SelectedPoliceMissionIndex { get; set; }

        public CampusActivityManager()
        {
            ReturnContext = new CampusReturnContext();
            SelectedBadmintonDifficulty = 2; // Normal AI default
            SelectedPilotMissionIndex = 5;   // Full Flight Mission F default (all 6 A..F selectable!)
            PilotAssistMode = true;          // Beginner Assist enabled by default
            SelectedAircraftId = "skywing_trainer";
            SelectedPoliceMissionIndex = 5;  // Full Police Drill F default (all 6 A..F selectable!)
        }

        public bool HasReturnToWalk { get { return ReturnContext != null && ReturnContext.HasContext; } }
        public CheckpointDefinition ActiveBossCheckpoint { get { return ReturnContext != null ? ReturnContext.ActiveCheckpoint : null; } }
        public string OriginMapId { get { return ReturnContext != null && !string.IsNullOrEmpty(ReturnContext.MapId) ? ReturnContext.MapId : "GuangdongPoliceCollege_Jiahe"; } }

        public void EnterBadmintonFromWalk(string mapId, string walkSceneName, Vector3 playerPos, float playerYaw, int difficulty, CampusActivityPoint zone)
        {
            SelectedBadmintonDifficulty = Mathf.Clamp(difficulty, 0, 3);
            BeginActivityContext(mapId, walkSceneName, playerPos, playerYaw, CampusActivityType.Badminton, zone, null, 0);
            TotoCareerSystem.SetActiveCareer(CareerRole.BadmintonPlayer);
            SceneManager.LoadScene(BadmintonSceneName);
        }

        public void EnterBossFromCheckpoint(string mapId, string walkSceneName, Vector3 playerPos, float playerYaw, CheckpointDefinition checkpoint, int totalCheckpointsOnMap)
        {
            BeginActivityContext(mapId, walkSceneName, playerPos, playerYaw, CampusActivityType.HongQuanBoss, null, checkpoint, totalCheckpointsOnMap);
            TotoCareerSystem.SetActiveCareer(CareerRole.HongQuanFighter);
            SceneManager.LoadScene(HongQuanBossSceneName);
        }

        public void EnterPilotFromWalk(string mapId, string walkSceneName, Vector3 playerPos, float playerYaw, int missionIndex, bool assistMode, string aircraftId, CampusActivityPoint zone)
        {
            SelectedPilotMissionIndex = Mathf.Clamp(missionIndex, 0, 5);
            PilotAssistMode = assistMode;
            SelectedAircraftId = string.IsNullOrEmpty(aircraftId) ? "skywing_trainer" : aircraftId;
            BeginActivityContext(mapId, walkSceneName, playerPos, playerYaw, CampusActivityType.PilotFlight, zone, null, 0);
            TotoCareerSystem.SetActiveCareer(CareerRole.Pilot);
            SceneManager.LoadScene(PilotFlightSceneName);
        }

        public void EnterPoliceFromWalk(string mapId, string walkSceneName, Vector3 playerPos, float playerYaw, int missionIndex, CampusActivityPoint zone)
        {
            SelectedPoliceMissionIndex = Mathf.Clamp(missionIndex, 0, 5);
            BeginActivityContext(mapId, walkSceneName, playerPos, playerYaw, CampusActivityType.PolicePatrol, zone, null, 0);
            TotoCareerSystem.SetActiveCareer(CareerRole.PoliceOfficer);
            SceneManager.LoadScene(PolicePatrolSceneName);
        }

        private void BeginActivityContext(
            string mapId, string walkSceneName, Vector3 playerPos, float playerYaw,
            CampusActivityType actType, CampusActivityPoint zone, CheckpointDefinition cp, int totalCps)
        {
            ReturnContext = new CampusReturnContext
            {
                HasContext = true,
                MapId = mapId,
                WalkSceneName = walkSceneName,
                ReturnPosition = playerPos,
                ReturnYaw = playerYaw,
                ActivityType = actType,
                ActiveActivityZone = zone,
                ActiveCheckpoint = cp,
                TotalCheckpointsOnMap = totalCps,
            };
            Time.timeScale = 1f;
        }

        public void SetReturnToast(string toast, bool campusCompletedNow = false)
        {
            if (ReturnContext == null) return;
            ReturnContext.PendingReturnToast = toast;
            if (campusCompletedNow) ReturnContext.PendingCampusCompletedBanner = true;
        }

        public bool ReturnToCampusWalk(AudioManager audio = null)
        {
            Time.timeScale = 1f;
            // Always restore Default campus exploration career automatically when leaving an activity!
            TotoCareerSystem.SetActiveCareer(CareerRole.Default);
            if (audio != null) { audio.SetBgmPaused(false); audio.PlayBgm("bgm_campus_loop"); }
            if (ReturnContext != null && ReturnContext.HasContext && !string.IsNullOrEmpty(ReturnContext.WalkSceneName))
            {
                SceneManager.LoadScene(ReturnContext.WalkSceneName);
                return true;
            }
            return false;
        }

        /// <summary>Consumes the stored return transform/toast once CampusWalkSceneController restores Toto cleanly.</summary>
        public bool ConsumeReturnForMap(string mapId, out Vector3 pos, out float yaw, out string toast, out bool showCampusCompleted)
        {
            pos = Vector3.zero;
            yaw = 0f;
            toast = "";
            showCampusCompleted = false;
            if (ReturnContext == null || !ReturnContext.HasContext || ReturnContext.MapId != mapId) return false;
            pos = ReturnContext.ReturnPosition;
            yaw = ReturnContext.ReturnYaw;
            toast = ReturnContext.PendingReturnToast ?? "";
            showCampusCompleted = ReturnContext.PendingCampusCompletedBanner;
            ReturnContext.HasContext = false;
            ReturnContext.PendingReturnToast = "";
            ReturnContext.PendingCampusCompletedBanner = false;
            TotoCareerSystem.SetActiveCareer(CareerRole.Default);
            return true;
        }

        public void ClearReturnContext()
        {
            ReturnContext = new CampusReturnContext();
            TotoCareerSystem.SetActiveCareer(CareerRole.Default);
        }
    }
}
