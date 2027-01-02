// 動画に出した例と、比べた数。時間は測らない（時間は Timing.cs）
static class Demo
{
    public static readonly float[] CellSizes = [12.5f, 25, 50, 100, 200, 500, 1000];

    // 2 つの「近く」。比べる回数
    public static void Two()
    {
        var shops = Town.Shops();
        var places = Maps.ShopPlaces();
        var me = new Point(5000, 5000);
        var shop = shops[Brute.Nearest(places, me.X, me.Y)];
        Console.WriteLine($"近い店を 1 つ: 店 {shops.Count:N0} 件と 1 回ずつ。比べる回数 {shops.Count:N0}");
        Console.WriteLine($"  町のまん中 (5000, 5000) からは {shop.Name}（{shop.X:F1}, {shop.Y:F1}）、{Brute.Distance(new Point(shop.X, shop.Y), me):F1} m");
        foreach (int count in new[] { 100, 1_000, 10_000 })
        {
            var found = new Grid(Maps.People(count), 50, Town.Size);
            var each = Maps.People(count).Select(p => found.Within(p.X, p.Y, Maps.Notify) - 1).ToArray();
            Console.WriteLine($"{count,6:N0} 人が、それぞれ {Maps.Notify} m 以内の人を: 比べる回数 {(long)count * count:N0}。組を 1 回だけなら {(long)count * (count - 1) / 2:N0}。近くにいる人は、平均 {each.Average():F1} 人、最多 {each.Max()} 人、0 人の人 {each.Count(n => n == 0):N0}。結ぶ線 {each.Sum() / 2:N0} 本");
        }
    }

    // 1 人が見る数
    public static void People()
    {
        Console.WriteLine("1 人が、50 m 以内の人を探すときに比べる数（平均 / 最多）。格子は 50 m のマス");
        foreach (bool clustered in new[] { false, true })
            foreach (int count in new[] { 100, 1_000, 10_000, 100_000 })
            {
                var people = Maps.People(count, clustered);
                var grid = new Grid(people, 50, Town.Size);
                var tree = new Tree(people);
                var (g, t) = (new long[count], new long[count]);
                long found = 0;
                for (int i = 0; i < count; i++)
                {
                    (long g0, long t0) = (grid.Looked, tree.Looked);
                    found += grid.Within(people[i].X, people[i].Y, 50) - 1;
                    tree.Within(people[i].X, people[i].Y, 50);
                    (g[i], t[i]) = (grid.Looked - g0, tree.Looked - t0);
                }
                Console.WriteLine($"  {(clustered ? "駅前に集まる" : "ばらばら　　")} {count,7:N0} 人: 総当たり {count,7:N0}  格子 {g.Average(),6:F1} / {g.Max(),5:N0}  木 {t.Average(),6:F1} / {t.Max(),5:N0}  本当に近い人 {found / (double)count,6:F1}  いちばん混んだマス {grid.Most} 人");
            }
    }

    // マスの大きさ
    public static void Cells()
    {
        Console.WriteLine("1 万人が、50 m 以内の人を探すとき。1 人がのぞくマス / 比べる数");
        foreach (float size in CellSizes)
        {
            var line = $"  {size,6} m（{Math.Pow(Math.Ceiling(Town.Size / size), 2),7:N0} マス）";
            foreach (bool clustered in new[] { false, true })
            {
                var people = Maps.People(10_000, clustered);
                var grid = new Grid(people, size, Town.Size);
                foreach (var p in people) grid.Within(p.X, p.Y, 50);
                line += $"  {(clustered ? "駅前に集まる" : "ばらばら")} {grid.Opened / 1e4,5:F1} / {grid.Looked / 1e4,6:F1}";
            }
            Console.WriteLine(line);
        }
    }

    // いちばん近い 1 つを、周りの 9 マスだけ見て決めると
    public static void Nine()
    {
        var places = Maps.ShopPlaces();
        var tree = new Tree(places);
        foreach (bool clustered in new[] { false, true })
        {
            Console.WriteLine($"いる所を 1 万か所選んで、近い店を 1 つ（{(clustered ? "駅のまわりに多い" : "町のどこからでも")}）");
            foreach (float size in new[] { 25f, 50, 100, 200 })
            {
                var grid = new Grid(places, size, Town.Size);
                int none = 0, wrong = 0, bad = 0;
                double worst = 0;
                foreach (var q in Maps.Askers(10_000, clustered))
                {
                    int right = tree.Nearest(q.X, q.Y), nine = grid.NearestInNine(q.X, q.Y), good = grid.Nearest(q.X, q.Y);
                    double shortest = Brute.Distance(places[right], q);
                    if (Brute.Distance(places[good], q) != shortest) bad++;
                    if (nine < 0) none++;
                    else if (Brute.Distance(places[nine], q) > shortest) { wrong++; worst = Math.Max(worst, Brute.Distance(places[nine], q) / shortest); }
                }
                grid.Looked = grid.Opened = 0;
                foreach (var q in Maps.Askers(10_000, clustered)) grid.Nearest(q.X, q.Y);
                Console.WriteLine($"  {size,3} m のマス: 9 マスで止める → 見つからない {none,5:N0}、違う店 {wrong,4:N0}{(wrong > 0 ? $"（最悪で、本当の {worst:F1} 倍の遠さ）" : "")}。正しい止め方 → 違う店 {bad}、1 回にのぞくマス {grid.Opened / 1e4:F1}、比べる店 {grid.Looked / 1e4:F1}");
            }
        }
        Example.Write();
    }

