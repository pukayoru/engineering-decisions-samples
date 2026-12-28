using System.Diagnostics;

static class Measure
{
    public static void Check()
    {
        int maps = 0, noWay = 0, wrong = 0;
        for (int seed = 1; seed <= 3000; seed++)
        {
            var floor = Other.RandomFloor(seed, 3 + seed % 12, 3 + seed % 9, seed % 5 * 0.1);
            int start = 0, goal = floor.Count - 1;
            int[] truth = Other.SweepUntilStill(floor, start);
            int answer = truth[goal] == int.MaxValue ? -1 : truth[goal];
            maps++;
            if (answer < 0) noWay++;

            foreach (var (_, run) in Demo.Mixes)
            {
                var a = run(floor, start, goal);
                if (a.Milliseconds != answer || (answer >= 0 && Other.Cost(floor, a.Route) != answer)) wrong++;
            }
            foreach (double w in Demo.Weights)
            {
                var a = Search.Good(floor, start, goal, w);
                if (answer < 0 ? a.Milliseconds != -1 : a.Milliseconds < answer || a.Milliseconds > answer * w) wrong++;
            }
            if (Other.NoMarks(floor, start, goal, false).Milliseconds != answer) wrong++;

            int[] region = Other.Regions(floor);
            for (int cell = 0; cell < floor.Count; cell++)
                if ((region[cell] == region[start]) != (truth[cell] != int.MaxValue)) wrong++;

            int[] toGoal = Other.TimesToGoal(floor, goal);
            if ((toGoal[start] == int.MaxValue ? -1 : toGoal[start]) != answer) wrong++;
            if (answer >= 0 && Other.Cost(floor, Other.Follow(floor, toGoal, start)) != answer) wrong++;
        }
        Console.WriteLine($"くじで作った小さい地図 {maps:N0} 枚（うち、道なし {noWay:N0}）。食い違い: {wrong}");

        var small = new BigWarehouse(1, 1);
        var (s, g) = small.FarTrip;
        Console.WriteLine($"1 区画の倉庫: 全部を見直す方法 {Other.SweepUntilStill(small.Floor, s)[g] / 1000.0:F1} 秒、A* {Search.Good(small.Floor, s, g).Milliseconds / 1000.0:F1} 秒");
        var big = new BigWarehouse(2, 3);
        (s, g) = big.FarTrip;
        Console.WriteLine($"6 区画の倉庫: 全部を見直す方法 {Other.SweepUntilStill(big.Floor, s)[g] / 1000.0:F1} 秒、A* {Search.Good(big.Floor, s, g).Milliseconds / 1000.0:F1} 秒");
    }

    // 行き先を選んでから線を描くまでを、仕事ごとに測る
    public static void Where()
    {
        WarmUp();
        foreach (var (name, find) in new[] { Demo.Fixes[0], Demo.Fixes[^1] })
        {
            double[] sum = new double[3];
            const int times = 3;
            for (int i = 0; i < times; i++)
            {
                long t0 = Stopwatch.GetTimestamp();
                var big = new BigWarehouse(2, 3);
                long t1 = Stopwatch.GetTimestamp();
                var (start, goal) = big.FarTrip;
                var a = find(big.Floor, start, goal);
                long t2 = Stopwatch.GetTimestamp();
                Corners(big, a.Route);
                long t3 = Stopwatch.GetTimestamp();
                sum[0] += Stopwatch.GetElapsedTime(t0, t1).TotalMilliseconds;
                sum[1] += Stopwatch.GetElapsedTime(t1, t2).TotalMilliseconds;
                sum[2] += Stopwatch.GetElapsedTime(t2, t3).TotalMilliseconds;
            }
            Console.WriteLine($"{name}（{times} 回の平均）");
            Console.WriteLine($"  地図を作る {sum[0] / times,9:N2} ms   道を探す {sum[1] / times,9:N2} ms   線に直す {sum[2] / times,9:N2} ms");
        }
    }

    // 道を探す中を、「候補の出し入れ」と「済みかを調べる」と「それ以外」に分けて測る
    public static void Inside()
    {
        WarmUp();
        var big = new BigWarehouse(2, 3);
        var (start, goal) = big.FarTrip;
        var f = big.Floor;
        Split(Demo.Fixes[0].Name, (a, b) => Search.Find(f, start, goal, new TimedOpen<SortEveryTime>(SortEveryTime.New(), a), new TimedDone<DoneList>(DoneList.New(), b), false));
        Split(Demo.Fixes[1].Name, (a, b) => Search.Find(f, start, goal, new TimedOpen<Heap>(Heap.New(), a), new TimedDone<DoneList>(DoneList.New(), b), false));

        static void Split(string name, Action<Stopwatch, Stopwatch> run)
        {
            Stopwatch open = new(), done = new();
            run(new(), new());
            double all = Time(() => run(open, done));
            double a = open.Elapsed.TotalMilliseconds, b = done.Elapsed.TotalMilliseconds;
            Console.WriteLine($"{name}");
            Console.WriteLine($"  全部で {all:N0} ms   候補の出し入れ {a:N0} ms（{a / all:P0}）   済みかを調べる {b:N0} ms（{b / all:P0}）   それ以外 {all - a - b:N0} ms");
        }
    }

