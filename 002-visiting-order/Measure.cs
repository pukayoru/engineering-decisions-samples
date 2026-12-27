using System.Diagnostics;

static class Measure
{
    // 別々に作った 4 つの解き方が、同じ長さを返すかを確かめる
    public static void Check()
    {
        int cases = 0, wrong = 0, limitCases = 0, noAnswer = 0;
        for (int seed = 1; seed <= 300; seed++)
        {
            int n = 2 + seed % 7;       // 2〜8 か所
            foreach (int[,] table in new[] {
                Geometry.Field(seed, n), new RandomTown(seed, n, 1).Road, new RandomTown(seed, n, 2, oneWay: true).Road })
            {
                int[] toLast = [.. Enumerable.Range(0, n + 1).Select(p => p == n ? 0 : 1_000_000)];
                foreach (int[] finish in new[] { Routes.BackToStart(table), Routes.AnywhereIsFine(table), toLast })
                {
                    var all = Routes.TryAll(table, finish, cut: false);
                    var cut = Routes.TryAll(table, finish, cut: true);
                    var dp = Routes.Remember(table, finish);
                    cases++;
                    if (all.Length != cut.Length || all.Length != dp.Length
                        || all.Length != DijkstraOnStates(table, finish)
                        || Routes.Length(table, finish, all.Order!) != all.Length
                        || Routes.Length(table, finish, dp.Order) != dp.Length
                        || !dp.Order.Order().SequenceEqual(Enumerable.Range(1, n))) wrong++;
                }
                if (n > 6) continue;

                // 締め切り: 全部の順を並べてから、間に合わないものを落としたものと比べる
                int[] back = Routes.BackToStart(table);
                int[] limit = [.. Enumerable.Repeat(int.MaxValue, n + 1)];
                limit[1] = table[0, 1] * 5 / 4;
                limit[2] = table[0, 2] * 3 / 2;
                var inTime = Demo.Permute([.. Enumerable.Range(1, n)])
                    .Where(o => Enumerable.Range(0, n).All(i =>
                        Routes.Length(table, new int[n + 1], o[..(i + 1)]) <= limit[o[i]]))
                    .Select(o => Routes.Length(table, back, o)).DefaultIfEmpty(int.MaxValue).Min();
                limitCases++;
                if (inTime == int.MaxValue) noAnswer++;
                if (Routes.TryAll(table, back, cut: true, limit).Length != inTime) wrong++;
            }
        }
        Console.WriteLine($"全部試す・打ち切る・覚えながら解く・状態のダイクストラ: {cases:N0} 問");
        Console.WriteLine($"締め切りつき: {limitCases:N0} 問（うち、答えなし {noAnswer}）");
        Console.WriteLine($"食い違い: {wrong}");
    }

    // 「いまの場所」ではなく「いまの場所と、済んだ場所の組」を 1 つの点と見れば、ダイクストラで順番も求まる。
    // 点の数は n × 2^n に増える。
    static int DijkstraOnStates(int[,] table, int[] finish)
    {
        int n = table.GetLength(0) - 1, all = (1 << n) - 1;
        var queue = new PriorityQueue<(int Done, int Here, bool End), int>();
        var closed = new HashSet<(int, int, bool)>();
        queue.Enqueue((0, 0, false), 0);
        while (queue.TryDequeue(out var s, out int soFar))
        {
            if (s.End) return soFar;
            if (!closed.Add(s)) continue;
            if (s.Done == all) queue.Enqueue((all, 0, true), soFar + finish[s.Here]);
            for (int p = 1; p <= n; p++)
                if ((s.Done >> (p - 1) & 1) == 0)
                    queue.Enqueue((s.Done | 1 << (p - 1), p, false), soFar + table[s.Here, p]);
        }
        throw new InvalidOperationException();
    }

