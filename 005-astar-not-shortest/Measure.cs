using System.Diagnostics;

static class Measure
{
    // 1 枚の問題。Near は「1 m に 1 秒なら、残りは何ミリ秒か」。Best は正しい見積もり、Truth は本当の残り
    sealed record Problem(Grid Grid, (int To, int Time)[][] Roads, int Start, int Goal, int Seed, Func<int, int> Near, Func<int, int> Best)
    {
        public Lazy<int[]> Truth { get; } = new(() => Search.Repeat(Roads, Goal));
    }

    sealed record Bug(string Name, Func<Problem, Func<int, int>> Estimate, bool StopWhenSeen = false, bool NeverAgain = false)
    {
        public Answer Run(Problem p) => Search.Broken(p.Roads, p.Start, p.Goal, Estimate(p), StopWhenSeen, NeverAgain);
        public Answer RunWithoutEstimate(Problem p) => Search.Broken(p.Roads, p.Start, p.Goal, _ => 0, StopWhenSeen, NeverAgain);
    }

    static double Squared(Problem p, int a)
    {
        double x = p.Grid.Across(a, p.Goal) / 100.0, y = p.Grid.Up(a, p.Goal) / 100.0;
        return x * x + y * y;
    }

    // 半分の点だけ、本当の残りを知っている（前の計算を覚えていた、など）。残りの点は 0。超えないが、隣との差が大きい
    static Func<int, int> HalfKnown(Problem p) => a => (a * 7919 + p.Seed) % 2 == 0 && p.Truth.Value[a] != int.MaxValue ? p.Truth.Value[a] : 0;

    static readonly Bug[] FourWays =
    [
        new("正しい A*", p => p.Best),
        new("速い所を考えない（1 m に 1 秒）", p => p.Near),
        new("距離の 2 乗（m の 2 乗を、そのまま秒に）", p => a => (int)(Squared(p, a) * 1000)),
        new("距離の 2 乗（いちばん速い所の 0.5 秒を掛ける）", p => a => (int)(Squared(p, a) * 500)),
        new("単位: 見積もりだけミリ秒（1,000 倍）", p => a => p.Best(a) * 1000),
        new("単位: 見積もりだけ秒（1,000 分の 1）", p => a => p.Best(a) / 1000),
        new("丸め: 見積もりを、1 秒の単位に切り上げる", p => a => (p.Best(a) + 999) / 1000 * 1000),
        new("行き先が候補に入ったら止める", p => p.Best, StopWhenSeen: true),
        new("調べ直さない（見積もりは正しい）", p => p.Best, NeverAgain: true),
        new("調べ直さない（半分の点だけ、残りを知っている）", HalfKnown, NeverAgain: true),
        new("調べ直す　（半分の点だけ、残りを知っている）", HalfKnown),
        new("速い所を考えない + 調べ直さない", p => p.Near, NeverAgain: true),
    ];

    static readonly Bug[] EightWays =
    [
        new("正しい A*（ななめも数える見積もり）", p => p.Best),
        new("縦と横の合計で見積もる", p => p.Near),
        new("行き先が候補に入ったら止める", p => p.Best, StopWhenSeen: true),
    ];

    static IEnumerable<Problem> Problems(int maps, Func<int, Grid> make, bool diagonal = false, int firstSeed = 1)
    {
        for (int seed = firstSeed, made = 0; made < maps; seed++)
        {
            var grid = make(seed);
            var roads = grid.Roads(diagonal);
            if (grid.Ends(seed, roads) is not var (start, goal)) continue;      // 道がない地図は、引き直す
            made++;
            var near = grid.Remaining(goal, 10);
            Func<int, int> best = diagonal ? Octile : grid.Remaining(goal, grid.Fastest);
            yield return new(grid, roads, start, goal, seed, near, best);

            int Octile(int a)
            {
                int across = grid.Across(a, goal) / 100, up = grid.Up(a, goal) / 100;
                return 1414 * Math.Min(across, up) + 1000 * Math.Abs(across - up);
            }
        }
    }

