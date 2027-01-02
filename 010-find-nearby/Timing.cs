// 時間の計測。どれも 1 スレッド
static class Timing
{
    const float R = Maps.Notify;
    const double Frame = 1000 / 60.0;      // 1 秒に 60 回描くときの、1 回ぶん（ミリ秒）

    // 店のほう。1 回だけ探す
    public static void Shops()
    {
        var shops = Maps.ShopPlaces();
        var from = Maps.Askers(200, clustered: true);
        double Each(Func<Point, long> ask) => Clock.Median(11, () => from.Sum(ask)) / from.Length;
        Console.WriteLine("10 万の店から（1 回ぶん、ミリ秒。200 か所から探した平均の、11 回の中央値）");
        Console.WriteLine($"  近い 1 つ。総当たり                          {Each(q => Brute.Nearest(shops, q.X, q.Y)):F3}");
        Console.WriteLine($"  500 m 以内の数。総当たり                     {Each(q => Brute.Within(shops, q.X, q.Y, 500)):F3}");
        Console.WriteLine($"  近い 10 件。近い順に全部並べて、先頭を取る   {Each(q => Ten.SortAll(shops, q)[9]):F2}");
        Console.WriteLine($"  近い 10 件。OrderBy と Take                  {Each(q => Ten.OrderByTake(shops, q)[9]):F2}");
        Console.WriteLine($"  近い 10 件。いまの 10 件だけを持って、1 周   {Each(q => Ten.KeepTen(shops, q)[9]):F3}");
        Console.WriteLine($"  木を作る                                     {Clock.Median(11, () => new Tree(shops).Nearest(0, 0)):F2}");
        var tree = new Tree(shops);
        Console.WriteLine($"  近い 1 つ。作ってある木                      {Each(q => tree.Nearest(q.X, q.Y)):F5}");
    }

    // 人のほう。全員が少しずつ動き、毎回、全員ぶんを探す
    static (string Name, Func<Maps.Walkers, Action> Make)[] Ways =>
    [
        ("総当たり", w => () => Sum(Brute.Everyone(w.Now, R))),
        ("組を 1 回だけ", w => () => Sum(Brute.EveryPairOnce(w.Now, R))),
        ("格子", w => { var grid = new Grid(w.Now, R, Town.Size); return () => { grid.Rebuild(w.Now); foreach (var p in w.Now) found += grid.Within(p.X, p.Y, R); }; }),
        ("木", w => { var tree = new Tree(w.Now); return () => { tree.Rebuild(w.Now); foreach (var p in w.Now) found += tree.Within(p.X, p.Y, R); }; }),
    ];
    static long found;
    static void Sum(int[] counts) { foreach (int n in counts) found += n; }

    // runs 回動かした中央値。動かす時間は入れない
    static double Moving(int count, bool clustered, int runs, Func<Maps.Walkers, Action> make)
    {
        var walkers = new Maps.Walkers(count, clustered);
        var ask = make(walkers);
        ask();
        var times = new double[runs];
        for (int i = 0; i < runs; i++) { walkers.Move(); times[i] = Clock.Once(() => { ask(); return found; }); }
        return times.Order().ElementAt(runs / 2);
    }

    public static void People()
    {
        Console.WriteLine($"全員が、{R} m 以内の人を探す（1 回ぶん、ミリ秒。人は毎回動く。格子と木は、作り直す時間を含む。中央値）");
        foreach (bool clustered in new[] { true, false })
            foreach (int count in new[] { 100, 300, 1_000, 3_000, 10_000, 30_000, 100_000 })
            {
                string line = $"  {(clustered ? "駅前に集まる" : "ばらばら　　")} {count,7:N0} 人:";
                foreach (var (name, make) in Ways)
                    line += count > 10_000 && name is "総当たり" or "組を 1 回だけ" && count > 10_000 ? $"  {name} {"–",7}" : $"  {name} {Moving(count, clustered, count <= 1_000 ? 101 : count <= 10_000 ? 15 : 7, make),7:F3}";
                double grid = Moving(count, clustered, 15, w => { var g = new Grid(w.Now, R, Town.Size); return () => g.Rebuild(w.Now); });
                double tree = Moving(count, clustered, 15, w => { var t = new Tree(w.Now); return () => t.Rebuild(w.Now); });
                double fresh = Moving(count, clustered, 15, w => () => new Tree(w.Now));
                Console.WriteLine($"{line}  作り直しだけ: 格子 {grid:F3}  木 {tree:F3}（はじめから作ると {fresh:F3}）");
            }
    }

    // 線で結ぶために、近くにいる 2 人の一覧を作る。同じ 2 人は 1 回だけ
    static Action GridPairs(Maps.Walkers w)
    {
        var grid = new Grid(w.Now, R, Town.Size);
        var pairs = new List<(int A, int B)>();
        return () => { grid.Rebuild(w.Now); grid.Pairs(R, pairs); found += pairs.Count; };
    }

    static Action BrutePairs(Maps.Walkers w)
    {
        var pairs = new List<(int A, int B)>();
        return () => { Brute.Pairs(w.Now, R, pairs); found += pairs.Count; };
    }

