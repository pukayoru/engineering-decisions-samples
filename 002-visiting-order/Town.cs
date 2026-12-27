// 動画に出す配達の町。角は 9 × 7、1 マス 100 m。x は東へ、y は北へ増える。
// 川は y = 3 と y = 4 の間を流れ、橋は x = 1 と x = 7 の 2 本だけ。
static class DeliveryTown
{
    const int Width = 9, Height = 7;
    public static readonly (int X, int Y) West = (0, 0), Center = (4, 2), East = (7, 5);
    static readonly (int X, int Y)[] Houses =
    [
        (4, 4), (2, 5), (0, 4), (1, 2), (3, 1),     // 1〜5  A B C D E
        (5, 0), (6, 2), (8, 3), (8, 5), (6, 6),     // 6〜10 F G H I J
    ];

    // 0 番目が、出発する倉庫
    static (int X, int Y)[] Places((int X, int Y) start) => [start, .. Houses];

    static Roads MakeRoads(int[] bridges)
    {
        var roads = new Roads(Width * Height);
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                Connect((x, y), (x + 1, y));
                Connect((x, y), (x, y + 1));
            }
        return roads;

        void Connect((int X, int Y) a, (int X, int Y) b)
        {
            bool outside = b.X == Width || b.Y == Height;
            bool river = a.Y == 3 && b.Y == 4 && !bridges.Contains(a.X);
            bool closed = (a, b) is ((0, 0), (0, 1)) or ((1, 4), (2, 4)) or ((2, 5), (3, 5));   // 工事中
            if (!outside && !river && !closed) roads.BothWays(Corner(a), Corner(b), 100);
        }
    }

    static int Corner((int X, int Y) p) => p.Y * Width + p.X;

    // 道のりの表。橋を減らすときは、残る橋の x を渡す
    public static int[,] Road((int X, int Y) start, params int[] bridges) =>
        MakeRoads(bridges.Length == 0 ? [1, 7] : bridges).Table([.. Places(start).Select(Corner)]);

    // 直線の長さの表
    public static int[,] Straight((int X, int Y) start) =>
        Geometry.Table([.. Places(start).Select(p => (p.X * 100, p.Y * 100))]);
}

static class Geometry
{
    // 直線の長さの表
    public static int[,] Table((int X, int Y)[] points)
    {
        int n = points.Length;
        var table = new int[n, n];
        for (int a = 0; a < n; a++)
            for (int b = 0; b < n; b++)
                table[a, b] = (int)Math.Round(Math.Sqrt(
                    Math.Pow(points[a].X - points[b].X, 2) + Math.Pow(points[a].Y - points[b].Y, 2)));
        return table;
    }

    // 道のない原っぱに、場所を一様に散らす（10 km 四方）
    public static int[,] Field(int seed, int places) => Table(FieldPoints(seed, places));

    public static (int X, int Y)[] FieldPoints(int seed, int places)
    {
        var random = new Random(seed);
        return [.. Enumerable.Range(0, places + 1).Select(_ => (random.Next(10_001), random.Next(10_001)))];
    }
}

// 平均やばらつきを測るための、種ごとに違う町。12 本の縦の道と 9 本の横の道、その間を流れる川、橋。同じ種なら、同じ町になる。
class RandomTown
{
    public const int Columns = 12, Rows = 9, RiverAfterRow = 4;
    public readonly int[] X = new int[Columns], Y = new int[Rows];
    public readonly int[] Places;               // 0 番目が出発点
    public readonly int[] Bridges;              // 橋のある縦の道
    public readonly Roads Roads;
    public readonly int[,] Road, Straight;      // 道での長さの表と、直線の長さの表

    public RandomTown(int seed, int places, int bridges, bool oneWay = false)
    {
        var random = new Random(seed);
        for (int c = 1; c < Columns; c++) X[c] = X[c - 1] + random.Next(80, 161);
        for (int r = 1; r < Rows; r++) Y[r] = Y[r - 1] + random.Next(80, 161);

        Bridges = Pick(random, Columns, bridges).Order().ToArray();
        var roads = Roads = new Roads(Columns * Rows);
        for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Columns; c++)
            {
                int here = r * Columns + c;
                if (c + 1 < Columns)
                {
                    int meters = X[c + 1] - X[c];
                    // 一方通行の町では、外側と川沿いを除く横の道を、1 本おきに逆向きの一方通行にする
                    bool wide = r is 0 or RiverAfterRow or RiverAfterRow + 1 or Rows - 1;
                    if (!oneWay || wide) roads.BothWays(here, here + 1, meters);
                    else if (r % 2 == 0) roads.OneWay(here, here + 1, meters);
                    else roads.OneWay(here + 1, here, meters);
                }
                if (r + 1 < Rows && (r != RiverAfterRow || Bridges.Contains(c)))
                    roads.BothWays(here, here + Columns, Y[r + 1] - Y[r]);
            }

        Places = Pick(random, Columns * Rows, places + 1);
        Road = roads.Table(Places);
        Straight = Geometry.Table([.. Places.Select(p => (X[p % Columns], Y[p / Columns]))]);
    }

    static int[] Pick(Random random, int from, int count)
    {
        int[] all = Enumerable.Range(0, from).ToArray();
        random.Shuffle(all);
        return all[..count];
    }
}
