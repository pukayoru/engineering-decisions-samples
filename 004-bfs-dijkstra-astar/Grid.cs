// マス目の地図。マスの大きさは 0.2 m。上下左右の隣へ進む。
class Grid
{
    public const int CellCm = 20;
    public readonly int Width, Height;
    public readonly bool[] Open;                        // 台車の中心を置けるマスか
    public readonly (int To, int Ms)[][] Next;          // それぞれのマスの隣と、そこへ進む時間（ミリ秒）

    // msPerCm は、そのマスを 1 cm 進む時間。against は、左向きに進むと 4 倍かかるマス（人の流れに逆らう）。
    // turn は、隣を足す順（同じ順位の点の、どれが先になるかが変わる）
    public Grid(int width, int height, bool[] open, int[] msPerCm, bool[]? against = null, int[]? turn = null)
    {
        (Width, Height, Open, Next) = (width, height, open, new (int, int)[open.Length][]);
        (int X, int Y)[] ways = [(1, 0), (0, 1), (-1, 0), (0, -1)];
        turn ??= [0, 1, 2, 3];
        for (int at = 0; at < open.Length; at++)
        {
            var next = new List<(int, int)>();
            foreach (var (dx, dy) in turn.Select(t => ways[t]))
            {
                int x = at % width + dx, y = at / width + dy, to = y * width + x;
                if (!open[at] || x < 0 || y < 0 || x >= width || y >= height || !open[to]) continue;
                int ms = (msPerCm[at] + msPerCm[to]) * CellCm / 2;     // 2 つのマスの平均の速さで進む
                next.Add((to, dx < 0 && against != null && against[at] ? ms * 4 : ms));
            }
            Next[at] = [.. next];
        }
    }

    // 矢印を全部逆にした地図。a から b への時間を、b から a へ付け替える
    Grid(Grid map)
    {
        (Width, Height, Open) = (map.Width, map.Height, map.Open);
        var next = Open.Select(_ => new List<(int, int)>()).ToArray();
        for (int at = 0; at < Open.Length; at++)
            foreach (var (to, ms) in map.Next[at]) next[to].Add((at, ms));
        Next = [.. next.Select(n => n.ToArray())];
    }
    public Grid Reversed() => new(this);

    // 縦と横の合計（cm）
    public int Between(int a, int b) =>
        (Math.Abs(a % Width - b % Width) + Math.Abs(a / Width - b / Width)) * CellCm;

    // まっすぐの距離（cm）。切り捨てるので、本当の距離を超えない
    public int Straight(int a, int b) =>
        (int)(CellCm * Math.Sqrt(Math.Pow(a % Width - b % Width, 2) + Math.Pow(a / Width - b / Width, 2)));

    public int At((int X, int Y) cm) => cm.Y / CellCm * Width + cm.X / CellCm;
    public (int X, int Y) Center(int at) => (at % Width * CellCm + CellCm / 2, at / Width * CellCm + CellCm / 2);
}

static class Maps
{
    // 動画の倉庫。even なら、どこも同じ速さ。upperFlow なら、上の通路を左へ進むと 4 倍かかる
    public static Grid Warehouse(bool even = false, bool upperFlow = false, int[]? turn = null,
        params (int Left, int Bottom, int Right, int Top)[] pallets)
    {
        int width = global::Warehouse.Width / Grid.CellCm, height = global::Warehouse.Height / Grid.CellCm;
        int margin = global::Warehouse.CartWidth / 2;
        var cells = Enumerable.Range(0, width * height)
            .Select(at => (X: at % width * Grid.CellCm + Grid.CellCm / 2, Y: at / width * Grid.CellCm + Grid.CellCm / 2)).ToArray();
        return new(width, height,
            [.. cells.Select(c => global::Warehouse.Fits(c.X, c.Y, margin) && !pallets.Any(p =>
                c.X > p.Left - margin && c.X < p.Right + margin && c.Y > p.Bottom - margin && c.Y < p.Top + margin))],
            [.. cells.Select(c => even ? 10 : global::Warehouse.MillisecondsPerCm(c.X, c.Y))],
            upperFlow ? [.. cells.Select(c => c.Y > 1100)] : null, turn);
    }

    // 棚の前の、荷物を取る場所。棚の上と下の面に、端から 0.5 m の所から 1 m おき。全部で 56 か所
    public static int[] ShelfFronts(Grid map) =>
        [.. global::Warehouse.Shelves.SelectMany(s =>
            from x in Enumerable.Range(0, (s.Right - s.Left) / 100).Select(i => s.Left + 50 + i * 100)
            from y in new[] { s.Bottom - 50, s.Top + 50 }
            select map.At((x / Grid.CellCm * Grid.CellCm + Grid.CellCm / 2, y)))];

    const int W = 120, H = 70;      // 倉庫と同じ広さ（24 m × 14 m）

    // 1 マスの障害物を、くじでばらまく。どこも同じ速さ。左の端の方から、右の端の方へ
    public static (Grid Map, int Start, int Goal) Scattered(int seed, double share)
    {
        for (var dice = new Random(seed); ;)
        {
            int start = dice.Next(H) * W + 2, goal = dice.Next(H) * W + W - 3;
            var open = Enumerable.Range(0, W * H).Select(at => dice.NextDouble() >= share || at == start || at == goal).ToArray();
            var map = new Grid(W, H, open, Even);
            if (Searches.Reach(map, start).Contains(goal)) return (map, start, goal);
        }
    }

    // コの字の壁が 1 つ。口は、出発点の側（左）に開いている。深さ、高さ、位置をくじで変える
    public static (Grid Map, int Start, int Goal) Pocket(int seed)
    {
        var dice = new Random(seed);
        int depth = dice.Next(20, 81), tall = dice.Next(20, 51), right = dice.Next(90, 110), bottom = dice.Next(3, H - 3 - tall);
        int top = bottom + tall, left = right - depth;
        var open = Enumerable.Range(0, W * H).Select(at => (X: at % W, Y: at / W)).Select(c => !(
            c.X == right && c.Y >= bottom && c.Y <= top || c.X >= left && c.X <= right && (c.Y == bottom || c.Y == top))).ToArray();
        return (new(W, H, open, Even), dice.Next(bottom + 2, top - 1) * W + 2, dice.Next(bottom + 2, top - 1) * W + W - 3);
    }

    // 答え合わせ用の小さい地図。速さもくじ
    public static (Grid Map, int Start, int Goal) Small(int seed)
    {
        var dice = new Random(seed);
        int w = dice.Next(4, 13), h = dice.Next(4, 13);
        int start = dice.Next(w * h), goal = dice.Next(w * h);
        return (new(w, h, [.. Enumerable.Range(0, w * h).Select(at => dice.NextDouble() >= 0.25 || at == start || at == goal)],
            [.. Enumerable.Range(0, w * h).Select(_ => dice.Next(5, 31))],
            seed % 2 == 0 ? [.. Enumerable.Range(0, w * h).Select(_ => dice.Next(3) == 0)] : null), start, goal);
    }

    static readonly int[] Even = [.. Enumerable.Repeat(10, W * H)];
}
