using System.Diagnostics;
using System.Numerics;

static class Measure
{
    // 同じ費用のときの選び方。隣を見る順 × 取り出す順 × 同じ費用で書き換えるか × 見積もりの有無、と、くじ
    public static IEnumerable<Rules> Choices(int random, int orders = 720)
    {
        int[][] all = [.. Permute([0, 1, 2, 3, 4, 5])];
        for (int i = 0; i < orders; i++)
            foreach (Tie tie in new[] { Tie.Leave, Tie.OldFirst, Tie.NewFirst })
                foreach (bool replace in new[] { false, true })
                    foreach (bool estimate in new[] { true, false })
                        yield return new Rules(Memory.Place) { WayOrder = all[i * (720 / orders)], Tie = tie, ReplaceEqual = replace, Estimate = estimate };
        for (int seed = 1; seed <= random; seed++)
            yield return new Rules(Memory.Place) { Tie = Tie.Random, Seed = seed, ReplaceEqual = seed % 2 == 0 };
    }

    static IEnumerable<int[]> Permute(int[] items)
    {
        if (items.Length <= 1) { yield return items; yield break; }
        for (int i = 0; i < items.Length; i++)
            foreach (int[] rest in Permute([.. items[..i], .. items[(i + 1)..]]))
                yield return [items[i], .. rest];
    }

    // 同じ費用のときの選び方で、曲がりの回数がどれだけ変わるか
    public static void Ties()
    {
        Grid grid = Grid.Of(Ceiling.Fan, Ceiling.Hood);
        CountShortest(grid);
        foreach (var (name, memory, bend) in new[] {
            ("長さだけ", Memory.Place, 0), ("曲がりの費用、場所だけ", Memory.Place, Demo.BendCost), ("曲がりの費用、場所と向き", Memory.PlaceAndWay, Demo.BendCost) })
        {
            Console.WriteLine($"■ {name}");
            foreach (var part in Choices(random: 1000, orders: 180).GroupBy(c => c.Tie))
            {
                var routes = part.Select(c => Search.Find(grid, c with { Memory = memory, BendCost = bend })!).ToList();
                int[] bends = [.. routes.Select(r => r.Bends).Order()];
                int lost = routes.Count(r => r.Cost > routes.Min(q => q.Length) + bend * 4);
                Console.WriteLine($"  {part.Key,-8} {routes.Count,5} 通り: 長さ {Range(routes.Select(r => r.Length / 100.0))} m、費用 {Range(routes.Select(r => r.Cost / 100.0))}、" +
                    $"曲がり {bends[0]}〜{bends[^1]} 回（まん中 {bends[bends.Length / 2]}）{(bend > 0 ? $"、いちばん安い道を外した {lost} 通り" : "")}");
            }
        }
        static string Range(IEnumerable<double> v) => v.Min() == v.Max() ? $"{v.Min():0.0}" : $"{v.Min():0.0}〜{v.Max():0.0}";
    }

    // 長さが最短の道を、曲がりの回数ごとに、全部数える（1 本ずつ作らず、足し算で）
    static void CountShortest(Grid grid)
    {
        int[] left = Steps(grid, grid.Goal);
        int total = left[grid.Start];
        const int max = 80;
        var ways = new Dictionary<(int Place, int Way), BigInteger[]> { [(grid.Start, -1)] = One() };
        for (int step = 0; step < total; step++)
        {
            var next = new Dictionary<(int, int), BigInteger[]>();
            foreach (var ((place, came), counts) in ways)
                for (int way = 0; way < 6; way++)
                {
                    int to = grid.Next(place, way);
                    if (to < 0 || left[to] != left[place] - 1) continue;
                    if (!next.TryGetValue((to, way), out var sum)) next[(to, way)] = sum = new BigInteger[max];
                    int add = came >= 0 && came != way ? 1 : 0;
                    for (int b = 0; b + add < max; b++) sum[b + add] += counts[b];
                }
            ways = next;
        }
        var all = new BigInteger[max];
        foreach (var counts in ways.Values) for (int b = 0; b < max; b++) all[b] += counts[b];
        BigInteger sumAll = all.Aggregate(BigInteger.Zero, (a, b) => a + b), soFar = 0;
        int middle = 0;
        while ((soFar += all[middle]) * 2 < sumAll) middle++;
        int[] used = [.. Enumerable.Range(0, max).Where(b => all[b] > 0)];
        double mean = used.Sum(b => b * (double)all[b] / (double)sumAll);
        Console.WriteLine($"長さ {total * grid.Cell / 100.0:0.0} m の道は、全部で {(double)sumAll:0.00e0} 本。曲がりは {used[0]}〜{used[^1]} 回、平均 {mean:0.0}、まん中 {middle}");
        Console.WriteLine($"  曲がりの少ないほうから: {string.Join("、", used.Take(4).Select(b => $"{b} 回 {all[b]:N0} 本"))}");
        static BigInteger[] One() { var a = new BigInteger[max]; a[0] = 1; return a; }
    }