    const int Maps = 5000;

    // 崩れ方ごとに、何 % の地図で外し、どのくらい余計に時間がかかるか
    public static void Breaks()
    {
        var grid = Grid.FromWarehouse();
        var roads = grid.Roads();
        int start = grid.At(Warehouse.Receiving), goal = grid.At(Warehouse.Shipping);
        var video = new Problem(grid, roads, start, goal, 1, grid.Remaining(goal, 10), grid.Remaining(goal, 5));
        Console.WriteLine("■ 動画の倉庫（荷受け口から出荷口。正しい答えは 22.0 秒）");
        foreach (var bug in FourWays)
        {
            var a = bug.Run(video);
            Console.WriteLine($"  {a.Time / 1000.0,5:F1} 秒  {(a.Path!.Length - 1) * 0.2,5:F1} m  調べた点 {a.Looked,5:N0}  … {bug.Name}");
        }
        Table("くじの倉庫（速い所と遅い所がある。上下左右の 4 方向）", FourWays, () => Problems(Maps, s => Grid.RandomWarehouse(s)));
        Table("くじの倉庫（どこも同じ速さ。4 方向）", FourWays, () => Problems(Maps, s => Grid.RandomWarehouse(s, sameSpeed: true)));
        Table("くじの倉庫（どこも同じ速さ。ななめも入れて 8 方向）", EightWays, () => Problems(Maps, s => Grid.RandomWarehouse(s, sameSpeed: true), diagonal: true));
    }

    static void Table(string title, Bug[] bugs, Func<IEnumerable<Problem>> problems)
    {
        Console.WriteLine($"■ {title}。地図 {Maps:N0} 枚");
        Console.WriteLine("   外した地図 | 余計にかかった時間: 全部の平均 / 外した地図の平均 / 最悪 | 調べた点の平均 | 見積もりを 0 にすると直る");
        foreach (var bug in bugs)
        {
            var more = new List<double>();
            double looked = 0;
            int cured = 0, worst = 0;
            foreach (var p in problems())
            {
                int right = Search.Ruler(p.Roads, p.Start, p.Goal).Time;
                var a = bug.Run(p);
                looked += a.Looked;
                more.Add(100.0 * a.Time / right - 100);
                if (more[^1] > 0 && more[^1] >= more.Max()) worst = p.Seed;
                if (a.Time != right && bug.RunWithoutEstimate(p).Time == right) cured++;
            }
            double[] wrong = [.. more.Where(m => m > 0)];
            Console.WriteLine($"  {wrong.Length,5:N0} 枚 {100.0 * wrong.Length / Maps,5:F1}% | {more.Average(),5:F1}% / {(wrong.Length > 0 ? wrong.Average() : 0),5:F1}% / {more.Max(),6:F1}% | "
                + $"{looked / Maps,5:F0} | {(wrong.Length == 0 ? "—" : $"{100.0 * cured / wrong.Length:F0}%"),4}  … {bug.Name}{(worst > 0 ? $"（最悪は種 {worst}）" : "")}");
        }
    }

