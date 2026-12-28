// Toto 快跑 - collectible and power-up pickup definitions (engine independent).
// Note: Primary collectible updated from 五角星 to 车厘子 per user product decision.
namespace Toto.Sim
{
    public enum PickupKind
    {
        Cherry = 0,       // 车厘子 - main currency (replaced 五角星 per user request)
        GoldCherry = 1,   // 金车厘子 - special reward route cherry (worth 5)
        Badge = 2,        // 警徽   - rare collectible
        Special = 3,      // 金麦穗 - special reward (library / public area)
        HiddenEgg = 4,    // 隐藏彩蛋 - garden easter egg
        Shield = 10,      // 护盾
        Magnet = 11,      // 磁铁（限时吸引附近车厘子）
        CherryBoost = 12, // 车厘子加成（限时双倍车厘子收益）
    }

    public sealed class Pickup
    {
        public int Id;
        public PickupKind Kind;
        public double Distance;
        public int Lane;          // -1, 0, 1
        public float Height;      // center height above ground (m)
        public bool Collected;
        public bool Magnetized;   // pulled by the magnet (view animates the flight)

        public bool IsPowerUp { get { return (int)Kind >= 10; } }
    }

    public static class PickupInfo
    {
        public static string DisplayName(PickupKind kind)
        {
            switch (kind)
            {
                case PickupKind.Cherry: return "车厘子";
                case PickupKind.GoldCherry: return "金车厘子";
                case PickupKind.Badge: return "警徽";
                case PickupKind.Special: return "金麦穗";
                case PickupKind.HiddenEgg: return "隐藏彩蛋";
                case PickupKind.Shield: return "护盾";
                case PickupKind.Magnet: return "磁铁";
                case PickupKind.CherryBoost: return "车厘子加成";
                default: return kind.ToString();
            }
        }

        /// <summary>Cherry currency value before multipliers.</summary>
        public static int CherryValue(PickupKind kind)
        {
            switch (kind)
            {
                case PickupKind.Cherry: return 1;
                case PickupKind.GoldCherry: return 5;
                case PickupKind.Special: return 25;
                case PickupKind.HiddenEgg: return 50;
                default: return 0;
            }
        }
    }
}