    // まっすぐな所をまとめて、曲がり角だけにする
    static List<(int X, int Y)> Corners(BigWarehouse big, int[] route)
    {
        var points = new List<(int X, int Y)>();
        for (int i = 0; i < route.Length; i++)
            if (i == 0 || i == route.Length - 1 || route[i] - route[i - 1] != route[i + 1] - route[i])
                points.Add(big.Center(route[i]));
        return points;
    }

    public static void Fixes()
    {
        WarmUp();
        var big = new BigWarehouse(2, 3);
        var (start, goal) = big.FarTrip;
        Console.WriteLine($"48 m × 42 m（{big.Columns} × {big.Rows}）、いちばん遠い出荷口");
        foreach (var (name, run) in Demo.Fixes) Row(name, () => run(big.Floor, start, goal), 5);
        Console.WriteLine("組み合わせ");
        foreach (var (name, run) in Demo.Mixes) Row(name, () => run(big.Floor, start, goal), 3);
    }

    public static void Goals()
    {
        WarmUp();
        var big = new BigWarehouse(2, 3);
        int start = big.FarTrip.Start;
        int[] goals = big.RandomGoals(1, 20);
        Console.WriteLine("くじで選んだ行き先 20 か所（種 1）を 1 回ずつ");
        foreach (var (name, run) in Demo.Fixes)
        {
            double[] t = [.. goals.Select(g => Time(() => run(big.Floor, start, g)))];
            Console.WriteLine($"  中央 {Middle(t),9:N2} ms  最大 {t.Max(),9:N2} ms  … {name}");
        }
    }

    public static void Size()
    {
        WarmUp();
        Console.WriteLine("正しい作り。いちばん遠い出荷口");
        foreach (var (across, up) in Demo.Sizes)
        {
            var big = new BigWarehouse(across, up);
            var (start, goal) = big.FarTrip;
            Row($"{big.Columns} × {big.Rows}", () => Search.Good(big.Floor, start, goal), 15);
        }
        Console.WriteLine("はじめの作り");
        foreach (var (across, up) in Demo.Sizes[..3])
        {
            var big = new BigWarehouse(across, up);
            var (start, goal) = big.FarTrip;
            Row($"{big.Columns} × {big.Rows}", () => Demo.Fixes[0].Run(big.Floor, start, goal), across <= 2 ? 3 : 1);
        }
    }

    public static void Closed()
    {
        WarmUp();
        var ready = new BigWarehouse(2, 3);
        var blocked = new BigWarehouse(2, 3, 20, BigWarehouse.BoxesAtAisle(0, 0));
        int from = ready.FarTrip.Start, to = ready.InsideAisle(0, 0);
        Console.WriteLine("240 × 210、荷受け口と同じ区画の、細い通路まで");
        Row("はじめの作り、荷物なし", () => Demo.Fixes[0].Run(ready.Floor, from, to), 3);
        Row("はじめの作り、荷物あり（行けない）", () => Demo.Fixes[0].Run(blocked.Floor, from, to), 3);
        Row("正しい作り、荷物なし", () => Search.Good(ready.Floor, from, to), 9);
        Row("正しい作り、荷物あり（行けない）", () => Search.Good(blocked.Floor, from, to), 9);
        foreach (var (across, up) in Demo.Sizes)
        {
            var big = new BigWarehouse(across, up, 20, BigWarehouse.BoxesAtAisle(across - 1, up - 1));
            int start = big.FarTrip.Start, goal = big.InsideAisle(across - 1, up - 1);
            Console.WriteLine($"{big.Columns} × {big.Rows}、行けない行き先");
            Row("正しい作りで、最後まで探す", () => Search.Good(big.Floor, start, goal), 9);
            if (across <= 2) Row("はじめの作りで、最後まで探す", () => Demo.Fixes[0].Run(big.Floor, start, goal), 3);
            Row("番号を付け直す（棚や荷物が動いたとき）", () => Other.Regions(big.Floor), 9);
            int[] region = Other.Regions(big.Floor);
            const int many = 1_000_000;
            int same = 0;
            double t = Time(() => { for (int i = 0; i < many; i++) if (region[start + (i & 1)] == region[goal]) same++; });
            Console.WriteLine($"  番号を比べる: 1 回 {t / many * 1e6:N1} ナノ秒（{many:N0} 回の平均。同じだった数 {same}）");
        }
    }