    // 見積もりを 1〜5 倍にする
    public static void Weight()
    {
        var grid = Grid.FromWarehouse();
        var roads = grid.Roads();
        int start = grid.At(Warehouse.Receiving), goal = grid.At(Warehouse.Shipping);
        double[] weights = [1, 1.2, 1.5, 2, 3, 4, 5];
        Console.WriteLine("■ 動画の倉庫");
        foreach (double w in weights)
        {
            var a = Search.AStar(roads, start, goal, Times(grid.Remaining(goal, 5), w));
            Console.WriteLine($"  {w,3} 倍: {a.Time / 1000.0:F1} 秒（{a.Time / 22000.0:F2} 倍）  {(a.Path!.Length - 1) * 0.2:F1} m  調べた点 {a.Looked,5:N0}");
        }
        Console.WriteLine($"■ くじの倉庫 {Maps:N0} 枚（速い所と遅い所がある。4 方向）");
        Problem[] problems = [.. Problems(Maps, s => Grid.RandomWarehouse(s))];
        foreach (double w in weights)
        {
            var runs = problems.Select(p => (Right: Search.Ruler(p.Roads, p.Start, p.Goal).Time, Got: Search.AStar(p.Roads, p.Start, p.Goal, Times(p.Best, w)),
                Again: Search.Broken(p.Roads, p.Start, p.Goal, Times(p.Best, w), neverAgain: true))).ToList();
            Console.WriteLine($"  {w,3} 倍: 外した {100.0 * runs.Count(r => r.Got.Time > r.Right) / Maps,5:F1}%  平均 {runs.Average(r => (double)r.Got.Time / r.Right):F3} 倍  "
                + $"最悪 {runs.Max(r => (double)r.Got.Time / r.Right):F2} 倍  調べた点 {runs.Average(r => r.Got.Looked),4:F0}"
                + $"  （調べ直さない作りの最悪 {runs.Max(r => (double)r.Again.Time / r.Right):F2} 倍）");
        }
        Console.WriteLine("■ 同じ地図。もとの見積もりが「半分の点だけ、残りを知っている」（超えないが、隣との差が大きい）");
        foreach (double w in new[] { 1, 1.5, 2, 3 })
        {
            double again = 0, never = 0;
            foreach (var p in problems)
            {
                double right = Search.Ruler(p.Roads, p.Start, p.Goal).Time;
                again = Math.Max(again, Search.AStar(p.Roads, p.Start, p.Goal, Times(HalfKnown(p), w)).Time / right);
                never = Math.Max(never, Search.Broken(p.Roads, p.Start, p.Goal, Times(HalfKnown(p), w), neverAgain: true).Time / right);
            }
            Console.WriteLine($"  {w,3} 倍: 調べ直す作りの最悪 {again:F2} 倍、調べ直さない作りの最悪 {never:F2} 倍");
        }
        static Func<int, int> Times(Func<int, int> estimate, double w) => p => (int)(estimate(p) * w);
    }