    static int[] Steps(Grid grid, int from)
    {
        var steps = new int[grid.Free.Length];
        Array.Fill(steps, -1);
        steps[from] = 0;
        var queue = new Queue<int>([from]);
        while (queue.TryDequeue(out int here))
            for (int way = 0; way < 6; way++)
                if (grid.Next(here, way) is >= 0 and int to && steps[to] < 0) { steps[to] = steps[here] + 1; queue.Enqueue(to); }
        return steps;
    }

    // マスの大きさで、点の数と、調べる点の数がどう変わるか
    public static void Cells()
    {
        foreach (int cell in new[] { 50, 25, 10 })
        {
            Grid grid = Grid.Of(Ceiling.Fan, Ceiling.Hood, cell: cell, round: cell > 10);
            Console.WriteLine($"マス {cell} cm: 点 {grid.Free.Length:N0}（通れる {grid.Free.Count(f => f):N0}）");
            Line("  長さだけ、場所だけ", new Rules(Memory.Place));
            Line("  曲がり、場所と向き", new Rules(Memory.PlaceAndWay, Demo.BendCost));
            if (cell > 10) Line("  曲がりと半径、まっすぐ進んだ数も", Demo.Buildable(cell));
            void Line(string name, Rules rules)
            {
                Route r = Search.Find(grid, rules)!;
                Console.WriteLine($"{name}: 調べた点 {r.Looked:N0}、{r.Length / 100.0} m、曲がり {r.Bends} 回");
            }
        }
    }

    public static void TimeCells()
    {
        foreach (int cell in new[] { 50, 25, 10 })
        {
            Grid grid = Grid.Of(Ceiling.Fan, Ceiling.Hood, cell: cell, round: cell > 10);
            Line("長さだけ、場所だけ", new Rules(Memory.Place));
            Line("曲がり、場所と向き", new Rules(Memory.PlaceAndWay, Demo.BendCost));
            if (cell > 10) Line("曲がりと半径、まっすぐ進んだ数も", Demo.Buildable(cell));
            void Line(string name, Rules rules)
            {
                Search.Find(grid, rules);
                var ms = Enumerable.Range(0, 7).Select(_ => { var w = Stopwatch.StartNew(); Search.Find(grid, rules); return w.Elapsed.TotalMilliseconds; }).Order().ToArray();
                Console.WriteLine($"マス {cell} cm、{name}: まん中 {ms[3]:0.0} ms（{ms[0]:0.0}〜{ms[^1]:0.0}）");
            }
        }
    }

    // 物の置き場所をくじで変えた天井
    public static (Box[] Things, (int, int, int) Fan, (int, int, int) Hood) RandomCeiling(int seed)
    {
        var dice = new Random(seed);
        int Pick(int low, int high) => 50 * dice.Next(low / 50, high / 50 + 1);
        var things = new List<Box>(Ceiling.Things[..2]);        // 梁 2 本は、いつも同じ
        for (int i = 0; i < 2; i++)
        {
            int x = Pick(100, 2000), y = Pick(0, 1100);
            things.Add(new("空調機", x, y, Pick(350, 400), x + Pick(300, 500), y + Pick(200, 500), 600));
        }
        int row = Pick(300, 1100), high = Pick(400, 450);
        things.Add(new("管", 0, row - 10, high - 10, 2400, row + 10, high + 10));
        return ([.. things], (0, Pick(100, 1300), Pick(400, 550)), (Pick(1700, 2300), Pick(100, 1300), 300));
    }

