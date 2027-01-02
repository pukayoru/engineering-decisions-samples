using System.Diagnostics;

public static class Measure
{
    public const int Max = 8, RMax = 16;        // 1 つの箱に入れる数。R 木だけ多い
    const int Times = 2_000;                    // 探す回数。1 回ごとに場所を変える

    public static int[] All(Box[] things) => [.. Enumerable.Range(0, things.Length)];
    static Node Quad(Box[] t) => Trees.Quad(t, All(t), Things.Area, Max, b => b.Quarters());
    static Node Kd(Box[] t) => Trees.Kd(t, All(t), Things.Area, Max);
    static Node Bvh(Box[] t) => Trees.Bvh(t, All(t), Max);
    static Node R(Box[] t) => Trees.R(t, All(t), RMax);

    public static readonly (string Name, Func<Box[], Node> Make)[] ForPoints = [("四分木", Quad), ("k-d 木", Kd), ("BVH", Bvh), ("R 木", R)];
    // R 木と、いちばん先の箱の大きさをそろえた BVH
    static readonly (string Name, Func<Box[], Node> Make) Bvh16 = ("BVH（1 つの箱に 16 まで）", t => Trees.Bvh(t, All(t), RMax));

    public static readonly (string Name, Func<Box[], Node> Make)[] ForSizes =
    [
        ("四分木（またぐものを上に残す）", t => Trees.QuadKeep(t, All(t), Things.Area, Max)),
        ("四分木（かかる箱の全部に入れる）", t => Trees.QuadAll(t, All(t), Things.Area, Max)),
        ("四分木（箱に余白を付ける）", t => Trees.QuadLoose(t, All(t), Things.Area, Max)),
        ("四分木（余白を付けて分け、箱を中身にぴったりに直す）", t => { Node q = Trees.QuadLoose(t, All(t), Things.Area, Max); Trees.Refit(q, t); return q; }),
        ("k-d 木（かかる側の全部に入れる）", t => Trees.KdAll(t, All(t), Things.Area, Max)),
        ("BVH", Bvh), ("R 木", R), Bvh16,
    ];

    static void Print(string name, Box[] things, Node tree, Spot[] spots)
    {
        var search = new Search(things);
        double opened = 0, compared = 0, looked = 0;
        var most = new List<int>();
        foreach (Spot s in spots) { search.Near(tree, s); opened += search.Opened; compared += search.Compared; looked += search.Looked; most.Add(search.Looked); }
        most.Sort();
        Console.WriteLine($"  深さ {tree.Depth,3}  開けた箱 {opened / spots.Length,6:F1}  距離を比べた箱 {compared / spots.Length,6:F1}  " +
            $"調べたもの 平均 {looked / spots.Length,6:F1} / まん中 {most[spots.Length / 2],4} / 最多 {most[^1],5:N0}  {name}");
    }

    // 店 10 万件から、いちばん近い 1 つ
    public static void Shops()
    {
        Box[] shops = Things.Shops(), even = Things.Even(shops.Length);
        foreach (var (name, things, spots) in new[]
        {
            ("店 10 万件（駅のまわりに集まる）。町のどこかから", shops, Things.Spots(Times, even: true)),
            ("同じ店。駅のまわりが多い場所から", shops, Things.Spots(Times, even: false)),
            ("町に均等に散らした 10 万件。町のどこかから", even, Things.Spots(Times, even: true)),
        })
        {
            Console.WriteLine($"■ {name}（{Times:N0} 回）");
            foreach (var (tree, make) in ForPoints) Print(tree, things, make(things), spots);
            if (things != shops || spots[0] != Things.Spots(1, even: true)[0]) continue;
            Print(Bvh16.Name, things, Bvh16.Make(things), spots);
            Print("R 木（1 つの箱に 8 まで）", things, Trees.R(things, All(things), Max), spots);
        }
        Console.WriteLine($"■ 500 m 四方の範囲に入る店を全部（{Times:N0} 回。1 回の平均）");
        Box[] areas = [.. Things.Spots(Times, even: true).Select(s => Box.At(s.X, s.Y).Wider(250))];
        var search = new Search(shops);
        foreach (var (tree, make) in ForPoints.Append(Bvh16))
        {
            Node root = make(shops);
            double opened = 0, looked = 0, found = 0;
            foreach (Box a in areas) { found += search.Inside(root, a).Count; opened += search.Opened; looked += search.Looked; }
            Console.WriteLine($"  開けた箱 {opened / Times,6:F1}  調べたもの {looked / Times,6:F1}  入っていた店 {found / Times,6:F1}  {tree}");
        }
    }