    // 「答えが違えば A* の側、同じなら地図の側」の分け方を、崩してみる
    public static void Holes()
    {
        // 1. ものさしを、A* のコードの見積もりを 0 にして済ませたとき。止め方の誤りが、両方に入る
        int wrong = 0, same = 0, rulerWrong = 0;
        foreach (var p in Problems(Maps, s => Grid.RandomWarehouse(s)))
        {
            int right = Search.Ruler(p.Roads, p.Start, p.Goal).Time;
            int got = Search.Broken(p.Roads, p.Start, p.Goal, p.Best, stopWhenSeen: true).Time;
            int borrowed = Search.Broken(p.Roads, p.Start, p.Goal, _ => 0, stopWhenSeen: true).Time;
            if (borrowed != right) rulerWrong++;
            if (got == right) continue;
            wrong++;
            if (got == borrowed) same++;
        }
        Console.WriteLine($"■ 早く止める誤りを、ものさしも持っている（{Maps:N0} 枚）");
        Console.WriteLine($"  A* が外した {wrong}。そのうち、ものさしも同じ答えで「地図の側」に見えた {same}（{100.0 * same / wrong:F0}%）。ものさしが外した {rulerWrong}");

        // 2. 地図を作る所で、1 歩の時間を秒に丸めたとき。A* も、ものさしも、同じ地図を見る
        int lost = 0, agree = 0;
        double worst = 0;
        foreach (var p in Problems(Maps, s => Grid.RandomWarehouse(s)))
        {
            (int, int)[][] rounded = [.. p.Roads.Select(r => r.Select(q => (q.To, (q.Time + 500) / 1000 * 1000)).ToArray())];
            var got = Search.AStar(rounded, p.Start, p.Goal, p.Near);
            if (got.Time == Search.Ruler(rounded, p.Start, p.Goal).Time) agree++;
            double ratio = (double)Search.Add(p.Roads, got.Path!) / Search.Ruler(p.Roads, p.Start, p.Goal).Time;
            if (ratio > 1) lost++;
            worst = Math.Max(worst, ratio);
        }
        Console.WriteLine($"■ 地図を作る所で、1 歩の時間を 1 秒の単位に四捨五入した（0.5 秒が 1 秒になる。{Maps:N0} 枚）");
        Console.WriteLine($"  A* とものさしが同じ {agree}。丸める前の地図では、もっと早い道があった {lost}（{100.0 * lost / Maps:F1}%、最悪 {worst:F2} 倍）");

        // 3. 曲がる費用があるのに、点が場所だけのとき。A* の見積もりが正しくても、ものさしと食い違う
        int differ = 0, longer = 0, shorter = 0, aWrong = 0, rWrong = 0, sameButWrong = 0;
        foreach (var p in Problems(Maps, s => Grid.RandomWarehouse(s, sameSpeed: true)))
        {
            const int turn = 3000;
            int right = Turns.Right(p.Grid, p.Start, p.Goal, turn);
            int ruler = Turns.PlaceOnly(p.Grid, p.Start, p.Goal, turn, _ => 0), a = Turns.PlaceOnly(p.Grid, p.Start, p.Goal, turn, p.Best);
            if (ruler < right || a < right) throw new InvalidOperationException();
            if (ruler != a) differ++;
            if (a > ruler) longer++;
            if (a < ruler) shorter++;
            if (a != right) aWrong++;
            if (ruler != right) rWrong++;
            if (a == ruler && a != right) sameButWrong++;
        }
        Console.WriteLine($"■ 1 回曲がるたびに 3 秒。点は場所だけ（{Maps:N0} 枚。見積もりは正しい）");
        Console.WriteLine($"  A* とものさしが違った {differ}（A* が長い {longer}、A* が短い {shorter}）。本当の最短を外した: A* {aWrong}、ものさし {rWrong}、両方が同じ値で外した {sameButWrong}");
    }

    // 頼む文に入れるテスト。小さい地図を 1,000 枚作り、ものさしと比べる
    static int? FirstMiss(int maps, int[] speeds, Func<Problem, Answer> run, out int misses, int firstSeed = 1, bool diagonal = false)
    {
        int? first = null;
        misses = 0;
        int number = 0;
        foreach (var p in Problems(maps, s => Grid.Small(s, speeds), diagonal, firstSeed))
        {
            number++;
            if (run(p).Time == Search.Ruler(p.Roads, p.Start, p.Goal).Time) continue;
            misses++;
            first ??= number;
        }
        return first;
    }

    public static void Test()
    {
        foreach (var (title, speeds) in new[] { ("速い所（0.5 秒）、ふつう（1 秒）、遅い所（3 秒）を混ぜる", new[] { 5, 10, 30 }), ("ふつうと遅い所だけ。速い所を入れ忘れた", new[] { 10, 30 }) })
        {
            Console.WriteLine($"■ 8 × 8 の地図 1,000 枚。{title}");
            foreach (var bug in FourWays)
            {
                int? first = FirstMiss(1000, speeds, bug.Run, out int misses);
                Console.WriteLine($"  外した {misses,4} 枚  はじめて見つかったのは {(first is int f ? $"{f} 枚目" : "なし"),6}  … {bug.Name}");
            }
        }
        Console.WriteLine("■ 8 × 8 の地図 1,000 枚。どこも同じ速さで、ななめにも動ける");
        foreach (var bug in EightWays)
        {
            int? first = FirstMiss(1000, [10], bug.Run, out int misses, diagonal: true);
            Console.WriteLine($"  外した {misses,4} 枚  はじめて見つかったのは {(first is int f ? $"{f} 枚目" : "なし"),6}  … {bug.Name}");
        }
        Console.WriteLine("■ 100 枚のテストを、地図を替えて 100 回。1 枚も見つけられなかった回数");
        foreach (var bug in FourWays)
            Console.WriteLine($"  {Enumerable.Range(0, 100).Count(i => FirstMiss(100, [5, 10, 30], bug.Run, out _, 1 + i * 1000) == null),3} 回  … {bug.Name}");
    }

