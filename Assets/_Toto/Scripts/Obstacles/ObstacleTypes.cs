// Toto 快跑 - obstacle definitions (engine independent).
namespace Toto.Sim
{
    public enum ObstacleKind
    {
        None = 0,
        Cone = 1,       // 交通锥  - jump
        Barricade = 2,  // 路障    - jump
        Hurdle = 3,     // 跨栏    - jump
        Bar = 4,        // 横杆    - slide
        Fence = 5,      // 隔离栏  - change lane
        Bike = 6,       // 自行车  - change lane
        Cart = 7,       // 清洁推车 - change lane
        Dummy = 8,      // 训练假人 - change lane
    }

    public enum AvoidType
    {
        Free = 0,
        Jump = 1,
        Slide = 2,
        Block = 3,
    }

    public struct ObstacleSpec
    {
        public ObstacleKind Kind;
        public AvoidType Avoid;
        public float Length;     // along the track (m)
        public float Bottom;     // lowest solid point (m)
        public float Top;        // highest solid point (m)
        public float HalfWidth;  // lateral half extent (m)
        public string DisplayName;

        public ObstacleSpec(ObstacleKind kind, AvoidType avoid, float length, float bottom, float top, float halfWidth, string name)
        {
            Kind = kind; Avoid = avoid; Length = length; Bottom = bottom; Top = top; HalfWidth = halfWidth; DisplayName = name;
        }
    }

    public static class ObstacleCatalog
    {
        public const int KindCount = 9;

        private static readonly ObstacleSpec[] Specs =
        {
            new ObstacleSpec(ObstacleKind.None, AvoidType.Free, 0f, 0f, 0f, 0f, ""),
            new ObstacleSpec(ObstacleKind.Cone, AvoidType.Jump, 0.55f, 0f, 0.75f, 0.55f, "交通锥"),
            new ObstacleSpec(ObstacleKind.Barricade, AvoidType.Jump, 0.45f, 0f, 1.0f, 0.95f, "路障"),
            new ObstacleSpec(ObstacleKind.Hurdle, AvoidType.Jump, 0.35f, 0f, 0.95f, 0.95f, "跨栏"),
            new ObstacleSpec(ObstacleKind.Bar, AvoidType.Slide, 0.35f, 1.05f, 1.4f, 1.1f, "横杆"),
            new ObstacleSpec(ObstacleKind.Fence, AvoidType.Block, 2.4f, 0f, 1.3f, 0.85f, "隔离栏"),
            new ObstacleSpec(ObstacleKind.Bike, AvoidType.Block, 1.8f, 0f, 1.1f, 0.6f, "自行车"),
            new ObstacleSpec(ObstacleKind.Cart, AvoidType.Block, 1.5f, 0f, 1.35f, 0.75f, "清洁推车"),
            new ObstacleSpec(ObstacleKind.Dummy, AvoidType.Block, 0.7f, 0f, 1.85f, 0.6f, "训练假人"),
        };

        public static ObstacleSpec Get(ObstacleKind kind)
        {
            int i = (int)kind;
            return i >= 0 && i < Specs.Length ? Specs[i] : Specs[0];
        }

        public static AvoidType AvoidOf(ObstacleKind kind)
        {
            return Get(kind).Avoid;
        }
    }

    public enum TutorialHint
    {
        None = 0,
        Jump = 1,
        Lane = 2,
        Slide = 3,
        Collect = 4,
    }

    /// <summary>A row of up to three obstacles at one track distance.</summary>
    public sealed class ObstacleRow
    {
        public int Id;
        public double Distance;
        public readonly ObstacleKind[] Lanes = new ObstacleKind[3];
        public readonly bool[] Smashed = new bool[3];
        public TutorialHint Hint;
        public CampusZone Zone;

        public ObstacleKind At(int lane) { return Lanes[lane + 1]; }
        public AvoidType AvoidAt(int lane) { return Smashed[lane + 1] ? AvoidType.Free : ObstacleCatalog.AvoidOf(Lanes[lane + 1]); }

        /// <summary>Longest half length of any obstacle in this row.</summary>
        public double HalfLength
        {
            get
            {
                double m = 0;
                for (int i = 0; i < 3; i++)
                {
                    double h = ObstacleCatalog.Get(Lanes[i]).Length * 0.5;
                    if (h > m) m = h;
                }
                return m;
            }
        }

        public int ObstacleCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < 3; i++) if (Lanes[i] != ObstacleKind.None) c++;
                return c;
            }
        }
    }
}