    // 建物 2 万。大きさのあるもの
    public static void Buildings()
    {
        Spot[] spots = Things.Spots(Times, even: true);
        foreach (int longs in new[] { 0, 200 })
        {
            Box[] things = Things.Buildings(20_000, longs);
            Console.WriteLine($"■ 建物 2 万。うち細長いもの {things.Count(b => b.Longest >= 200):N0}（{Times:N0} 回）");
            foreach (var (name, make) in ForSizes)
            {
                Node tree = make(things);
                Print(name, things, tree, spots);
                int stored = tree.All().Sum(n => n.Items.Count);
                if (name.Contains("残す")) Console.WriteLine($"        いちばん上の箱に残ったもの {tree.Items.Count}（うち細長いもの {tree.Items.Count(i => things[i].Longest >= 200)}）。" +
                    $"枝分かれのある箱に残ったもの 全部で {tree.All().Where(n => n.Kids.Count > 0).Sum(n => n.Items.Count):N0}");
                if (stored > things.Length) Console.WriteLine($"        入れた数の合計 {stored:N0}（{stored / (double)things.Length:F1} 倍）。{Twice(things, tree)}");
            }
        }
    }

    // 全部に入れる作りで、500 m 四方の範囲に入るものを出すと、同じものが何度も出る
    static string Twice(Box[] things, Node tree)
    {
        var search = new Search(things);
        var found = Things.Spots(Times, even: true).Select(s => search.Inside(tree, Box.At(s.X, s.Y).Wider(250))).ToArray();
        return $"500 m 四方の範囲: 出てきた数 {found.Average(f => f.Count):F1}、本当の数 {found.Average(f => f.Distinct().Count()):F1}";
    }

    // 同じ場所に何店もあると、いくら切っても分かれない。「これより小さい箱は切らない」で止まる
    public static void Same()
    {
        Box[] shops = Things.Shops()[..1000];
        foreach (int same in new[] { 8, 9 })
        {
            Box[] things = [.. shops, .. Enumerable.Repeat(Box.At(8700.5f, 1300.5f), same)];
            Node tree = Quad(things);
            Node last = tree.All().OrderBy(n => n.Box.Longest).First();
            Console.WriteLine($"  同じ場所に {same} 店（1 つの箱に {Max} まで）: 深さ {tree.Depth}、いちばん小さい箱の幅 {last.Box.Longest:F2} m、その中の店 {last.Items.Count}");
        }
    }

    // 点の店に、細長いものを混ぜる
    public static void Longs()
    {
        Box[] all = Things.Buildings(20_000, 200);
        Spot[] spots = Things.Spots(Times, even: true);
        Box[] things = [.. all.Select((b, i) => i < 200 ? b : Box.At(b.MidX, b.MidY))];
        foreach (var (title, list) in new[] { ("点の店 19,800 だけ", things[200..]), ("そこに、細長いもの 200 を足す", things) })
        {
            Console.WriteLine($"■ {title}（{Times:N0} 回）");
            foreach (var (name, make) in ForSizes) Print(name, list, make(list), spots);
        }
    }

