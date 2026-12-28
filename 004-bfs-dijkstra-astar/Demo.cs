static class Demo
{
    public const int FastestMsPerCm = 5;        // いちばん速く進める所（上の通路）の、1 cm の時間

    public static (string Name, Rule Rule)[] Four(Grid map, int goal, int msPerCm) =>
    [
        ("幅優先", Searches.ByBreadth),
        ("ダイクストラ", Searches.ByDijkstra),
        ("A*", Searches.ByAStar(map, goal, msPerCm)),
        ("貪欲", Searches.ByGreedy(map, goal)),
    ];

    // 荷受け口から出荷口まで
    public static void Four()
    {
        Grid map = Maps.Warehouse();
        int start = map.At(Warehouse.Receiving), goal = map.At(Warehouse.Shipping);
        Console.WriteLine($"■ 倉庫（場所ごとに速さが違う）。台車が通れる点 {map.Open.Count(o => o):N0}");
        foreach (var (name, rule) in Four(map, goal, FastestMsPerCm)) Print(name, map, Searches.Search(map, start, goal, rule));
        Print("A*（残りを直線で見積もる）", map, Searches.Search(map, start, goal, Searches.ByAStarStraight(map, goal, FastestMsPerCm)));
        Print("幅優先（Queue）", map, Searches.Breadth(map, start, goal));
        Print("深さ優先", map, Searches.Depth(map, start, goal));
        Print("A*（1 m に 1 秒の見積もり。大きすぎる）", map, Searches.Search(map, start, goal, Searches.ByAStar(map, goal, 10)));

        map = Maps.Warehouse(even: true);
        Console.WriteLine("■ 同じ倉庫で、どこも 1 m に 1 秒なら（見積もりも 1 m に 1 秒）");
        foreach (var (name, rule) in Four(map, goal, 10)) Print(name, map, Searches.Search(map, start, goal, rule));

        Console.WriteLine("■ 隣を足す順を 24 通りに変えたときの、調べた点（倉庫）");
        Grid[] turns = [.. Permute([0, 1, 2, 3]).Select(t => Maps.Warehouse(turn: t))];
        for (int i = 0; i < 4; i++) Range(Four(map, goal, FastestMsPerCm)[i].Name, m => Searches.Search(m, start, goal, Four(m, goal, FastestMsPerCm)[i].Rule));
        Range("深さ優先", m => Searches.Depth(m, start, goal));
        turns = [.. Permute([0, 1, 2, 3]).Select(t => Maps.Warehouse(even: true, turn: t))];
        Range("ダイクストラ。どこも同じ速さ", m => Searches.Search(m, start, goal, Searches.ByDijkstra));
        Range("A*。どこも同じ速さ", m => Searches.Search(m, start, goal, Searches.ByAStar(m, goal, 10)));
        Range("貪欲。どこも同じ速さ", m => Searches.Search(m, start, goal, Searches.ByGreedy(m, goal)));

        void Range(string name, Func<Grid, Found> run)
        {
            var all = turns.Select(run).ToArray();
            Console.WriteLine($"  {all.Min(f => f.Looked),5:N0}〜{all.Max(f => f.Looked),5:N0} 点  " +
                $"{all.Min(f => f.Steps[goal]) / 5.0:N1}〜{all.Max(f => f.Steps[goal]) / 5.0:N1} m  " +
                $"{all.Min(f => f.Ms[goal]) / 1000.0:N1}〜{all.Max(f => f.Ms[goal]) / 1000.0:N1} 秒  {name}");
        }
    }

    static void Print(string name, Grid map, Found f)
    {
        var ys = f.Path.Select(at => map.Center(at)).ToArray();
        string way = ys.Any(c => c.Y > 1100) ? "上の通路" : ys.Any(c => c.Y is > 600 and < 800 && c.X is > 800 and < 1600) ? "まん中" : "下の通路";
        Console.WriteLine($"  {f.Steps[f.Goal] / 5.0,5:N1} m  {f.Ms[f.Goal] / 1000.0,5:N1} 秒  調べた点 {f.Looked,5:N0}  {way}  {name}");
    }

    // 幅優先で、囲まれているか、どこまで行けるかを調べる
    public static void Reach()
    {
        (int, int, int, int) left = (700, 1100, 800, 1400), right = (1500, 1100, 1600, 1400), aisle = (1120, 900, 1220, 1000);
        Show("荷物を置いていない", Maps.Warehouse());
        Show("上の通路の 2 か所に荷物", Maps.Warehouse(pallets: [left, right]));
        Show("細い通路にも荷物", Maps.Warehouse(pallets: [left, right, aisle]));

        void Show(string name, Grid map)
        {
            var reach = Searches.Reach(map, map.At(Warehouse.Packing));
            Console.WriteLine($"  梱包台から行ける点 {reach.Count,5:N0} / {map.Open.Count(o => o),5:N0}  出荷口へ" +
                $"{(reach.Contains(map.At(Warehouse.Shipping)) ? "行ける　" : "行けない")}  {name}");
        }
    }

    // 点が場所ではない例
    public static void Puzzle()
    {
        var (path, looked) = Boxes.Fewest("DBAC||", "DCBA||");
        Console.WriteLine($"{path.Length - 1} 手。調べた積み方 {looked}（全部で {Count("DBAC||")}）");
        foreach (string piles in path) Console.WriteLine("  " + string.Join(" | ", piles.Split('|').Select(p => p.PadRight(4))));

        static int Count(string start)
        {
            var seen = new HashSet<string> { start };
            var open = new Queue<string>(seen);
            while (open.TryDequeue(out string? here)) foreach (string n in Boxes.Next(here)) if (seen.Add(n)) open.Enqueue(n);
            return seen.Count;
        }
    }

    public static IEnumerable<int[]> Permute(int[] items) => items.Length <= 1 ? [items]
        : items.SelectMany((x, i) => Permute([.. items[..i], .. items[(i + 1)..]]).Select(rest => (int[])[x, .. rest]));
}
