using System.Diagnostics;

static class Measure
{
    const double Cart = Warehouse.CartWidth / 2;
    const int Trials = 1000;

    // 台車を置けるマスの中心から、くじで 2 か所を選ぶ。1 m より近い組は選び直す
    public static List<(Spot A, Spot B)> RandomPairs(int count, int seed)
    {
        var random = new Random(seed);
        List<Spot> places = Maps.Grid(20, Cart).Points;
        var pairs = new List<(Spot, Spot)>();
        while (pairs.Count < count)
        {
            Spot a = places[random.Next(places.Count)], b = places[random.Next(places.Count)];
            if (a.To(b) > 100) pairs.Add((a, b));
        }
        return pairs;
    }

    static double Truth(Spot a, Spot b) => Search.Run(Maps.Corners(a, b, Cart), 0, 1).Cost;

    static void Show(string what, IEnumerable<double> ratios)
    {
        double[] r = [.. ratios.Select(x => (x - 1) * 100).Order()];
        Console.WriteLine($"  平均 {r.Average(),5:0.0}%  95% の組はこれ以下 {r[(int)(r.Length * 0.95)],5:0.0}%  最悪 {r[^1],6:0.0}%  ぴったり最短 {r.Count(x => x < 0.001) * 100.0 / r.Length,5:0.0}%  … {what}");
    }

    // 出発点と行き先を 1,000 通りに変えて、本当の最短より何 % 長いか
    public static void Pairs()
    {
        var pairs = RandomPairs(Trials, seed: 1);
        double[] truth = [.. pairs.Select(p => Truth(p.A, p.B))];
        Console.WriteLine($"同じ倉庫で、出発点と行き先を {Trials:N0} 通りに変えて、本当の最短より何 % 長いか（種 1）");
        Map four = Maps.Grid(20, Cart), eight = Maps.Grid(20, Cart, diagonal: true);
        var faces = new Faces(Cart);
        var eightPaths = pairs.Select(p => Demo.OnGrid(eight, p.A, p.B).Path).ToList();
        var byFaces = pairs.Select(p => faces.Find(p.A, p.B)).ToList();
        Show("マス目 0.2 m、4 方向", pairs.Select((p, i) => Demo.OnGrid(four, p.A, p.B).Cost / truth[i]));
        Show("マス目 0.2 m、8 方向", eightPaths.Select((p, i) => Maps.Length(p) / truth[i]));
        Show("  その道を、直線でつなぎ直す", eightPaths.Select((p, i) => Maps.Length(Maps.Straighten(p, Cart)) / truth[i]));
        Show("点と線", pairs.Select((p, i) => Search.Run(Maps.Lines(p.A, p.B), 0, 1).Cost / truth[i]));
        Show("面、入口のまん中を通る", byFaces.Select((f, i) => f.Chosen / truth[i]));
        Show("  選んだ面の中で、ひもを張る", byFaces.Select((f, i) => Maps.Length(f.Path) / truth[i]));
        int worst = Enumerable.Range(0, Trials).MaxBy(i => Maps.Length(byFaces[i].Path) / truth[i]);
        Console.WriteLine($"  面で、いちばん長くなった組: ({pairs[worst].A.X}, {pairs[worst].A.Y}) → ({pairs[worst].B.X}, {pairs[worst].B.Y})、{Demo.M(Maps.Length(byFaces[worst].Path))} と {Demo.M(truth[worst])}");
    }

    // マスを細かくすると、本当の最短に近づくか
    public static void Finer()
    {
        var pairs = RandomPairs(200, seed: 2);
        double[] truth = [.. pairs.Select(p => Truth(p.A, p.B))];
        Console.WriteLine("出発点と行き先を 200 通りに変えて、本当の最短より何 % 長いか（種 2）");
        foreach (double cell in new[] { 20.0, 10, 5 })
            foreach (bool diagonal in new[] { false, true })
            {
                Map map = Maps.Grid(cell, Cart, diagonal, firstX: 10, firstY: 10);
                var at = Enumerable.Range(0, map.Points.Count).ToDictionary(i => map.Points[i]);
                Show($"{cell / 100:0.00} m、{(diagonal ? 8 : 4)} 方向（置けるマス {map.Points.Count:N0}）",
                    pairs.Select((p, i) => Search.Run(map, at[p.A], at[p.B]).Cost / truth[i]));
            }
        double angle = Enumerable.Range(0, 45_001).Select(i => i / 1000.0 * Math.PI / 180).MaxBy(a => Math.Cos(a) + (Math.Sqrt(2) - 1) * Math.Sin(a));
        Console.WriteLine($"  何もない所での最悪（計算）: 4 方向 {(Math.Sqrt(2) - 1) * 100:0.0}%（45 度）、8 方向 {(Math.Cos(angle) + (Math.Sqrt(2) - 1) * Math.Sin(angle) - 1) * 100:0.0}%（{angle * 180 / Math.PI:0.0} 度）");
    }