    public static void RandomCeilings()
    {
        const int maps = 1000;
        int used = 0, worse = 0, orderMatters = 0;
        var names = new[] { Tie.Leave, Tie.OldFirst, Tie.NewFirst, Tie.Random };
        var miss = new int[names.Length];
        var extra = names.Select(_ => new List<double>()).ToArray();
        int needsRadius = 0, noWay = 0, wrongNone = 0, wrongLonger = 0, radiusSame = 0, crosses = 0;
        for (int seed = 1; seed <= maps; seed++)
        {
            var (things, fan, hood) = RandomCeiling(seed);
            Grid grid = Grid.Of(fan, hood, things: things);
            Route? right = Search.Find(grid, new Rules(Memory.PlaceAndWay, Demo.BendCost));
            if (right == null) continue;
            used++;
            int missed = 0;
            for (int i = 0; i < names.Length; i++)
            {
                Route only = Search.Find(grid, new Rules(Memory.Place, Demo.BendCost) { Tie = names[i], Seed = seed })!;
                if (only.Cost > right.Cost) { miss[i]++; missed++; extra[i].Add((only.Cost - right.Cost) * 100.0 / right.Cost); }
            }
            if (missed == names.Length) worse++;
            else if (missed > 0) orderMatters++;

            Route? round = Search.Find(grid, Demo.Buildable()), forgot = Search.Find(grid, Demo.Buildable() with { Memory = Memory.PlaceAndWay });
            if (round == null) { noWay++; continue; }
            if (round.Places.Distinct().Count() < round.Places.Length) crosses++;
            if (round.Cost > right.Cost) needsRadius++; else radiusSame++;
            if (forgot == null) wrongNone++; else if (forgot.Cost > round.Cost) wrongLonger++;
        }
        Console.WriteLine($"空調機 2 台、管 1 本、口 2 つの場所をくじで変えた天井 {maps:N0} 通り。道があったのは {used:N0} 通り");
        for (int i = 0; i < names.Length; i++)
            Console.WriteLine($"  場所だけ（{names[i]}）: 外した {miss[i]} 通り（{100.0 * miss[i] / used:0.0}%）。外したときの損は 平均 {extra[i].Average():0.0}%、最悪 {extra[i].Max():0.0}%");
        Console.WriteLine($"  4 つの選び方の全部で外した {worse} 通り、選び方で変わった {orderMatters} 通り");
        Console.WriteLine($"  半径を守ると: 費用が同じ {radiusSame} 通り、増えた {needsRadius} 通り、道がなくなった {noWay} 通り。同じ点を 2 回通る道 {crosses} 本");
        Console.WriteLine($"  半径を守るつもりで、場所と向きしか覚えないと: 道があるのに「なし」 {wrongNone} 通り、余計にかかった {wrongLonger} 通り");
    }

    // 1 回の曲がりを何 m 分の損と数えるかで、長さと曲がりがどう変わるか
    public static void Prices()
    {
        var grids = Enumerable.Range(1, 1000).Select(seed => { var (t, f, h) = RandomCeiling(seed); return Grid.Of(f, h, things: t, round: false); })
            .Where(g => Search.Find(g, new Rules(Memory.PlaceAndWay)) != null).Take(500).ToList();
        int[] shortest = [.. grids.Select(g => Search.Find(g, new Rules(Memory.Place))!.Length)];
        Console.WriteLine($"くじの天井 {grids.Count} 通り、場所と向き");
        foreach (int price in new[] { 0, 10, 50, 100, 200, 500, 1000 })
        {
            var routes = grids.Select(g => Search.Find(g, new Rules(Memory.PlaceAndWay, price))!).ToList();
            double[] more = [.. routes.Zip(shortest, (r, s) => (r.Length - s) / 100.0)];
            Console.WriteLine($"  1 回 = {price / 100.0,4:0.0} m 分: 曲がり 平均 {routes.Average(r => r.Bends):0.0} 回（最大 {routes.Max(r => r.Bends)}）、長さは最短より 平均 {more.Average():0.0} m、最大 {more.Max():0.0} m 長い。長くなった天井 {more.Count(m => m > 0)}");
        }
    }

