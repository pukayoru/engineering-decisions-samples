// 総当たりと、答えが同じか
static class Check
{
    static int asked, wrong;

    static void Same(bool same) { asked++; if (!same) wrong++; }

    public static void Run()
    {
        // 距離 r 以内の数。人数、置き方、マスの大きさ、距離を変える
        foreach (int count in new[] { 1, 2, 16, 17, 100, 1_000, 3_000 })
            foreach (var people in Places(count))
                foreach (float r in new[] { 10f, 50, 200 })
                {
                    int[] right = Brute.Everyone(people, r);
                    Same(Brute.EveryPairOnce(people, r).SequenceEqual(right));
                    var tree = new Tree(people);
                    Same(people.Select(p => tree.Within(p.X, p.Y, r) - 1).SequenceEqual(right));
                    var open = new OpenGrid(people, r);
                    Same(people.Select(p => open.InNine(p.X, p.Y, r) - 1).SequenceEqual(right));
                    foreach (float size in Demo.CellSizes)
                    {
                        var grid = new Grid(people, size, Town.Size);
                        Same(people.Select(p => grid.Within(p.X, p.Y, r) - 1).SequenceEqual(right));
                    }
                }
        Report("距離以内の数（全員ぶんを 1 と数える）");

        // 近くにいる 2 人の一覧。順番と、2 人の並びをそろえてから、総当たりの一覧と比べる
        var (byBrute, byGrid) = (new List<(int A, int B)>(), new List<(int A, int B)>());
        IEnumerable<(int, int)> InOrder(List<(int A, int B)> pairs) => pairs.Select(p => (Math.Min(p.A, p.B), Math.Max(p.A, p.B))).Order();
        foreach (int count in new[] { 1, 2, 17, 100, 1_000, 3_000 })
            foreach (var people in Places(count))
                foreach (float r in new[] { 10f, 50, 200 })
                {
                    Brute.Pairs(people, r, byBrute);
                    var right = InOrder(byBrute).ToArray();
                    foreach (float size in Demo.CellSizes)
                    {
                        new Grid(people, size, Town.Size).Pairs(r, byGrid);
                        Same(InOrder(byGrid).SequenceEqual(right));
                    }
                }
        Report("近くにいる 2 人の一覧");

        // 人が動いて、作り直したあと
        var walkers = new Maps.Walkers(3_000);
        var (g, t) = (new Grid(walkers.Now, 50, Town.Size), new Tree(walkers.Now));
        for (int step = 0; step < 100; step++)
        {
            for (int i = 0; i < 60; i++) walkers.Move();
            g.Rebuild(walkers.Now); t.Rebuild(walkers.Now);
            int[] right = Brute.EveryPairOnce(walkers.Now, 50);
            Same(walkers.Now.Select(p => g.Within(p.X, p.Y, 50) - 1).SequenceEqual(right));
            Same(walkers.Now.Select(p => t.Within(p.X, p.Y, 50) - 1).SequenceEqual(right));
            Brute.Pairs(walkers.Now, 50, byBrute);
            g.Pairs(50, byGrid);
            Same(InOrder(byGrid).SequenceEqual(InOrder(byBrute)));
        }
        Report("動いたあとの、距離以内の数と、2 人の一覧");

        // いちばん近い 1 つ。同じ距離の店が 2 つあることがあるので、距離で比べる
        foreach (var (shops, area) in new[] { 1, 17, 1_000 }.SelectMany(Places).Select(p => (p, Town.Size)).Append((Maps.ShopPlaces(), Town.Size)).Append((WideMap.Usual.Points(), WideMap.Usual.Side)))
        {
            var tree = new Tree(shops);
            var grids = new[] { area / 400, area / 100, area / 7 }.Select(size => new Grid(shops, size, area)).ToArray();
            var random = new Random(13);
            for (int i = 0; i < 300; i++)
            {
                var near = shops[random.Next(shops.Length)];
                var q = i % 2 == 0 ? new Point(random.NextSingle() * area, random.NextSingle() * area) : new Point(near.X + random.Next(-300, 300), near.Y + random.Next(-300, 300));
                float right = Brute.Distance2(shops[Brute.Nearest(shops, q.X, q.Y)], q.X, q.Y);
                Same(Brute.Distance2(shops[tree.Nearest(q.X, q.Y)], q.X, q.Y) == right);
                foreach (var grid in grids)
                {
                    Same(Brute.Distance2(shops[grid.Nearest(q.X, q.Y)], q.X, q.Y) == right);
                    Same(Brute.Distance2(shops[grid.NearestWalkingInside(q.X, q.Y)], q.X, q.Y) == right);
                }
            }
        }
        Report("いちばん近い 1 つ（ばらばら、駅前、同じ場所に重なる、店 10 万、広い地図）");

        // 近い 10 件
        var all = Maps.ShopPlaces();
        foreach (var q in Maps.Askers(100, clustered: true))
        {
            float[] Far(int[] ids) => [.. ids.Select(i => Brute.Distance2(all[i], q.X, q.Y))];
            Same(Far(Ten.OrderByTake(all, q)).SequenceEqual(Far(Ten.SortAll(all, q))));
            Same(Far(Ten.KeepTen(all, q)).SequenceEqual(Far(Ten.SortAll(all, q))));
        }
        Report("近い 10 件");
    }

    // ばらばら、駅前、25 m の交点にだけいる（マスの境目と、ぴったり 50 m が多い）、全員が同じ場所
    static IEnumerable<Point[]> Places(int count)
    {
        yield return Maps.People(count, clustered: false);
        yield return Maps.People(count);
        var random = new Random(14);
        yield return [.. Enumerable.Range(0, count).Select(_ => new Point(25 * random.Next(20), 25 * random.Next(20)))];
        yield return [.. Enumerable.Repeat(new Point(5000, 5000), count)];
    }

    static void Report(string name)
    {
        Console.WriteLine($"{name}: {asked:N0} 回比べて、食い違い {wrong}");
        (asked, wrong) = (0, 0);
    }
}