    // 別々に作ったものどうしの突き合わせ
    public static void Check()
    {
        int cases = 0, wrong = 0, noRoad = 0;
        foreach (var (make, diagonal) in new (Func<int, Grid>, bool)[] {
            (s => Grid.RandomWarehouse(s), false), (s => Grid.RandomWarehouse(s), true), (s => Grid.RandomWarehouse(s, sameSpeed: true), true),
            (s => Grid.Small(s, 5, 10, 30), false), (s => Grid.Small(s, 5, 10, 30), true) })
            for (int seed = 1; seed <= 1000; seed++)
            {
                var grid = make(seed);
                var roads = grid.Roads(diagonal);
                int[] open = [.. Enumerable.Range(0, grid.Open.Length).Where(p => grid.Open[p])];
                var dice = new Random(seed);
                int start = open[dice.Next(open.Length)], goal = open[dice.Next(open.Length)];
                int truth = Search.Repeat(roads, start)[goal];
                // ななめがあるときは、横と縦の大きいほうだけを使う。どちらも、本当の残りを超えない
                int fastest = grid.Fastest;
                Func<int, int> estimate = diagonal ? p => Math.Max(grid.Across(p, goal), grid.Up(p, goal)) * fastest : grid.Remaining(goal, fastest);
                cases++;
                if (truth == int.MaxValue) noRoad++;
                foreach (var a in new[] { Search.Ruler(roads, start, goal), Search.AStar(roads, start, goal, estimate),
                    Search.AStar(roads, start, goal, _ => 0), Search.Broken(roads, start, goal, estimate) })
                    if (a.Time != truth || a.Path != null && Search.Add(roads, a.Path) != truth) wrong++;
                if (Search.DropsTooMuch(roads, goal, estimate) != 0) wrong++;
            }
        Console.WriteLine($"ものさし・A*・見積もり 0 の A*・崩していない Broken を、くり返し直す答えと比べた: {cases:N0} 問（うち、道なし {noRoad}）");
        Console.WriteLine($"食い違い: {wrong}");
    }

    // 隣を並べる順を 24 通りに替えたときの、調べた点の数。時間は変わらない
    public static void Ties()
    {
        var grid = Grid.FromWarehouse();
        var roads = grid.Roads();
        int start = grid.At(Warehouse.Receiving), goal = grid.At(Warehouse.Shipping);
        int[] ways = [1, -1, grid.Columns, -grid.Columns];
        var orders = from a in ways from b in ways from c in ways from d in ways where new[] { a, b, c, d }.Distinct().Count() == 4 select new[] { a, b, c, d };
        var all = orders.Select(o => roads.Select((r, p) => r.OrderBy(q => Array.IndexOf(o, q.To - p)).ToArray()).ToArray()).ToList();
        foreach (var (name, run) in new (string, Func<(int, int)[][], Answer>)[] {
            ("ものさし", r => Search.Ruler(r, start, goal)),
            ("1 m に 0.5 秒の A*", r => Search.AStar(r, start, goal, grid.Remaining(goal, 5))),
            ("1 m に 1 秒の A*", r => Search.AStar(r, start, goal, grid.Remaining(goal, 10))) })
        {
            var answers = all.Select(run).ToList();
            Console.WriteLine($"  {name}: {answers.Min(a => a.Time) / 1000.0:F1}〜{answers.Max(a => a.Time) / 1000.0:F1} 秒、調べた点 {answers.Min(a => a.Looked):N0}〜{answers.Max(a => a.Looked):N0}");
        }
    }