    // 時間とメモリー。場所を一様に散らした地図を 5 枚、それぞれ 5 回動かす。
    // 表の数は、地図ごとの中央値を出し、その 5 つの中央値と最大。
    public static void TimeTryAll()
    {
        WarmUp();
        Console.WriteLine("全部試す（打ち切りなし）");
        for (int n = 8; n <= 11; n++) Row(n, t => Routes.TryAll(t, Routes.BackToStart(t), cut: false));
        Row(12, t => Routes.TryAll(t, Routes.BackToStart(t), cut: false), maps: 1, repeat: 3);
        Console.WriteLine("全部試す（途中で打ち切る）");
        for (int n = 8; n <= 13; n++) Row(n, t => Routes.TryAll(t, Routes.BackToStart(t), cut: true), repeat: 3);
    }

    public static void TimeRemember()
    {
        WarmUp();
        Console.WriteLine("覚えながら解く（動的計画法）");
        foreach (int n in new[] { 8, 10, 12, 14, 16, 18, 20 }) Row(n, t => Routes.Remember(t, Routes.BackToStart(t)));
        foreach (int n in new[] { 22, 24 }) Row(n, t => Routes.Remember(t, Routes.BackToStart(t)), maps: 1, repeat: 3);
    }

    public static void TimeNearest()
    {
        WarmUp();
        Console.WriteLine("近い順");
        foreach (int n in new[] { 10, 100, 1000 }) Row(n, t => Routes.Nearest(t));
        Console.WriteLine("近い順 + 2-opt（全体を測り直す）");
        foreach (int n in new[] { 10, 20, 50, 100, 200, 400 })
            Row(n, t => Routes.TwoOpt(t, Routes.BackToStart(t), Routes.Nearest(t)));
        Console.WriteLine("近い順 + 2-opt（差だけを計算する）");
        foreach (int n in new[] { 10, 100, 200, 400, 1000 })
            Row(n, t => Routes.TwoOptSameBothWays(t, Routes.BackToStart(t), Routes.Nearest(t)));
        Console.WriteLine("最初の 1 か所を全部試す（近い順 + 2-opt を n 回）");
        foreach (int n in new[] { 10, 20, 50, 100 }) Row(n, t => Routes.ManyStarts(t, Routes.BackToStart(t)));
    }

    // 初めの 1 回は、コンパイルの時間が混ざるので、先に動かしておく。
    // プロジェクトの設定で、はじめから最適化したコードを使う（TieredCompilation を切る）
    static void WarmUp()
    {
        for (int seed = 1; seed <= 30; seed++)
        {
            int[,] t = Geometry.Field(seed, 8);
            int[] back = Routes.BackToStart(t);
            Routes.TryAll(t, back, false); Routes.TryAll(t, back, true); Routes.Remember(t, back);
            Routes.ManyStarts(t, back); Routes.TwoOptSameBothWays(t, back, Routes.Nearest(t));
        }
    }

    static void Row(int n, Action<int[,]> run, int maps = 5, int repeat = 5)
    {
        var perMap = new List<double>();
        long bytes = 0;
        for (int seed = 1; seed <= maps; seed++)
        {
            int[,] table = Geometry.Field(seed, n);
            var times = new List<double>();
            for (int i = 0; i < repeat; i++)
            {
                long before = GC.GetTotalAllocatedBytes(precise: true), start = Stopwatch.GetTimestamp();
                run(table);
                times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
                bytes = GC.GetTotalAllocatedBytes(precise: true) - before;
            }
            perMap.Add(Middle(times));
        }
        Console.WriteLine($"  {n,5} か所  {Middle(perMap),11:N3} ms  最大 {perMap.Max(),11:N3} ms  確保 {bytes / 1e6,9:N1} MB  （地図 {maps}、{repeat} 回ずつ）");
    }

    static double Middle(IEnumerable<double> values)
    {
        double[] v = [.. values.Order()];
        return v.Length % 2 == 1 ? v[v.Length / 2] : (v[v.Length / 2 - 1] + v[v.Length / 2]) / 2;
    }

