// Toto 快跑 V2.4 - Unified CareerDefinition (Default, Pilot, PoliceOfficer, BadmintonPlayer, HongQuanFighter).
using UnityEngine;

namespace Toto.Runtime
{
    public enum CareerRole
    {
        Default = 0,
        Pilot = 1,
        PoliceOfficer = 2,
        BadmintonPlayer = 3,
        HongQuanFighter = 4,
    }

    public sealed class CareerDefinition
    {
        public CareerRole Role;
        public string CareerId;
        public string DisplayName;
        public string Subtitle;
        public string Description;
        public Color ShirtColor;
        public Color ShortsColor;
        public Color ShoesColor;
        public Color StarColor;
        public bool OverrideUniformMaterials;
        public bool HideDefaultGlasses;
        public string[] AccessoryKeys;
        public int DefaultAnimState;
    }

    public static class CareerCatalog
    {
        public static readonly CareerDefinition[] All =
        {
            new CareerDefinition
            {
                Role = CareerRole.Default,
                CareerId = "career_default",
                DisplayName = "校园探索者 Toto",
                Subtitle = "默认校园探索服装",
                Description = "经典红衣黄星绿短裤与黑框眼镜，自在漫步七所校园。",
                OverrideUniformMaterials = false,
                HideDefaultGlasses = false,
                AccessoryKeys = new string[0],
                DefaultAnimState = 0,
            },
            new CareerDefinition
            {
                Role = CareerRole.Pilot,
                CareerId = "career_pilot",
                DisplayName = "王牌飞行员 Toto",
                Subtitle = "墨镜 · 白色航空制服 · 四杠肩章 · 领带 · 机长帽",
                Description = "佩戴标志性航空墨镜与天翔航空制服，坐进 3D 驾驶舱冲上云霄！",
                ShirtColor = new Color(0.95f, 0.97f, 1.00f),   // Crisp aviation white dress shirt
                ShortsColor = new Color(0.09f, 0.15f, 0.28f),  // Airline captain navy trousers
                ShoesColor = new Color(0.10f, 0.11f, 0.14f),   // Polished black dress shoes
                StarColor = new Color(0.98f, 0.82f, 0.18f),    // Gold aviation star pin
                OverrideUniformMaterials = true,
                HideDefaultGlasses = true,                     // Replaced cleanly by iconic Aviator Sunglasses!
                AccessoryKeys = new[] { "Gear_PilotSunglasses", "Gear_PilotCap", "Gear_PilotEpaulettes" },
                DefaultAnimState = 49,
            },
            new CareerDefinition
            {
                Role = CareerRole.PoliceOfficer,
                CareerId = "career_police",
                DisplayName = "铁血警官 Toto",
                Subtitle = "卡通警官制服 · 警帽 · 金星警徽 · 战术腰带",
                Description = "原创卡通游戏化警官制服与星徽配饰，守护校园巡逻并精准追缉演练嫌犯！",
                ShirtColor = new Color(0.11f, 0.24f, 0.48f),   // Crisp cartoon police navy shirt
                ShortsColor = new Color(0.08f, 0.14f, 0.26f),  // Deep tactical dark-blue trousers
                ShoesColor = new Color(0.10f, 0.10f, 0.12f),   // Tactical patrol boots
                StarColor = new Color(1.00f, 0.84f, 0.20f),    // Original gold 5-point star badge
                OverrideUniformMaterials = true,
                HideDefaultGlasses = false,
                AccessoryKeys = new[] { "Gear_PoliceCap", "Gear_PoliceBadgeBelt", "Gear_PoliceBlaster" },
                DefaultAnimState = 56,
            },
            new CareerDefinition
            {
                Role = CareerRole.BadmintonPlayer,
                CareerId = "career_badminton",
                DisplayName = "羽球健将 Toto",
                Subtitle = "活力天蓝球衣 · 羽毛球拍",
                Description = "身着竞赛级羽球战袍驰骋 BWF 标准室内球场。",
                ShirtColor = new Color(0.08f, 0.64f, 0.88f),
                ShortsColor = new Color(0.95f, 0.97f, 1.00f),
                ShoesColor = new Color(0.08f, 0.72f, 0.62f),
                StarColor = new Color(1.00f, 0.88f, 0.22f),
                OverrideUniformMaterials = true,
                HideDefaultGlasses = false,
                AccessoryKeys = new[] { "Badm_Racket" },
                DefaultAnimState = 17,
            },
            new CareerDefinition
            {
                Role = CareerRole.HongQuanFighter,
                CareerId = "career_hongquan",
                DisplayName = "洪拳武者 Toto",
                Subtitle = "岭南绯红武道服 · 功夫黑裤",
                Description = "扎稳四平马步，迎战校园打卡点分层蛮角牛头人 Boss。",
                ShirtColor = new Color(0.84f, 0.16f, 0.14f),
                ShortsColor = new Color(0.14f, 0.14f, 0.18f),
                ShoesColor = new Color(0.14f, 0.12f, 0.12f),
                StarColor = new Color(1.00f, 0.82f, 0.16f),
                OverrideUniformMaterials = true,
                HideDefaultGlasses = false,
                AccessoryKeys = new string[0],
                DefaultAnimState = 35,
            },
        };

        public static CareerDefinition Get(CareerRole role)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Role == role) return All[i];
            return All[0];
        }
    }
}