    // 別に作った 2 つの方法と、答えが同じになるか
    public static void Check()
    {
        int problems = 0, wrong = 0, none = 0, twice = 0;
        // 小さい地図は、全部の道を試す
        for (int seed = 1; seed <= 3000; seed++)
        {
            Grid grid = SmallRandom(seed);
            foreach (var (straight, end) in new[] { (0, 0), (2, 1), (3, 2) })
            {
                var rules = new Rules(Memory.PlaceWayAndStraight, 3) { MinStraight = straight, MinEnd = end };
                Route? found = Search.Find(grid, rules);
                int? all = TryAll(grid, 3, straight, end);
                problems++;
                if (found == null) none++;
                if (found != null && found.Places.Distinct().Count() < found.Places.Length) { twice++; if (all < found.Cost) wrong++; }
                else if (found?.Cost != all) wrong++;
                if (found != null && (found.Cost != found.Length + 3 * found.Bends || !Keeps(grid, found, straight, end))) wrong++;
                if (straight == 0 && Search.Find(grid, new Rules(Memory.PlaceAndWay, 3))?.Cost != all) wrong++;
            }
        }
        Console.WriteLine($"小さい地図で、全部の道を試した答えと比べる: {problems:N0} 問（道なし {none:N0}、同じ点を 2 回通る答え {twice}）、食い違い {wrong}");

        // 天井の大きさでは、「まっすぐ 1 本を 1 歩にする」作り方と比べる
        (problems, wrong) = (0, 0);
        for (int seed = 1; seed <= 300; seed++)
        {
            var (things, fan, hood) = RandomCeiling(seed);
            Grid grid = Grid.Of(fan, hood, things: things);
            foreach (Rules rules in new[] { new Rules(Memory.PlaceAndWay, Demo.BendCost), Demo.Buildable() })
            {
                problems++;
                int? other = Search.CostByStraights(grid, rules with { MinStraight = Math.Max(1, rules.MinStraight), MinEnd = Math.Max(1, rules.MinEnd) }, round: rules.MinStraight > 0);
                Route? found = Search.Find(grid, rules);
                if (found?.Cost != other || found?.Cost != Search.Find(grid, rules with { Estimate = false })?.Cost) wrong++;
                if (rules.MinStraight > 0 && found != null && !Keeps(grid, found, rules.MinStraight, rules.MinEnd)) wrong++;
            }
        }
        Console.WriteLine($"くじの天井で、別の作り方と、見積もりなしの答えの両方と比べる: {problems:N0} 問、食い違い {wrong}");

        // 丸く曲がったあとの線で、すき間が残っているか
        Rules build = Demo.Buildable();
        foreach (bool oneFirst in new[] { true, false })
        {
            var (a, b) = ((Ceiling.Fan, Ceiling.Hood), (Ceiling.Fan2, Ceiling.Hood2));
            if (!oneFirst) (a, b) = (b, a);
            Grid first = Grid.Of(a.Item1, a.Item2);
            Route r1 = Search.Find(first, build)!;
            Grid second = Grid.Of(b.Item1, b.Item2, other: Demo.AsThings(first, r1));
            var (p1, p2) = (Rounded(first, r1), Rounded(second, Search.Find(second, build)!));
            double thing = p1.Concat(p2).Where(p => Ceiling.Inside(p.X, p.Y, p.Z, Ceiling.Margin)).Min(p => Ceiling.Things.Min(t => Away(p, t)));
            double each = p1.Min(p => p2.Min(q => Math.Sqrt(Math.Pow(p.X - q.X, 2) + Math.Pow(p.Y - q.Y, 2) + Math.Pow(p.Z - q.Z, 2))));
            Console.WriteLine($"丸く曲げたあと（{(oneFirst ? "1 本目が先" : "2 本目が先")}）: 物とのすき間 {thing - Ceiling.Diameter / 2:0} cm 以上、ダクトどうしのすき間 {each - Ceiling.Diameter:0} cm 以上");
        }
    }