    public static void TimeTest()
    {
        FirstMiss(200, [5, 10, 30], FourWays[0].Run, out _);        // 先に動かして、コンパイルの時間を除く
        long start = Stopwatch.GetTimestamp();
        FirstMiss(1000, [5, 10, 30], p => Search.AStar(p.Roads, p.Start, p.Goal, p.Best), out int misses);
        Console.WriteLine($"8 × 8 の地図 1,000 枚を、ものさしと比べる: {Stopwatch.GetElapsedTime(start).TotalMilliseconds:F0} ms（外した {misses} 枚）");

        var grid = Grid.FromWarehouse();
        var roads = grid.Roads();
        int from = grid.At(Warehouse.Receiving), to = grid.At(Warehouse.Shipping);
        foreach (var (name, run) in new (string, Func<Answer>)[] {
            ("ものさし", () => Search.Ruler(roads, from, to)),
            ("A* 1 倍", () => Search.AStar(roads, from, to, grid.Remaining(to, 5))),
            ("A* 2 倍", () => Search.AStar(roads, from, to, grid.Remaining(to, 10))) })
        {
            for (int i = 0; i < 50; i++) run();
            double[] ms = [.. Enumerable.Range(0, 200).Select(_ => { long t = Stopwatch.GetTimestamp(); run(); return Stopwatch.GetElapsedTime(t).TotalMilliseconds; }).Order()];
            Console.WriteLine($"動画の倉庫、{name}: 中央 {ms[100]:F2} ms、最大 {ms[^1]:F2} ms（200 回）");
        }
    }
}

// 曲がるたびに時間がかかるとき。点を「場所」だけにすると、どちらから来たかを忘れる
static class Turns
{
    static (int Way, int To)[] Next(Grid grid, (int To, int Time)[][] roads, int p) =>
        [.. roads[p].Select(r => (r.To - p == 1 ? 0 : r.To - p == -1 ? 1 : r.To > p ? 2 : 3, r.To))];

    // 点は場所だけ。いちばん早く着いたときの向きを、1 つだけ覚える
    public static int PlaceOnly(Grid grid, int start, int goal, int turn, Func<int, int> estimate)
    {
        var roads = grid.Roads();
        int[] soFar = Search.Fill(roads.Length, int.MaxValue), way = Search.Fill(roads.Length, -1);
        var candidates = new PriorityQueue<(int Point, int Time), int>();
        soFar[start] = 0;
        candidates.Enqueue((start, 0), estimate(start));
        while (candidates.TryDequeue(out var here, out _))
        {
            if (here.Time > soFar[here.Point]) continue;
            if (here.Point == goal) return here.Time;
            foreach (var (w, next) in Next(grid, roads, here.Point))
            {
                int arrive = here.Time + 1000 + (way[here.Point] >= 0 && way[here.Point] != w ? turn : 0);
                if (arrive >= soFar[next]) continue;
                (soFar[next], way[next]) = (arrive, w);
                candidates.Enqueue((next, arrive), arrive + estimate(next));
            }
        }
        return int.MaxValue;
    }

    // 正しい答え。点を「場所と向き」の組にして、くり返し直す
    public static int Right(Grid grid, int start, int goal, int turn)
    {
        var roads = grid.Roads();
        var both = new (int, int)[roads.Length * 4 + 1][];
        for (int p = 0; p < roads.Length; p++)
            for (int w = 0; w < 4; w++)
                both[p * 4 + w] = [.. Next(grid, roads, p).Select(n => (n.To * 4 + n.Way, 1000 + (n.Way == w ? 0 : turn)))];
        both[^1] = [.. Next(grid, roads, start).Select(n => (n.To * 4 + n.Way, 1000))];
        int[] best = Search.Repeat(both, roads.Length * 4);
        return Enumerable.Range(0, 4).Min(w => best[goal * 4 + w]);
    }
}