    // 高さ。平たい町と、高さのある所
    public static void Height()
    {
        var random = new Random(8);
        Box[] flat = [.. Things.Shops().Select(s => Box.At(s.X0, s.Y0, 4 * random.Next(10) + 1))];
        Spot[] flatSpots = [.. Things.Spots(Times, even: false).Select(s => s with { Z = 4 * random.Next(10) + 1 })];
        Box[] cube = [.. Enumerable.Range(0, 100_000).Select(_ => Box.At(random.NextSingle() * 1000, random.NextSingle() * 1000, random.NextSingle() * 1000))];
        Spot[] cubeSpots = [.. Enumerable.Range(0, Times).Select(_ => new Spot(random.NextSingle() * 1000, random.NextSingle() * 1000, random.NextSingle() * 1000))];
        foreach (var (name, things, spots, box) in new[]
        {
            ("平たい町の店 10 万件に、1〜10 階の高さを付ける", flat, flatSpots, new Box(0, 0, 10_000, 10_000, 0, 10_000)),
            ("縦・横・高さ 1 km に、均等に散らした 10 万個", cube, cubeSpots, new Box(0, 0, 1000, 1000, 0, 1000)),
        })
        {
            Console.WriteLine($"■ {name}（{Times:N0} 回）");
            Print("四分木（高さで分けない）", things, Trees.Quad(things, All(things), box, Max, b => b.Quarters()), spots);
            Print("八分木", things, Trees.Quad(things, All(things), box, Max, b => b.Eighths()), spots);
        }
    }