    public static void Pairs()
    {
        Console.WriteLine($"{R} m 以内にいる 2 人の一覧を作る（1 回ぶん、ミリ秒。人は毎回動く。格子は、作り直す時間を含む。中央値）");
        foreach (bool clustered in new[] { true, false })
            foreach (int count in new[] { 1_000, 3_000, 10_000, 30_000, 100_000 })
            {
                var pairs = new List<(int A, int B)>();
                new Grid(Maps.People(count, clustered), R, Town.Size).Pairs(R, pairs);
                int runs = count <= 1_000 ? 101 : count <= 10_000 ? 15 : 7;
                string brute = count > 10_000 ? "–" : $"{Moving(count, clustered, runs, BrutePairs):F3}";
                Console.WriteLine($"  {(clustered ? "駅前に集まる" : "ばらばら　　")} {count,7:N0} 人:  総当たり {brute,7}  格子 {Moving(count, clustered, runs, GridPairs),7:F3}  線 {pairs.Count:N0} 本");
            }
    }

    // 16.7 ミリ秒に収まる人数
    public static void Limit()
    {
        Console.WriteLine($"1 回 {Frame:F1} ミリ秒に収まる、いちばん多い人数（5% きざみ。中央値で見る）");
        foreach (bool clustered in new[] { true, false })
            foreach (var (name, make) in Ways.Append(("格子で、2 人の一覧まで作る", GridPairs)))
            {
                int low = 0, high = 160;      // 人数は 100 × 1.05 の step 乗
                while (high - low > 1)
                {
                    int middle = (low + high) / 2;
                    if (Moving(At(middle), clustered, 9, make) <= Frame) low = middle; else high = middle;
                }
                Console.WriteLine($"  {(clustered ? "駅前に集まる" : "ばらばら　　")} {name}: 約 {At(low):N0} 人");
            }
        static int At(int step) => (int)(100 * Math.Pow(1.05, step));
    }

    public static void Cells()
    {
        Console.WriteLine("1 万人が、50 m 以内の人を探すとき。マスの大きさごと（1 回ぶん、ミリ秒。作り直す時間を含む。31 回の中央値）");
        foreach (float size in Demo.CellSizes)
        {
            string line = $"  {size,6} m";
            foreach (bool clustered in new[] { false, true })
                line += $"  {(clustered ? "駅前に集まる" : "ばらばら")} {Moving(10_000, clustered, 31, w => { var g = new Grid(w.Now, size, Town.Size); return () => { g.Rebuild(w.Now); foreach (var p in w.Now) found += g.Within(p.X, p.Y, R); }; }),6:F2}";
            Console.WriteLine(line);
        }
    }

    // 近い 1 つを、たくさん探すとき
    public static void Nearest()
    {
        var shops = Maps.ShopPlaces();
        var tree = new Tree(shops);
        foreach (bool clustered in new[] { true, false })
        {
            var from = Maps.Askers(10_000, clustered);
            double All(Func<float, float, int> nearest) => Clock.Median(7, () => { long sum = 0; foreach (var q in from) sum += nearest(q.X, q.Y); return sum; });
            Console.WriteLine($"10 万の店から近い 1 つを、1 万か所ぶん（{(clustered ? "駅のまわりに多い" : "町のどこからでも")}。ミリ秒。作る時間は別）");
            Console.WriteLine($"  総当たり {Clock.Median(3, () => from.Take(1_000).Sum(q => (long)Brute.Nearest(shops, q.X, q.Y))) * 10:F0}（1,000 か所を測って 10 倍）  木 {All(tree.Nearest):F2}  格子 {string.Join("、", new[] { 12.5f, 25, 50, 100, 200 }.Select(size => $"{size} m {All(new Grid(shops, size, Town.Size).Nearest):F2}"))}");
        }
        var buildings = Sized.Buildings();
        Console.WriteLine($"2 万の建物から、壁までが近い 1 つ。総当たり 1 回 {Clock.Median(5, () => Maps.Askers(200, true).Sum(q => (long)Sized.Nearest(buildings, q))) / 200:F3}");
    }
}

// 近い 10 件の、3 つの取り方。どれも、近い順の番号を返す
static class Ten
{
    public static int[] SortAll(Point[] all, Point me)
    {
        var far = new float[all.Length];
        var ids = new int[all.Length];
        for (int i = 0; i < all.Length; i++) (far[i], ids[i]) = (Brute.Distance2(all[i], me.X, me.Y), i);
        Array.Sort(far, ids);
        return ids[..10];
    }

    public static int[] OrderByTake(Point[] all, Point me) =>
        [.. Enumerable.Range(0, all.Length).OrderBy(i => Brute.Distance2(all[i], me.X, me.Y)).Take(10)];

    // PriorityQueue の先頭に、いまの 10 件の中でいちばん遠いものを置く
    public static int[] KeepTen(Point[] all, Point me)
    {
        var ten = new PriorityQueue<int, float>();
        float worst = float.MaxValue;
        for (int i = 0; i < all.Length; i++)
        {
            float d = Brute.Distance2(all[i], me.X, me.Y);
            if (ten.Count == 10 && d >= worst) continue;
            if (ten.Count < 10) ten.Enqueue(i, -d); else ten.EnqueueDequeue(i, -d);
            if (ten.Count == 10 && ten.TryPeek(out _, out float top)) worst = -top;
        }
        var ids = new int[10];
        for (int k = 9; k >= 0; k--) ids[k] = ten.Dequeue();
        return ids;
    }
}