    // 座標が 0 より小さい所がある地図。(0, 0) を町のまん中に置く
    public static void Negative()
    {
        var people = Maps.People(10_000).Select(p => new Point(p.X - Town.Size / 2, p.Y - Town.Size / 2)).ToArray();
        Func<float, int> cut = v => (int)(v / 50), floor = v => (int)MathF.Floor(v / 50);
        foreach (float v in new[] { -60f, -40, -10, 10, 40, 60 }) Console.WriteLine($"  座標 {v,4}: (int) だけ {cut(v),2}  切り下げ {floor(v),2}");
        int[] right = Brute.EveryPairOnce(people, 50);
        foreach (var (name, store, find) in new[] { ("入れるとき・探すとき、どちらも切り下げ", floor, floor), ("どちらも (int) だけ", cut, cut), ("入れるときは (int) だけ、探すときは切り下げ", cut, floor) })
        {
            var grid = new OpenGrid(people, store, find);
            var got = people.Select(p => grid.InNine(p.X, p.Y, 50) - 1).ToArray();
            int missing = people.Select((_, i) => right[i] - got[i]).Sum(), who = people.Where((_, i) => right[i] != got[i]).Count();
            var zero = grid.Counts.Where(c => c.Cell.X == 0 || c.Cell.Y == 0).Sum(c => c.Count);
            Console.WriteLine($"{name}: 数が合わない人 {who:N0}、見落とし 合計 {missing:N0} / {right.Sum():N0}。番号のどちらかが 0 のマスにいる人 {zero:N0}");
        }
        // 見落としの実物。探す人のいるマスから見て、相手の入っているマスが、周りの 8 マスの外にある組
        (int A, int B, double Far) miss = (0, 0, double.MaxValue);
        for (int a = 0; a < people.Length; a++)
            for (int b = 0; b < people.Length; b++)
            {
                double far = Brute.Distance(people[a], people[b]);
                bool seen = Math.Abs(floor(people[a].X) - cut(people[b].X)) <= 1 && Math.Abs(floor(people[a].Y) - cut(people[b].Y)) <= 1;
                if (a != b && !seen && far < miss.Far) miss = (a, b, far);
            }
        var (one, two) = (people[miss.A], people[miss.B]);
        Console.WriteLine($"見落としの例: 探す人 ({one.X:F1}, {one.Y:F1}) は、切り下げでマス ({floor(one.X)}, {floor(one.Y)})。相手 ({two.X:F1}, {two.Y:F1}) は、(int) だけでマス ({cut(two.X)}, {cut(two.Y)}) に入っている。正しくは ({floor(two.X)}, {floor(two.Y)})。距離 {miss.Far:F1} m");
    }

    // 緯度と経度のまま比べると。町を北緯 35 度に置き、m を度に直してから、度の差で近い店を選ぶ
    public static void Degrees()
    {
        const double Radius = 6_371_000;       // 地球を球とみなす（m）
        double north = Radius * Math.PI / 180, east = north * Math.Cos(35 * Math.PI / 180);
        Console.WriteLine($"北緯 35 度では、南北の 1 度は {north / 1000:F0} km、東西の 1 度は {east / 1000:F0} km");
        var shops = Maps.ShopPlaces();
        var asks = Maps.Askers(2_000, clustered: true);
        Point ToDegrees(Point p) => new((float)(p.X / east * 1000), (float)(p.Y / north * 1000));    // 桁が落ちないように 1,000 倍
        var degrees = shops.Select(ToDegrees).ToArray();
        int wrong = 0;
        double worst = 1;
        foreach (var me in asks)
        {
            var q = ToDegrees(me);
            double got = Brute.Distance(shops[Brute.Nearest(degrees, q.X, q.Y)], me), right = Brute.Distance(shops[Brute.Nearest(shops, me.X, me.Y)], me);
            if (got > right) { wrong++; worst = Math.Max(worst, got / right); }
        }
        Console.WriteLine($"度の差で比べると、{asks.Length:N0} か所のうち {wrong} か所で違う店が返る（最悪で、本当の {worst:F2} 倍の遠さ）");
    }
}
