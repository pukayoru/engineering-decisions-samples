// 動画に出す倉庫の間取りの、もとになる 1 区画。24 m × 14 m。単位は cm。x は右へ、y は上へ増える。
// 棚は 4 つ。棚 1 と棚 2、棚 3 と棚 4 の間は、幅 1 m の細い通路。
static class Warehouse
{
    public const int Width = 2400, Height = 1400;
    public const int CartWidth = 80;            // 台車の幅

    public static readonly (int Left, int Bottom, int Right, int Top)[] Shelves =
    [
        (400, 300, 1120, 600), (1220, 300, 2000, 600),      // 棚 1、棚 2
        (400, 800, 1120, 1100), (1220, 800, 2000, 1100),    // 棚 3、棚 4
    ];

    public static readonly (int X, int Y) Receiving = (150, 550), Shipping = (2250, 550);   // 荷受け口、出荷口

    // 1 cm 進むのにかかる時間（ミリ秒）。ふつうは 1 m に 1 秒。上の広い通路は半分、人が多いまん中は 3 倍
    public static int MillisecondsPerCm(int x, int y) =>
        y > 1100 ? 5 : y is > 600 and < 800 && x is > 800 and < 1600 ? 30 : 10;
}