    // 角を丸くした中心の線を、短い間隔の点で表す
    static List<(int X, int Y, int Z)> Rounded(Grid grid, Route route)
    {
        var points = new List<(int X, int Y, int Z)>();
        int[] p = route.Places;
        for (int i = 0; i + 1 < p.Length; i++)
        {
            var (a, b) = (grid.Cm(p[i]), grid.Cm(p[i + 1]));
            for (int k = 0; k <= 10; k++) points.Add((a.X + (b.X - a.X) * k / 10, a.Y + (b.Y - a.Y) * k / 10, a.Z + (b.Z - a.Z) * k / 10));
        }
        for (int i = 1; i + 1 < p.Length; i++)
        {
            int came = Search.WayBetween(grid, p[i - 1], p[i]), go = Search.WayBetween(grid, p[i], p[i + 1]);
            if (came == go) continue;
            var c = grid.Cm(p[i]);
            points.RemoveAll(q => Math.Abs(q.X - c.X) + Math.Abs(q.Y - c.Y) + Math.Abs(q.Z - c.Z) < Ceiling.BendRadius);
            points.AddRange(Grid.Arcs[came * 6 + go].Select(o => (c.X + o.X, c.Y + o.Y, c.Z + o.Z)));
        }
        return points;
    }

    static double Away((int X, int Y, int Z) p, Box b)
    {
        double x = Math.Max(0, Math.Max(b.X1 - p.X, p.X - b.X2)), y = Math.Max(0, Math.Max(b.Y1 - p.Y, p.Y - b.Y2)), z = Math.Max(0, Math.Max(b.Z1 - p.Z, p.Z - b.Z2));
        return Math.Sqrt(x * x + y * y + z * z);
    }

    static bool Keeps(Grid grid, Route route, int straight, int end)
    {
        var cells = Search.Straights(grid, route.Places);
        return cells.Count == 1 || cells[0] >= end && cells[^1] >= end && cells[1..^1].All(c => c >= straight);
    }

    // 平らな 5 × 5 と、立体の 4 × 3 × 3 を、交互に。障害物は 25%
    static Grid SmallRandom(int seed)
    {
        var dice = new Random(seed);
        var grid = seed % 2 == 0 ? new Grid(5, 5, 1, 1) : new Grid(4, 3, 3, 1);
        for (int i = 0; i < grid.Free.Length; i++) grid.Free[i] = dice.Next(4) > 0;
        grid.Goal = grid.Free.Length - 1;
        grid.Free[grid.Start] = grid.Free[grid.Goal] = true;
        return grid;
    }

    // 同じ点を 2 回通らない道を、全部試す
    public static int? TryAll(Grid grid, int bendCost, int straight, int end)
    {
        int best = int.MaxValue;
        var used = new bool[grid.Free.Length];
        Go(grid.Start, -1, 0, 0, true);
        return best == int.MaxValue ? null : best;

        void Go(int place, int came, int run, int cost, bool first)
        {
            if (cost >= best) return;
            if (place == grid.Goal) { if (first || run >= end) best = cost; return; }
            used[place] = true;
            for (int way = 0; way < 6; way++)
            {
                int to = grid.Next(place, way);
                if (to < 0 || used[to]) continue;
                bool bend = came >= 0 && came != way;
                if (bend && run < (first ? end : straight)) continue;
                Go(to, way, bend ? 1 : run + 1, cost + 1 + (bend ? bendCost : 0), first && !bend);
            }
            used[place] = false;
        }
    }
}
