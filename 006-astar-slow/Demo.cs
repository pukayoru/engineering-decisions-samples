static class Demo
{
    public static readonly (int Across, int Up)[] Sizes = [(1, 1), (2, 3), (4, 6), (8, 12)];

    // 直す順。上から 1 か所ずつ直していく
    public static readonly (string Name, Func<Floor, int, int, Answer> Run)[] Fixes =
    [
        ("はじめ: 毎回並べ替え、済みは List、何度も入れる", (f, a, b) => Search.Find(f, a, b, SortEveryTime.New(), DoneList.New(), false)),
        ("直し 1: 候補を PriorityQueue に",                 (f, a, b) => Search.Find(f, a, b, Heap.New(), DoneList.New(), false)),
        ("直し 2: 済みを、点ごとの印に",                    (f, a, b) => Search.Find(f, a, b, Heap.New(), new Marks(f.Count), false)),
        ("直し 3: 前より早いときだけ、候補に入れる",        (f, a, b) => Search.Find(f, a, b, Heap.New(), new Marks(f.Count), true)),
    ];

    // 組み合わせを全部。どの誤りが、どれだけ効いているか
    public static readonly (string Name, Func<Floor, int, int, Answer> Run)[] Mixes =
    [
        ("並べ替え      + List     + 何度も", (f, a, b) => Search.Find(f, a, b, SortEveryTime.New(), DoneList.New(), false)),
        ("並べ替え      + List     + 早い時だけ", (f, a, b) => Search.Find(f, a, b, SortEveryTime.New(), DoneList.New(), true)),
        ("並べ替え      + 印       + 何度も", (f, a, b) => Search.Find(f, a, b, SortEveryTime.New(), new Marks(f.Count), false)),
        ("並べ替え      + 印       + 早い時だけ", (f, a, b) => Search.Find(f, a, b, SortEveryTime.New(), new Marks(f.Count), true)),
        ("端から探す    + List     + 何度も", (f, a, b) => Search.Find(f, a, b, ScanEveryTime.New(), DoneList.New(), false)),
        ("端から探す    + 印       + 早い時だけ", (f, a, b) => Search.Find(f, a, b, ScanEveryTime.New(), new Marks(f.Count), true)),
        ("PriorityQueue + List     + 何度も", (f, a, b) => Search.Find(f, a, b, Heap.New(), DoneList.New(), false)),
        ("PriorityQueue + List     + 早い時だけ", (f, a, b) => Search.Find(f, a, b, Heap.New(), DoneList.New(), true)),
        ("PriorityQueue + HashSet  + 早い時だけ", (f, a, b) => Search.Find(f, a, b, Heap.New(), DoneSet.New(), true)),
        ("PriorityQueue + 印       + 何度も", (f, a, b) => Search.Find(f, a, b, Heap.New(), new Marks(f.Count), false)),
        ("PriorityQueue + 印       + 早い時だけ", (f, a, b) => Search.Find(f, a, b, Heap.New(), new Marks(f.Count), true)),
    ];

    static string Seconds(int milliseconds) => milliseconds < 0 ? "道なし" : $"{milliseconds / 1000.0:N1} 秒";

    // 大きさごとの、点の数と、いちばん遠い行き先での調べ方
    public static void Grow()
    {
        Console.WriteLine("荷受け口（左下の区画）→ 出荷口（右上の区画）。正しい作り");
        foreach (var (across, up) in Sizes)
        {
            var big = new BigWarehouse(across, up);
            var (start, goal) = big.FarTrip;
            var a = Search.Good(big.Floor, start, goal);
            Console.WriteLine($"  {across * 24,3} m × {up * 14,3} m  マス {big.Columns} × {big.Rows} = {big.MsPerCm.Length,7:N0}  通れる {big.MsPerCm.Count(c => c > 0),7:N0}"
                + $"  棚 {across * up * 4,3}  道 {(a.Route.Length - 1) * 0.2,6:N1} m {Seconds(a.Milliseconds),8}  調べた点 {a.Looked,7:N0}  候補の最大 {a.MostWaiting,5:N0}");
        }
    }

    // 直しても、答えが変わらないこと
    public static void Fix()
    {
        var big = new BigWarehouse(2, 3);
        var (start, goal) = big.FarTrip;
        Console.WriteLine($"48 m × 42 m（{big.Columns} × {big.Rows} マス）、荷受け口 → いちばん遠い出荷口");
        foreach (var (name, run) in Fixes)
        {
            var a = run(big.Floor, start, goal);
            Console.WriteLine($"  道 {Seconds(a.Milliseconds)}  調べた点 {a.Looked,6:N0}  候補に入れた回数 {a.Added,6:N0}  候補の最大 {a.MostWaiting,5:N0}  … {name}");
        }
    }

    // 「<」を「<=」にすると、同じ早さの行き方の数だけ、同じ点を調べ直す
    public static void Equal()
    {
        Console.WriteLine("何もない 4 × 4 マス。左上から、全部のマスを調べる。マスごとの、調べた回数");
        foreach (bool orEqual in new[] { false, true })
        {
            var times = new int[16];
            Other.NoMarks(Empty(4), 0, -1, orEqual, times: times);
            Console.WriteLine($"  「{(orEqual ? "<=" : "<")}」  合計 {times.Sum()} 回");
            foreach (int[] row in times.Chunk(4)) Console.WriteLine("    " + string.Concat(row.Select(t => $"{t,4}")));
        }
        Console.WriteLine("マスを増やすと");
        foreach (int n in new[] { 4, 6, 8, 10, 12, 14 })
            Console.WriteLine($"  {n,2} × {n,-2}  「<」 {Other.NoMarks(Empty(n), 0, -1, false).Looked,4:N0} 回   「<=」 {Other.NoMarks(Empty(n), 0, -1, true).Looked,12:N0} 回");

        Console.WriteLine("倉庫（荷受け口 → いちばん遠い出荷口。A*）");
        foreach (var (across, up) in new[] { (1, 1), (2, 3) })
        {
            var big = new BigWarehouse(across, up);
            var (start, goal) = big.FarTrip;
            var less = Other.NoMarks(big.Floor, start, goal, false);
            var orEqual = Other.NoMarks(big.Floor, start, goal, true, giveUp: 20_000_000);
            Console.WriteLine($"  {big.Columns} × {big.Rows}  「<」 {less.Looked:N0} 回で {Seconds(less.Milliseconds)}   「<=」 "
                + (orEqual.Milliseconds < 0 ? $"{orEqual.Looked:N0} 回調べても終わらないので、止めた" : $"{orEqual.Looked:N0} 回で {Seconds(orEqual.Milliseconds)}")
                + $"   いちばん早い道は {Other.EqualWays(big.Floor, start, goal):0.0E+0} 通り");
        }

        static Floor Empty(int n)
        {
            var cells = new byte[n * n];
            Array.Fill(cells, (byte)10);
            return new(n, n, 20, cells);
        }
    }

    // マスの大きさを変える
    public static void Cells()
    {
        foreach (int cm in new[] { 10, 20, 40, 50 })
        {
            var big = new BigWarehouse(2, 3, cm);
            var (start, goal) = big.FarTrip;
            var a = Search.Good(big.Floor, start, goal);
            int[] region = Other.Regions(big.Floor);
            bool aisle = region[big.InsideAisle(1, 2)] == region[start];
            Console.WriteLine($"  {cm} cm  マス {big.Floor.Count,7:N0}  調べた点 {a.Looked,6:N0}  道 {Seconds(a.Milliseconds)}  細い通路 {(aisle ? "あり" : "消えた")}");
        }
    }

    // 行けない行き先
    public static void Closed()
    {
        var near = new BigWarehouse(2, 3);
        var nearShut = new BigWarehouse(2, 3, 20, BigWarehouse.BoxesAtAisle(0, 0));
        Console.WriteLine($"240 × 210、同じ区画の細い通路まで: 荷物なし 調べた点 {Search.Good(near.Floor, near.FarTrip.Start, near.InsideAisle(0, 0)).Looked:N0}"
            + $"   荷物あり 調べた点 {Search.Good(nearShut.Floor, near.FarTrip.Start, near.InsideAisle(0, 0)).Looked:N0}");
        Console.WriteLine("いちばん遠い区画の細い通路まで");
        foreach (var (across, up) in Sizes)
        {
            var open = new BigWarehouse(across, up);
            var shut = new BigWarehouse(across, up, 20, BigWarehouse.BoxesAtAisle(across - 1, up - 1));
            int start = open.FarTrip.Start, goal = open.InsideAisle(across - 1, up - 1);
            var a = Search.Good(open.Floor, start, goal);
            var b = Search.Good(shut.Floor, start, goal);
            int[] region = Other.Regions(shut.Floor);
            Console.WriteLine($"  {open.Columns,3} × {open.Rows,-3}  荷物なし {Seconds(a.Milliseconds),8}、調べた点 {a.Looked,7:N0}   荷物あり {Seconds(b.Milliseconds)}、調べた点 {b.Looked,7:N0}"
                + $"（通れるマス {shut.MsPerCm.Count(c => c > 0):N0}）   番号: 荷受け口 {region[start]}、行き先 {region[goal]}、番号の数 {region.Max()}");
        }
    }

    // 見積もりを重くする
    public static void Weight()
    {
        var big = new BigWarehouse(2, 3);
        var (start, goal) = big.FarTrip;
        Console.WriteLine($"{big.Columns} × {big.Rows}、荷受け口 → いちばん遠い出荷口");
        foreach (double w in Weights)
        {
            var a = Search.Good(big.Floor, start, goal, w);
            Console.WriteLine($"  {w,3} 倍  道 {Seconds(a.Milliseconds)}  調べた点 {a.Looked,6:N0}");
        }

        Console.WriteLine("同じ倉庫で、荷受け口から、くじで選んだ行き先 1,000 か所（種 1）");
        int[] goals = big.RandomGoals(1, 1000);
        var one = goals.Select(g => Search.Good(big.Floor, start, g)).ToArray();
        foreach (double w in Weights)
        {
            var many = goals.Select(g => Search.Good(big.Floor, start, g, w)).ToArray();
            double[] longer = [.. many.Zip(one, (m, o) => o.Milliseconds == 0 ? 1 : (double)m.Milliseconds / o.Milliseconds)];
            double[] looked = [.. many.Zip(one, (m, o) => (double)m.Looked / o.Looked)];
            Console.WriteLine($"  {w,3} 倍  道の時間: 平均 {longer.Average():F2} 倍、最悪 {longer.Max():F2} 倍   調べた点: 合計で {(double)many.Sum(m => (long)m.Looked) / one.Sum(o => (long)o.Looked):F2} 倍、"
                + $"いちばん増えた行き先で {looked.Max():F2} 倍、増えた行き先 {looked.Count(r => r > 1)}");
        }

        var (hall, from, to) = Other.DeadEndHall();
        Console.WriteLine($"行き止まりの作業場（{hall.Columns} × {hall.Rows}）");
        foreach (double w in Weights)
        {
            var a = Search.Good(hall, from, to, w);
            Console.WriteLine($"  {w,3} 倍  道 {Seconds(a.Milliseconds)}  調べた点 {a.Looked,6:N0}");
        }

        const int maps = 2000;
        Console.WriteLine($"くじで作った 40 × 40 の地図 {maps:N0} 枚（2 割が壁。マスごとの速さは 3 通りからくじ）のうち、道のあるもの");
        foreach (double w in Weights[1..])
        {
            int count = 0, more = 0;
            double most = 0, longest = 0;
            for (int seed = 1; seed <= maps; seed++)
            {
                var floor = Other.RandomFloor(seed, 40, 40, 0.2);
                var plain = Search.Good(floor, 0, floor.Count - 1);
                if (plain.Milliseconds < 0) continue;
                var heavy = Search.Good(floor, 0, floor.Count - 1, w);
                count++;
                if (heavy.Looked > plain.Looked) more++;
                most = Math.Max(most, (double)heavy.Looked / plain.Looked);
                longest = Math.Max(longest, (double)heavy.Milliseconds / plain.Milliseconds);
            }
            Console.WriteLine($"  {w,3} 倍  {count:N0} 枚のうち、調べた点が増えた {more} 枚（最大 {most:F2} 倍）   道の時間は最悪 {longest:F2} 倍");
        }
    }

    public static readonly double[] Weights = [1, 1.5, 2, 3, 5];
}