    public static void Cells()
    {
        WarmUp();
        foreach (int cm in new[] { 10, 20, 40, 50 })
        {
            var big = new BigWarehouse(2, 3, cm);
            var (start, goal) = big.FarTrip;
            Row($"{cm} cm", () => Search.Good(big.Floor, start, goal), 15);
        }
    }

    public static void Weight()
    {
        WarmUp();
        var (hall, from, to) = Other.DeadEndHall();
        Console.WriteLine($"行き止まりの作業場（{hall.Columns} × {hall.Rows}）");
        foreach (double w in Demo.Weights) Row($"{w} 倍", () => Search.Good(hall, from, to, w), 25);
        foreach (var (across, up) in Demo.Sizes[1..])
        {
            var big = new BigWarehouse(across, up);
            var (start, goal) = big.FarTrip;
            Console.WriteLine($"{big.Columns} × {big.Rows}、見積もりを重くする");
            foreach (double w in Demo.Weights) Row($"{w} 倍", () => Search.Good(big.Floor, start, goal, w), 9);
        }
    }

    public static void Reuse()
    {
        WarmUp();
        var big = new BigWarehouse(2, 3);
        var (start, goal) = big.FarTrip;
        Row("行き先から 1 回、全部へ広げる", () => Other.TimesToGoal(big.Floor, goal), 15);
        int[] toGoal = Other.TimesToGoal(big.Floor, goal);
        int[] starts = big.RandomGoals(2, 100);
        Row("そのあと、100 か所からの道をたどる", () => { foreach (int s in starts) Other.Follow(big.Floor, toGoal, s); }, 15);
        Row("100 か所から、1 回ずつ A*", () => { foreach (int s in starts) Search.Good(big.Floor, s, goal); }, 5);
    }

    public static void Memory()
    {
        foreach (var (across, up) in Demo.Sizes)
        {
            var big = new BigWarehouse(across, up);
            var (start, goal) = big.FarTrip;
            Search.Good(big.Floor, start, goal);
            long before = GC.GetTotalAllocatedBytes(precise: true);
            var a = Search.Good(big.Floor, start, goal);
            long bytes = GC.GetTotalAllocatedBytes(precise: true) - before;
            Console.WriteLine($"  {big.Columns} × {big.Rows}  点 {big.Floor.Count,7:N0}  1 回の探索で確保 {bytes / 1e6,6:N2} MB  1 点あたり {(double)bytes / big.Floor.Count:N1} バイト（表だけなら 9）");
        }
    }

    // 初めの 1 回は、コンパイルの時間が混ざるので、先に動かしておく
    static void WarmUp()
    {
        var small = new BigWarehouse(1, 1);
        for (int i = 0; i < 3; i++)
        {
            foreach (var (_, run) in Demo.Mixes) run(small.Floor, small.FarTrip.Start, small.FarTrip.Goal);
            Search.Good(small.Floor, small.FarTrip.Start, small.FarTrip.Goal, 2);
            Other.TimesToGoal(small.Floor, small.FarTrip.Goal);
            Other.Regions(small.Floor);
        }
    }

    static double Time(Action run)
    {
        long start = Stopwatch.GetTimestamp();
        run();
        return Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }

    static void Row(string what, Action run, int repeat)
    {
        double[] t = [.. Enumerable.Range(0, repeat).Select(_ => Time(run))];
        Console.WriteLine($"  中央 {Middle(t),9:N2} ms  最大 {t.Max(),9:N2} ms  （{repeat} 回）  … {what}");
    }

    static double Middle(double[] values)
    {
        double[] v = [.. values.Order()];
        return v.Length % 2 == 1 ? v[v.Length / 2] : (v[v.Length / 2 - 1] + v[v.Length / 2]) / 2;
    }
}

// 中身はそのままで、かかった時間だけを足していく包み
readonly struct TimedOpen<T>(T inner, Stopwatch watch) : IOpen where T : struct, IOpen
{
    public int Count => inner.Count;
    public void Add(in Candidate c) { watch.Start(); inner.Add(c); watch.Stop(); }
    public bool TryTake(out Candidate c) { watch.Start(); bool some = inner.TryTake(out c); watch.Stop(); return some; }
}

readonly struct TimedDone<T>(T inner, Stopwatch watch) : IDone where T : struct, IDone
{
    public void Add(int cell) { watch.Start(); inner.Add(cell); watch.Stop(); }
    public bool Contains(int cell) { watch.Start(); bool yes = inner.Contains(cell); watch.Stop(); return yes; }
}