    // 別々に作った求め方の答えが、同じになるか
    public static void Check()
    {
        int wrong = 0;
        void Same(string what, int count, int bad) { wrong += bad; Console.WriteLine($"  {what}: {count:N0} 件、食い違い {bad}"); }

        var pairs = RandomPairs(Trials, seed: 1);
        double[] truth = [.. pairs.Select(p => Truth(p.A, p.B))];
        var faces = new Faces(Cart);
        Same("角をつないだ最短 = 面の通り方を全部試して、ひもを張った最短", Trials,
            pairs.Where((p, i) => Math.Abs(faces.TryAll(p.A, p.B) - truth[i]) > 1e-6).Count());
        Same("面の道が、棚に当たらず、本当の最短より短くない", Trials,
            pairs.Where((p, i) => { var path = faces.Find(p.A, p.B).Path; return Hits(path) || Maps.Length(path) < truth[i] - 1e-6; }).Count());

        Map four = Maps.Grid(20, Cart), eight = Maps.Grid(20, Cart, diagonal: true);
        Same("マス目 4 方向: 幅優先 = ダイクストラ = A*", Trials, pairs.Count(p =>
            Enum.GetValues<Method>().Select(m => Math.Round(Demo.OnGrid(four, p.A, p.B, m).Cost, 6)).Distinct().Count() != 1));
        Same("マス目 8 方向: ダイクストラ = A*、直線でつなぎ直した道が棚に当たらない", Trials, pairs.Count(p =>
        {
            var star = Demo.OnGrid(eight, p.A, p.B);
            return Math.Abs(star.Cost - Demo.OnGrid(eight, p.A, p.B, Method.Dijkstra).Cost) > 1e-6 || Hits(Maps.Straighten(star.Path, Cart));
        }));
        Same("点と線の道が、棚に当たらない", Trials, pairs.Count(p =>
        {
            Map lines = Maps.Lines(p.A, p.B);
            return Hits(Demo.Spots(lines, Search.Run(lines, 0, 1).Path));
        }));

        double[] halves = [30, 40, 50, 55, 60, 70, 100];
        var cells = from x in Enumerable.Range(0, 120) from y in Enumerable.Range(0, 70) from m in halves
                    select (X: x * 20 + 10, Y: y * 20 + 10, Margin: m);
        Same("余裕の地図 1 枚で決めた「置ける」= 台車ごとに調べた「置ける」", 120 * 70 * halves.Length,
            cells.Count(c => (Warehouse.Room(c.X, c.Y) >= c.Margin) != Warehouse.Fits(c.X, c.Y, c.Margin)));
        Console.WriteLine(wrong == 0 ? "食い違い: 0" : $"食い違い: {wrong}");

        static bool Hits(List<Spot> path) => path.Zip(path.Skip(1)).Any(p => !Maps.CanSee(p.First, p.Second, Cart));
    }

    // マスの大きさごとの、地図を作る時間と、1 回探す時間。荷受け口から出荷口まで、4 方向、A*
    public static void TimeGrid()
    {
        Console.WriteLine("荷受け口 → 出荷口。4 方向、A*、21 回の中央値");
        foreach (double cell in new[] { 100.0, 50, 20, 10, 5 })
        {
            Map map = Maps.Grid(cell, Cart);
            int a = map.Nearest(Warehouse.Receiving), b = map.Nearest(Warehouse.Shipping), looked = 0;
            double build = Median(() => Maps.Grid(cell, Cart)), search = Median(() => looked = Search.Run(map, a, b).Looked);
            Console.WriteLine($"  マス {cell / 100:0.00} m  置けるマス {map.Points.Count,7:N0}  地図を作る {build,7:0.000} ms  探す {search,7:0.000} ms  調べた点 {looked,7:N0}");
        }

        static double Median(Action act)
        {
            act();
            var times = new double[21];
            for (int i = 0; i < times.Length; i++)
            {
                long start = Stopwatch.GetTimestamp();
                act();
                times[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            }
            return times.Order().ElementAt(10);
        }
    }
}
