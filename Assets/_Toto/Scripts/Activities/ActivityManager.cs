// Toto 快跑 V2.1 - Unified ActivityManager (decoupled from MapRegistry): registration, selection, scene loading, lifecycle & rewards.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class ActivityManager
    {
        public static readonly string[] ActivityOrder =
        {
            "BadmintonActivity",
            "HongQuanActivity",
        };

        private readonly List<ActivityDefinition> _activities = new List<ActivityDefinition>();
        public IReadOnlyList<ActivityDefinition> All { get { return _activities; } }
        public ActivityDefinition SelectedActivity { get; private set; }
        public bool IsActivityPaused { get; private set; }

        public int SelectedBadmintonDifficulty { get; set; } // 0=Practice, 1=Easy, 2=Normal, 3=Hard

        public void LoadAll()
        {
            _activities.Clear();
            var loaded = Resources.LoadAll<ActivityDefinition>("ActivityDefinitions");
            if (loaded != null && loaded.Length > 0)
            {
                _activities.AddRange(loaded);
                _activities.Sort((a, b) =>
                {
                    int ia = Array.IndexOf(ActivityOrder, a.activityId);
                    int ib = Array.IndexOf(ActivityOrder, b.activityId);
                    if (ia < 0) ia = 999;
                    if (ib < 0) ib = 999;
                    return ia != ib ? ia.CompareTo(ib) : string.CompareOrdinal(a.activityId, b.activityId);
                });
            }
            else
            {
                BuildFallbackDefaults();
            }
            if (SelectedActivity == null && _activities.Count > 0) SelectedActivity = _activities[0];
            if (SelectedBadmintonDifficulty == 0) SelectedBadmintonDifficulty = 2; // Default Normal AI
        }

        public ActivityDefinition Find(string activityId)
        {
            for (int i = 0; i < _activities.Count; i++)
                if (_activities[i].activityId == activityId) return _activities[i];
            return null;
        }

        public ActivityDefinition FindByKind(ActivityKind kind)
        {
            for (int i = 0; i < _activities.Count; i++)
                if (_activities[i].kind == kind) return _activities[i];
            return null;
        }

        public bool Select(string activityId)
        {
            var def = Find(activityId);
            if (def == null) return false;
            SelectedActivity = def;
            return true;
        }

        public void Launch(string activityId)
        {
            var def = Find(activityId) ?? SelectedActivity;
            if (def == null) return;
            SelectedActivity = def;
            IsActivityPaused = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(def.sceneName);
        }

        public void Launch(ActivityKind kind)
        {
            var def = FindByKind(kind);
            if (def != null) Launch(def.activityId);
        }

        public void SetPaused(bool paused, AudioManager audio)
        {
            IsActivityPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            if (audio != null) audio.SetBgmPaused(paused);
        }

        public void RestartCurrentActivity()
        {
            IsActivityPaused = false;
            Time.timeScale = 1f;
            if (SelectedActivity != null && !string.IsNullOrEmpty(SelectedActivity.sceneName))
                SceneManager.LoadScene(SelectedActivity.sceneName);
            else
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public int GrantBadmintonRewards(SaveManager save, bool won, int playerScore, int aiScore, int difficulty, int smashes, int perfectHits, out List<string> newAchievements, out bool unlockedOutfit)
        {
            newAchievements = new List<string>();
            unlockedOutfit = false;
            if (save == null) return 0;

            int reward = won ? (35 + difficulty * 20 + Math.Max(0, playerScore - aiScore) * 2) : Math.Max(10, playerScore);
            save.RecordBadmintonMatch(won, playerScore, aiScore, perfectHits, reward, smashes, difficulty, newAchievements, out unlockedOutfit);
            return reward;
        }

        public int GrantHongQuanRewards(SaveManager save, bool defeatedBoss, int battleScore, string rank, int maxCombo, int parries, out List<string> newAchievements, out bool unlockedOutfit)
        {
            newAchievements = new List<string>();
            unlockedOutfit = false;
            if (save == null) return 0;

            int reward = defeatedBoss ? (80 + battleScore / 40) : Math.Max(15, battleScore / 120);
            save.RecordHongQuanBattle(defeatedBoss, battleScore, rank, maxCombo, parries, reward, newAchievements, out unlockedOutfit);
            return reward;
        }

        private void BuildFallbackDefaults()
        {
            var badm = ScriptableObject.CreateInstance<ActivityDefinition>();
            badm.activityId = "BadmintonActivity";
            badm.kind = ActivityKind.Badminton;
            badm.displayName = "羽毛球";
            badm.subtitle = "Toto 活力羽毛球馆 · 标准 21 分单打";
            badm.description = "独立打造的 3D 室内羽毛球馆，配备真实 BWF 比例球场、空气阻力羽球物理、17 组 Toto 专业挥拍动作与三档智能 AI 对手。";
            badm.rulesSummary = "WASD 移动 | 鼠标瞄准落点 | J 击球 / K 扣杀 / L 吊球 / U 高远球 | Space 跨步 | Shift 加速（支持自定义键位）";
            badm.rewardsSummary = "完赛获赠车厘子/星星奖励、羽毛球成就与「羽毛球战袍」外观解锁进度";
            badm.sceneName = "80_BadmintonActivity";
            badm.controllerTypeName = "Toto.Runtime.BadmintonSceneController";
            badm.previewImageResourcePath = "ActivityPreviews/preview_badminton";
            badm.unlockedByDefault = true;
            _activities.Add(badm);

            var hq = ScriptableObject.CreateInstance<ActivityDefinition>();
            hq.activityId = "HongQuanActivity";
            hq.kind = ActivityKind.HongQuan;
            hq.displayName = "洪拳挑战";
            hq.subtitle = "凌云幻想演武场 · 洪拳对决蛮角牛头人";
            hq.description = "在原创幻想武道演武场中操控 Toto 施展四平马步、弓步冲拳、铁桥双推掌、沉桥格挡与梅花闪避，以五套连招击败三阶段原创牛头人 Boss。";
            hq.rulesSummary = "WASD 走位 | J 轻拳 / K 重拳 / L 掌击 / I 格挡 / Space 闪避 | 连招：JJ K · J L · 格挡反击 · 闪避冲拳";
            hq.rewardsSummary = "击败牛头人赢取高额评分奖励、洪拳成就与「岭南洪拳武道服」专属外观";
            hq.sceneName = "81_HongQuanBossArena";
            hq.controllerTypeName = "Toto.Runtime.HongQuanSceneController";
            hq.previewImageResourcePath = "ActivityPreviews/preview_hongquan";
            hq.unlockedByDefault = true;
            _activities.Add(hq);
        }
    }
}
