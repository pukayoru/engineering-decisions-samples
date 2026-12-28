// マス目の地図。点は、マスの真ん中。cell は 1 マスの幅（cm）、Speed は 1 cm 進むのにかかるミリ秒
sealed class Grid(int columns, int rows, int cell)
{
    public readonly int Columns = columns, Rows = rows, Cell = cell;
    public readonly bool[] Open = new bool[columns * rows];
    public readonly int[] Speed = new int[columns * rows];

    // 隣を見る順。右、上、左、下。順を替えても時間は同じだが、調べた点の数は少し変わる（ties）
    static readonly (int X, int Y)[] Four = [(1, 0), (0, 1), (-1, 0), (0, -1)], Eight = [.. Four, (-1, -1), (1, -1), (-1, 1), (1, 1)];

    // 隣へ 1 歩の時間は、2 つのマスの平均。diagonal なら、ななめも（角のマスがふさがっていたら通れない）
    public (int To, int Time)[][] Roads(bool diagonal = false)
    {
        var roads = new (int, int)[Open.Length][];
        for (int p = 0; p < roads.Length; p++) roads[p] = Open[p] ? [.. From(p)] : [];
        return roads;

        IEnumerable<(int, int)> From(int p)
        {
            int x = p % Columns, y = p / Columns;
            foreach (var (dx, dy) in diagonal ? Eight : Four)
            {
                if (!IsOpen(x + dx, y + dy) || !IsOpen(x + dx, y) || !IsOpen(x, y + dy)) continue;
                int to = p + dx + dy * Columns, straight = Cell * (Speed[p] + Speed[to]) / 2;
                yield return (to, dx != 0 && dy != 0 ? straight * 1414 / 1000 : straight);
            }
        }
    }

    bool IsOpen(int x, int y) => x >= 0 && y >= 0 && x < Columns && y < Rows && Open[y * Columns + x];

    public int At((int X, int Y) cm) => cm.Y / Cell * Columns + cm.X / Cell;
    public (int X, int Y) Center(int p) => (p % Columns * Cell + Cell / 2, p / Columns * Cell + Cell / 2);
    public int Across(int a, int b) => Math.Abs(a % Columns - b % Columns) * Cell;      // 横の差（cm）
    public int Up(int a, int b) => Math.Abs(a / Columns - b / Columns) * Cell;          // 縦の差（cm）
    public int Fastest => Enumerable.Range(0, Open.Length).Where(p => Open[p]).Min(p => Speed[p]);

    // 4 方向の見積もり: 縦と横の合計（cm）に、1 cm あたりの時間を掛ける
    public Func<int, int> Remaining(int goal, int speed) => p => (Across(p, goal) + Up(p, goal)) * speed;

    // 台車の中心が通れるマスだけを開けた、動画の倉庫
    public static Grid FromWarehouse(bool withSpeed = true)
    {
        const int cell = 20;
        var grid = new Grid(Warehouse.Width / cell, Warehouse.Height / cell, cell);
        for (int p = 0; p < grid.Open.Length; p++)
        {
            var (x, y) = grid.Center(p);
            grid.Open[p] = Warehouse.Fits(x, y, Warehouse.CartWidth / 2);
            grid.Speed[p] = withSpeed ? Warehouse.MillisecondsPerCm(x, y) : 10;
        }
        return grid;
    }

    // くじの倉庫。24 m × 14 m、1 m のマス。棚を 8 つ、速い所と遅い所を 2 つずつ、くじで置く
    public static Grid RandomWarehouse(int seed, bool sameSpeed = false)
    {
        var dice = new Random(seed);
        var grid = new Grid(24, 14, 100);
        Array.Fill(grid.Open, true);
        Array.Fill(grid.Speed, 10);
        foreach (int speed in new[] { 5, 5, 30, 30 }) Block(4, 12, 2, 5, p => { if (!sameSpeed) grid.Speed[p] = speed; });
        for (int i = 0; i < 8; i++) Block(1, 8, 1, 3, p => grid.Open[p] = false);
        return grid;

        void Block(int minWidth, int maxWidth, int minHeight, int maxHeight, Action<int> paint)
        {
            int w = dice.Next(minWidth, maxWidth + 1), h = dice.Next(minHeight, maxHeight + 1);
            int left = dice.Next(0, grid.Columns - w + 1), bottom = dice.Next(0, grid.Rows - h + 1);
            for (int y = bottom; y < bottom + h; y++)
                for (int x = left; x < left + w; x++) paint(y * grid.Columns + x);
        }
    }

    // テスト用の小さい地図。8 × 8。マスごとに、ふさがる（4 分の 1）か、速さ 3 通りをくじで決める
    public static Grid Small(int seed, params int[] speeds)
    {
        var dice = new Random(seed);
        var grid = new Grid(8, 8, 100);
        for (int p = 0; p < 64; p++)
        {
            grid.Open[p] = dice.Next(4) != 0;
            grid.Speed[p] = speeds[dice.Next(speeds.Length)];
        }
        return grid;
    }

    // 開いているマスから、出発と行き先を、くじで選ぶ
    public (int Start, int Goal) TwoOpenCells(int seed)
    {
        var dice = new Random(seed ^ 0x5bd1e995);
        int[] open = [.. Enumerable.Range(0, Open.Length).Where(p => Open[p])];
        return (open[dice.Next(open.Length)], open[dice.Next(open.Length)]);
    }

    // 同じマスを引いたか、道がなければ null
    public (int Start, int Goal)? Ends(int seed, (int To, int Time)[][] roads)
    {
        var (start, goal) = TwoOpenCells(seed);
        return start != goal && Search.Ruler(roads, start, goal).Path != null ? (start, goal) : null;
    }
}
