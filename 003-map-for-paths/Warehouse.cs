// 動画に出す倉庫の間取り。24 m × 14 m。単位は cm。x は右へ、y は上へ増える。
// 棚は 4 つ。棚 1 と棚 2、棚 3 と棚 4 の間は、幅 1 m の細い通路。
static class Warehouse
{
    public const int Width = 2400, Height = 1400;
    public const int CartWidth = 80;            // 台車の幅

    public static readonly Box[] Shelves =
    [
        new(400, 300, 1120, 600), new(1220, 300, 2000, 600),      // 棚 1、棚 2
        new(400, 800, 1120, 1100), new(1220, 800, 2000, 1100),    // 棚 3、棚 4
    ];

    // いま床にある、通れない物。ふつうは棚だけ。荷物を置いた日を試すときに足す
    public static Box[] Blocked = Shelves;

    public static readonly Spot Receiving = new(150, 550), Shipping = new(2250, 550);     // 荷受け口、出荷口
    public static readonly Spot CartPark = new(1170, 150), Packing = new(1170, 1250);     // 台車置き場、梱包台

    // 中心が (x, y) にあるとき、壁と棚から margin 以上離れているか。台車なら margin は幅の半分。
    // 縦と横を別々に見るので、向きを変えない四角として扱うことになる
    public static bool Fits(double x, double y, double margin) =>
        x >= margin && y >= margin && x <= Width - margin && y <= Height - margin &&
        !Blocked.Any(b => b.Grow(margin).Contains(x, y));

    // (x, y) に中心を置ける、いちばん大きい margin。大きさの違う台車で、1 枚の地図を使い回すための数
    public static double Room(double x, double y) =>
        Blocked.Select(b => Math.Max(Math.Max(b.Left - x, x - b.Right), Math.Max(b.Bottom - y, y - b.Top)))
            .Concat([x, y, Width - x, Height - y]).Min();

    // 1 cm 進むのにかかる時間（ミリ秒）。ふつうは 1 m に 1 秒。上の広い通路は半分、人が多いまん中は 3 倍
    public static int MillisecondsPerCm(double x, double y) =>
        y > 1100 ? 5 : y is > 600 and < 800 && x is > 800 and < 1600 ? 30 : 10;
}

readonly record struct Spot(double X, double Y)
{
    public double To(Spot b) => Math.Sqrt((X - b.X) * (X - b.X) + (Y - b.Y) * (Y - b.Y));
}

readonly record struct Box(double Left, double Bottom, double Right, double Top)
{
    public Box Grow(double by) => new(Left - by, Bottom - by, Right + by, Top + by);
    public bool Contains(double x, double y) => x > Left && x < Right && y > Bottom && y < Top;   // ふちは含まない

    // 線分 a–b が、内側を通るか（ふちに触れるだけなら false）
    public bool Crosses(Spot a, Spot b)
    {
        double from = 0, to = 1;
        return Clip(a.X, b.X - a.X, Left, Right) && Clip(a.Y, b.Y - a.Y, Bottom, Top) && to - from > 1e-9;

        bool Clip(double start, double move, double low, double high)
        {
            if (Math.Abs(move) < 1e-9) return start > low + 1e-9 && start < high - 1e-9;
            double t1 = (low - start) / move, t2 = (high - start) / move;
            from = Math.Max(from, Math.Min(t1, t2));
            to = Math.Min(to, Math.Max(t1, t2));
            return true;
        }
    }
}