    // 1 件ずつ足し続ける
    public static void Add()
    {
        Box[] shops = Things.Shops();
        Spot[] spots = Things.Spots(Times, even: false);
        // 半分は町全体。残りの半分は、新しくできた 1 つの駅前（半径 150 m くらい）
        var random = new Random(9);
        float Bell() => (float)(Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble()) * 150);
        Box[] district = [.. shops.Take(50_000), .. Enumerable.Range(0, 50_000).Select(_ => Box.At(6300 + Bell(), 3700 + Bell()))];
        foreach (var (name, things, first) in new[]
        {
            ("くじの順に、1 件ずつ", shops, 0),
            ("西から東の順に、1 件ずつ", shops.OrderBy(s => s.X0).ToArray(), 0),
            ("5 万件で作ったあと、新しい駅前に 5 万件", district, 50_000),
            ("ななめの 1 本道に、南西から北東の順に 1 万件（探すのも、道の上から）", Enumerable.Range(0, 10_000).Select(i => Box.At(i, i)).ToArray(), 0),
        })
        {
            Console.WriteLine($"■ {name}");
            Spot[] from = name.Contains("1 本道") ? [.. spots.Select(s => new Spot(s.X, s.X))] : spots;
            int[] begin = [.. Enumerable.Range(0, first)];
            Node quad = Trees.Quad(things, begin, Things.Area, Max, b => b.Quarters()), kd = first == 0 ? new Node(Things.Area) : Trees.Kd(things, begin, Things.Area, Max);
            for (int i = first; i < things.Length; i++) { Trees.AddToQuad(quad, things, i, Max); Trees.AddToKd(kd, things, i, Max); }
            Node quadNew = Quad(things), kdNew = Kd(things);
            Print("四分木。足し続けた", things, quad, from);
            Print("四分木。全部で作り直した", things, quadNew, from);
            Print("k-d 木。足し続けた", things, kd, from);
            Print("k-d 木。全部で作り直した", things, kdNew, from);
            Console.WriteLine($"        足し続けた形と、作り直した形: 四分木は{(Same(quad, quadNew) ? "同じ" : "違う")}、k-d 木は{(Same(kd, kdNew) ? "同じ" : "違う")}");
        }
    }

    static bool Same(Node a, Node b) => a.All().Select(n => (n.Box, n.Items.Count)).ToHashSet().SetEquals(b.All().Select(n => (n.Box, n.Items.Count)));

    // 1 万人が動いたとき、何を直すか
    public static void Move()
    {
        Box[] before = [.. Town.Points(10_000, clustered: true, seed: 7).Select(p => Box.At(p.X, p.Y))];
        Spot[] spots = Things.Spots(Times, even: false);
        foreach (int meters in new[] { 1, 10, 100, 1000 })
        {
            var random = new Random(10);
            Box[] after = [.. before.Select(p =>
            {
                double angle = random.NextDouble() * 2 * Math.PI;
                return Box.At(Math.Clamp(p.X0 + meters * (float)Math.Cos(angle), 0, Town.Size), Math.Clamp(p.Y0 + meters * (float)Math.Sin(angle), 0, Town.Size));
            })];
            float[] right = [.. spots.Select(s => after.Min(p => p.From(s)))];
            Console.WriteLine($"■ 1 万人が、ばらばらの向きに {meters:N0} m 動いた");
            foreach (var (name, make) in ForPoints)
            {
                Node tree = make(before);
                int outside = tree.All().Sum(n => n.Items.Count(i => !n.Box.Holds(after[i])));
                int wrong = Wrong(tree);
                string line = $"  箱の外へ出た人 {outside,6:N0}  直さずに探すと、違う答え {wrong,5:N0}/{Times:N0}";
                if (name is "BVH" or "R 木")
                {
                    Trees.Refit(tree, after);
                    line += $"  箱の大きさだけ直す: 違う答え {Wrong(tree)}、調べた人 {Looked(tree):F1}（作り直すと {Looked(make(after)):F1}）";
                }
                Console.WriteLine($"{line}  {name}");
            }

            int Wrong(Node tree) { var search = new Search(after); return spots.Where((s, i) => search.Near(tree, s).Best != right[i]).Count(); }
            double Looked(Node tree) { var search = new Search(after); return spots.Average(s => search.Near(tree, s).Looked); }
        }
    }

    // 総当たりと、答えを比べる
    public static void Check()
    {
        int wrong = 0, count = 0;
        Box[] shops = Things.Shops();
        Spot[] spots = [.. Things.Spots(300, even: true), .. Things.Spots(300, even: false)];
        foreach (var (name, make) in ForPoints) Compare(name, shops, make(shops), spots);
        foreach (int longs in new[] { 0, 200 })
        {
            Box[] things = Things.Buildings(20_000, longs);
            foreach (var (name, make) in ForSizes) Compare(name, things, make(things), spots);
        }
        var random = new Random(11);
        for (int round = 0; round < 300; round++)       // 同じ場所のものや、線の上のものが混ざる、小さい町
        {
            int size = random.Next(1, 60), places = round % 3 == 0 ? 2 : 17;      // 3 回に 1 回は、同じ場所に何店もある町
            Box[] points = [.. Enumerable.Range(0, size).Select(_ => Box.At(625 * random.Next(places), 625 * random.Next(places)))];
            Box[] sizes = [.. points.Select(p => p with { X1 = Math.Min(10_000, p.X0 + random.Next(3000)), Y1 = Math.Min(10_000, p.Y0 + random.Next(3000)) })];
            Spot[] few = [.. Enumerable.Range(0, 10).Select(_ => new Spot(random.Next(10_000), random.Next(10_000)))];
            foreach (var (name, make) in ForPoints) Compare(name, points, make(points), few);
            foreach (var (name, make) in ForSizes) Compare(name, sizes, make(sizes), few);
            Node quad = new(Things.Area), kd = new(Things.Area);
            for (int i = 0; i < size; i++) { Trees.AddToQuad(quad, points, i, Max); Trees.AddToKd(kd, points, i, Max); }
            Compare("四分木に足した", points, quad, few);
            Compare("k-d 木に足した", points, kd, few);
            Box[] high = [.. points.Select(p => p with { Z0 = p.X0 * p.Y0 % 40, Z1 = p.X0 * p.Y0 % 40 })];
            Compare("八分木", high, Trees.Quad(high, All(high), new Box(0, 0, 10_000, 10_000, 0, 40), Max, b => b.Eighths()), [.. few.Select(s => s with { Z = random.Next(40) })]);
        }
        Console.WriteLine($"探した回数 {count:N0}（近い 1 つと、範囲に入る全部を、1 回ずつ）。総当たりとの食い違い: {wrong}");

        void Compare(string name, Box[] things, Node tree, Spot[] from)
        {
            var search = new Search(things);
            var fast = new FastSearch(things);
            foreach (Spot s in from)
            {
                count++;
                float best = things.Min(t => t.From(s));
                Box area = Box.At(s.X, s.Y).Wider(400) with { Z1 = 40 };
                bool ok = search.Near(tree, s).Best == best && things[fast.Near(tree, s)].From(s) == best
                    && search.Inside(tree, area).ToHashSet().SetEquals(Enumerable.Range(0, things.Length).Where(i => area.Touches(things[i])));
                if (!ok) { wrong++; Console.WriteLine($"  食い違い: {name}"); }
            }
        }
    }

    // ---- 時間 ----

    static double Median(List<double> times) { times.Sort(); return times[times.Count / 2]; }

    public static void TimeNear()
    {
        const int rounds = 101;
        foreach (var (title, things, makes) in new[]
        {
            ("店 10 万件", Things.Shops(), ForPoints),
            ("建物 2 万（細長いもの 200）", Things.Buildings(20_000, 200), ForSizes),
        })
        {
            foreach (bool even in new[] { true, false })
            {
                Spot[] spots = Things.Spots(Times, even);
                Node[] trees = [.. makes.Select(m => m.Make(things))];
                var times = makes.Select(_ => new List<double>()).ToArray();
                var fast = new FastSearch(things);
                long sum = 0;
                for (int r = 0; r < rounds + 5; r++)
                    for (int k = 0; k < trees.Length; k++)      // 木を 1 回ごとに交代で
                    {
                        long start = Stopwatch.GetTimestamp();
                        foreach (Spot s in spots) sum += fast.Near(trees[k], s);
                        if (r >= 5) times[k].Add(Stopwatch.GetElapsedTime(start).TotalMicroseconds / spots.Length);
                    }
                Console.WriteLine($"■ {title}。{(even ? "町のどこかから" : "駅のまわりが多い場所から")}（{Times:N0} 回ずつを {rounds} 回。1 回あたりの中央値。確かめの数 {sum}）");
                for (int k = 0; k < trees.Length; k++) Console.WriteLine($"  {Median(times[k]),7:F2} マイクロ秒  {makes[k].Name}");
            }
            Brute("総当たり（箱までの距離の式で）", spot =>
            {
                float best = float.MaxValue;
                foreach (Box t in things) { float far = t.From(spot); if (far < best) best = far; }
                return best;
            });
            if (things[0].Longest > 0) continue;
            Point[] points = [.. things.Select(t => new Point(t.X0, t.Y0))];
            Brute("総当たり（店を点として、縦と横だけで）", spot =>
            {
                float best = float.MaxValue;
                foreach (Point p in points)
                {
                    float x = p.X - spot.X, y = p.Y - spot.Y, far = x * x + y * y;
                    if (far < best) best = far;
                }
                return best;
            });
        }

        static void Brute(string name, Func<Spot, float> nearest)
        {
            var all = new List<double>();
            double total = 0;
            foreach (Spot s in Things.Spots(205, even: true))
            {
                long start = Stopwatch.GetTimestamp();
                total += nearest(s);
                all.Add(Stopwatch.GetElapsedTime(start).TotalMicroseconds);
            }
            Console.WriteLine($"  {Median(all[5..]),7:F1} マイクロ秒  {name}（200 回の中央値。確かめの数 {total:F0}）");
        }
    }

    public static void TimeBuild()
    {
        const int rounds = 15;
        Box[] shops = Things.Shops();
        Console.WriteLine($"■ 店 10 万件の木を作る（{rounds} 回の中央値）");
        long sum = 0;
        var works = ForPoints.Select(m => (m.Name + "をまとめて作る", (Func<Node>)(() => m.Make(shops)))).ToList();
        works.Add(("四分木に、空から 1 件ずつ足す", () => { var t = new Node(Things.Area); for (int i = 0; i < shops.Length; i++) Trees.AddToQuad(t, shops, i, Max); return t; }));
        Node bvh = Bvh(shops), r = R(shops);
        works.Add(("BVH の箱の大きさだけ直す", () => { Trees.Refit(bvh, shops); return bvh; }));
        works.Add(("R 木の箱の大きさだけ直す", () => { Trees.Refit(r, shops); return r; }));
        foreach (var (name, work) in works)
        {
            var times = new List<double>();
            for (int k = 0; k < rounds + 2; k++)
            {
                long start = Stopwatch.GetTimestamp();
                sum += work().Kids.Count;
                if (k >= 2) times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            }
            Console.WriteLine($"  {Median(times),7:F1} ミリ秒  {name}");
        }
        Console.WriteLine($"  （確かめの数 {sum}）");
    }
}
