// Toto 快跑 V2.1 - Unified ActivityDefinition ScriptableObject (decoupled from MapDefinition / MapRegistry).
using UnityEngine;

namespace Toto.Runtime
{
    public enum ActivityKind
    {
        Badminton = 0,
        HongQuan = 1,
    }

    [CreateAssetMenu(fileName = "ActivityDefinition", menuName = "TotoRun/Activity Definition")]
    public sealed class ActivityDefinition : ScriptableObject
    {
        [Header("活动基础信息")]
        public string activityId = "BadmintonActivity";
        public ActivityKind kind = ActivityKind.Badminton;
        public string displayName = "羽毛球";
        public string subtitle = "室内活力羽毛球馆 · 21分单打对决";
        [TextArea(2, 4)]
        public string description = "在标准比例卡通 3D 室内羽毛球馆中操控 Toto 移动、发球、高远球、吊球与跃起扣杀，挑战单人练习及三档难度 AI 对手。";
        [TextArea(2, 4)]
        public string rulesSummary = "简化 21 分单打规则 · 真实空气阻力羽球弹道 · 明确击球时机窗口 · 支持自定义键位";
        [TextArea(2, 3)]
        public string rewardsSummary = "奖励：车厘子/五角星币 + 羽毛球成就 + 解锁「羽毛球战袍」特殊服装";

        [Header("场景与控制器")]
        public string sceneName = "60_Badminton_Arena";
        public string controllerTypeName = "Toto.Runtime.BadmintonSceneController";

        [Header("预览图与解锁")]
        public string previewImageResourcePath = "ActivityPreviews/preview_badminton";
        public Texture2D previewImage;
        public bool unlockedByDefault = true;
        public int unlockCost = 0;

        public Texture2D ResolvePreviewTexture()
        {
            if (previewImage != null) return previewImage;
            if (!string.IsNullOrEmpty(previewImageResourcePath))
                previewImage = Resources.Load<Texture2D>(previewImageResourcePath);
            return previewImage;
        }
    }
}