    // いちばん短い答えより、何 % 長いか
    public static void Gap()
    {
        foreach (var (what, make) in new (string, Func<int, int, int[,]>)[] {
            ("原っぱ（直線の長さ）", Geometry.Field),
            ("川と橋 1 本の町（道の長さ）", (seed, n) => new RandomTown(seed, n, 1).Road) })
            foreach (var (n, maps) in new[] { (6, 2000), (8, 2000), (10, 2000), (12, 2000), (15, 500) })
            {
                Console.WriteLine($"{what}  {n} か所、地図 {maps:N0} 枚、倉に戻る");
                double[] near = new double[maps], fixedUp = new double[maps], many = new double[maps];
                for (int i = 0; i < maps; i++)
                {
                    int[,] table = make(i + 1, n);
                    int[] back = Routes.BackToStart(table), order = Routes.Nearest(table);
                    double best = Routes.Remember(table, back).Length;
                    near[i] = (Routes.Length(table, back, order) / best - 1) * 100;
                    fixedUp[i] = (Routes.TwoOpt(table, back, order) / best - 1) * 100;
                    many[i] = (Routes.ManyStarts(table, back).Length / best - 1) * 100;
                }
                Spread("近い順", near);
                Spread("近い順 + 2-opt", fixedUp);
                Spread("最初の 1 か所を全部試す", many);
            }
    }

    static void Spread(string what, double[] percent)
    {
        double[] v = [.. percent.Order()];
        double mean = v.Average(), sd = Math.Sqrt(v.Average(x => (x - mean) * (x - mean)));
        Console.WriteLine($"  平均 {mean,5:F1}%  標準偏差 {sd,5:F1}  中央 {Middle(v),5:F1}%  95%点 {v[(int)(v.Length * 0.95)],5:F1}%"
            + $"  最悪 {v[^1],5:F1}%  ぴったり {v.Count(x => x == 0) * 100.0 / v.Length,5:F1}%  … {what}");
    }

    // 表や条件をまちがえると、どのくらい損をするか。どれも 10 か所、2,000 枚
    public static void Conditions()
    {
        const int maps = 2000, n = 10;
        foreach (int bridges in new[] { 1, 2, 4, RandomTown.Columns })
            Spread($"直線の表で決めた順を、道で回る（橋 {bridges} 本）", Each(seed =>
            {
                var town = new RandomTown(seed, n, bridges);
                int[] back = Routes.BackToStart(town.Road);
                int[] order = Routes.Remember(town.Straight, Routes.BackToStart(town.Straight)).Order;
                return (Routes.Length(town.Road, back, order), Routes.Remember(town.Road, back).Length);
            }));
        Spread("戻る順を求めて、最後だけ省く（どこで終わってもよいのに。橋 1 本）", Each(seed =>
        {
            int[,] road = new RandomTown(seed, n, 1).Road;
            int[] any = Routes.AnywhereIsFine(road), order = Routes.Remember(road, Routes.BackToStart(road)).Order;
            int cut = Math.Min(Routes.Length(road, any, order), Routes.Length(road, any, [.. order.Reverse()]));
            return (cut, Routes.Remember(road, any).Length);
        }));
        Spread("いちばん短い順を、逆に回る（一方通行のある町、橋 2 本）", Each(seed =>
        {
            int[,] road = new RandomTown(seed, n, 2, oneWay: true).Road;
            int[] back = Routes.BackToStart(road);
            var best = Routes.Remember(road, back);
            return (Routes.Length(road, back, [.. best.Order.Reverse()]), best.Length);
        }));

        int worse = 0, endless = 0;
        for (int seed = 1; seed <= maps; seed++)
        {
            int[,] road = new RandomTown(seed, n, 2, oneWay: true).Road;
            int[] back = Routes.BackToStart(road), order = Routes.Nearest(road);
            int before = Routes.Length(road, back, order);
            if (!Routes.TwoOptSameBothWays(road, back, order)) endless++;
            else if (Routes.Length(road, back, order) > before) worse++;
        }
        Console.WriteLine($"一方通行のある町で、差だけを計算する 2-opt を使う: 直す前より長くなった {worse}、終わらなかった {endless}（{maps:N0} 枚中）");

        static double[] Each(Func<int, (int Got, int Best)> run) => [.. Enumerable.Range(1, maps).Select(seed =>
        {
            var (got, best) = run(seed);
            return ((double)got / best - 1) * 100;
        })];
    }
}
