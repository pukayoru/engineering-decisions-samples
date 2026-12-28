static class Demo
{
    public const int BendCost = 200;    // 1 回曲がるたびに、2 m 分の損と数える

    // 決めた半径で曲がるのに要る、まっすぐな所の長さ（マス数）。曲がり 1 つが、角の前後を半径の分ずつ使う
    public static Rules Buildable(int cell = Ceiling.Cell, int bendCost = BendCost) =>
        new(Memory.PlaceWayAndStraight, bendCost)
        {
            MinStraight = (2 * Ceiling.BendRadius + cell - 1) / cell,
            MinEnd = (Ceiling.BendRadius + cell - 1) / cell,
            Tie = Tie.OldFirst,
        };

    // 動画の 1 本のダクト。決まりを 1 つずつ足していく
    public static void Route()
    {
        Grid thin = Grid.Of(Ceiling.Fan, Ceiling.Hood, margin: 0), grid = Grid.Of(Ceiling.Fan, Ceiling.Hood);
        Console.WriteLine($"点の数 {grid.Free.Length:N0}、うち通れる点 {grid.Free.Count(f => f):N0}");
        Say("1 長さだけ。太さなし", thin, new Rules(Memory.Place));
        Say("2 長さだけ。太さ + すき間", grid, new Rules(Memory.Place));
        Say("3 曲がりの費用。覚えるのは場所だけ", grid, new Rules(Memory.Place, BendCost));
        Say("4 曲がりの費用。場所と向き", grid, new Rules(Memory.PlaceAndWay, BendCost));
        Route last = Say("5 曲がりの半径も守る。場所と向きと、まっすぐ進んだマス数", grid, Buildable());
        Draw(grid, last);
    }

    // 平らな 6 × 6 の地図。1 歩 1、1 回曲がるたびに 3。左上から右下へ
    public static Grid SmallMap(string[] rows)
    {
        var grid = new Grid(rows[0].Length, rows.Length, 1, 1);
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[0].Length; x++) grid.Free[grid.Id(x, y, 0)] = rows[y][x] != '#';
        grid.Goal = grid.Free.Length - 1;
        return grid;
    }

    public static readonly string[] SmallRows = ["..#...", "....#.", "...#..", ".#....", "..#...", "....#."];

    public static void Small()
    {
        Grid grid = SmallMap(SmallRows);
        foreach (Memory memory in new[] { Memory.Place, Memory.PlaceAndWay })
        {
            Route route = Search.Find(grid, new Rules(memory, 3))!;
            Console.WriteLine($"{(memory == Memory.Place ? "場所だけ" : "場所と向き")}: 費用 {route.Cost} = {route.Length} 歩 + 曲がり {route.Bends} 回 × 3、調べた点 {route.Looked}");
            for (int y = 0; y < 6; y++)
                Console.WriteLine("  " + string.Concat(Enumerable.Range(0, 6).Select(x =>
                    route.Places.Contains(grid.Id(x, y, 0)) ? 'o' : SmallRows[y][x])));
            // 曲がるたびの、そこまでの費用
            for (int i = 1; i < route.Places.Length; i++)
            {
                int bends = Search.Bends(grid, route.Places[..(i + 1)]);
                var (x, y, _) = grid.At(route.Places[i]);
                Console.Write($"({x},{y}){i + bends * 3} ");
            }
            Console.WriteLine();
        }
        Console.WriteLine($"全部の道を試した答え: {Measure.TryAll(grid, 3, 0, 0)}");
        var all = Measure.Choices(random: 5000).GroupBy(c => Search.Find(grid, c with { Memory = Memory.Place, BendCost = 3 })!.Cost);
        Console.WriteLine("場所だけで、同じ費用のときの選び方を変える: " + string.Join("、", all.Select(g => $"費用 {g.Key} が {g.Count():N0} 通り")));
        all = Measure.Choices(random: 5000).GroupBy(c => Search.Find(grid, c with { Memory = Memory.PlaceAndWay, BendCost = 3 })!.Cost);
        Console.WriteLine("場所と向きで、同じ費用のときの選び方を変える: " + string.Join("、", all.Select(g => $"費用 {g.Key} が {g.Count():N0} 通り")));
    }

    // 曲がりの半径
    public static void Round()
    {
        Grid grid = Grid.Of(Ceiling.Fan, Ceiling.Hood);
        Rules rules = Buildable();
        Console.WriteLine($"半径 {Ceiling.BendRadius} cm。曲がりと曲がりの間は {rules.MinStraight} マス以上、口のそばは {rules.MinEnd} マス以上");
        Say("半径を考えない", grid, new Rules(Memory.PlaceAndWay, BendCost));
        Say("半径を守る。まっすぐ進んだマス数も覚える", grid, rules);
        Say("半径を守るつもりで、覚えるのは場所と向きだけ", grid, rules with { Memory = Memory.PlaceAndWay });
        Console.WriteLine($"別の作り方（まっすぐ 1 本を 1 歩にする）の費用: {Search.CostByStraights(grid, rules) / 100.0} m 分");
    }

    // 壁から 50 cm 以内の 1 m を、percent % の費用と数える
    public static Grid WithCheapWalls(int percent)
    {
        Grid grid = Grid.Of(Ceiling.Fan, Ceiling.Hood);
        for (int id = 0; id < grid.Free.Length; id++)
        {
            var (x, y, _) = grid.Cm(id);
            if (Math.Min(Math.Min(x, Ceiling.Width - x), Math.Min(y, Ceiling.Depth - y)) <= 50) grid.Percent[id] = percent;
        }
        return grid;
    }

    public static void Wall()
    {
        foreach (int percent in new[] { 80, 60 })
        {
            Console.WriteLine($"■ 壁のそばの 1 m を、{percent / 100.0} m と数える");
            Grid grid = WithCheapWalls(percent);
            Say("見積もりは、もとのまま（1 m に 1 m）", grid, Buildable());
            Say($"見積もりも直す（1 m に {percent / 100.0} m）", grid, Buildable() with { CheapestPercent = percent });
            Say("見積もりなし（ダイクストラ）", grid, Buildable() with { Estimate = false });
            foreach (int guess in new[] { 100, percent })
            {
                var costs = Measure.Choices(random: 200, orders: 60).Where(c => c.Estimate).Select(c => Search.Find(grid, Buildable() with
                    { CheapestPercent = guess, Tie = c.Tie, WayOrder = c.WayOrder, ReplaceEqual = c.ReplaceEqual, Seed = c.Seed })!.Cost / 100.0).ToList();
                Console.WriteLine($"見積もり 1 m に {guess / 100.0} m で、同じ費用のときの選び方を {costs.Count} 通りに変える: 費用 {costs.Min():0.0}〜{costs.Max():0.0} m 分");
            }
        }
    }

    public static IEnumerable<Box> AsThings(Grid grid, Route route) => route.Places.Select(p =>
    {
        var (x, y, z) = grid.Cm(p);
        const int r = Ceiling.Diameter / 2;
        return new Box("先のダクト", x - r, y - r, z - r, x + r, y + r, z + r);
    });

    // 2 本のダクトを、1 本ずつ通す。先に通した 1 本が、次の障害物になる
    public static void Two()
    {
        var one = (Ceiling.Fan, Ceiling.Hood);
        var two = (Ceiling.Fan2, Ceiling.Hood2);
        OneByOne("1 本目 → 2 本目", one, two);
        OneByOne("2 本目 → 1 本目", two, one);
        Console.WriteLine("■ 先に通すほうを、同じ費用の別の道に替えてみる");
        Try("1 本目 → 2 本目", one, two);
        Try("2 本目 → 1 本目", two, one);
        Try("1 本目 → 3 本目", one, (Ceiling.Fan3, Ceiling.Hood3));

        static void OneByOne(string name, params ((int, int, int) From, (int, int, int) To)[] ducts)
        {
            Console.WriteLine($"■ {name}");
            var placed = new List<Box>();
            int failed = 0, length = 0, bends = 0;
            foreach (var (from, to) in ducts)
            {
                Grid grid = Grid.Of(from, to, other: placed);
                Route? route = Search.Find(grid, Buildable());
                Print(from == Ceiling.Fan ? "1 本目" : "2 本目", grid, route);
                if (route == null) { failed++; continue; }
                placed.AddRange(AsThings(grid, route));
                length += route.Length;
                bends += route.Bends;
            }
            Console.WriteLine($"  合計 {length / 100.0} m、曲がり {bends} 回、通せなかった数 {failed}");
        }

        static void Try(string name, ((int, int, int) From, (int, int, int) To) first, ((int, int, int) From, (int, int, int) To) second)
        {
            Grid grid = Grid.Of(first.From, first.To);
            var seen = new Dictionary<string, string>();
            foreach (Rules c in Measure.Choices(random: 200, orders: 60))
            {
                Route a = Search.Find(grid, Buildable() with { Tie = c.Tie, WayOrder = c.WayOrder, ReplaceEqual = c.ReplaceEqual, Estimate = c.Estimate, Seed = c.Seed })!;
                string key = string.Join(",", a.Places);
                if (seen.ContainsKey(key)) continue;
                Route? b = Search.Find(Grid.Of(second.From, second.To, other: AsThings(grid, a)), Buildable());
                seen[key] = b == null ? "通せない" : $"{b.Length / 100.0} m・曲がり {b.Bends} 回";
            }
            Route alone = Search.Find(Grid.Of(second.From, second.To), Buildable())!;
            Console.WriteLine($"  {name}: 先の道は {seen.Count} 本。後の道は " + string.Join("、", seen.Values.GroupBy(v => v).Select(g => $"「{g.Key}」が {g.Count()} 本")) +
                $"（後の道だけなら {alone.Length / 100.0} m・曲がり {alone.Bends} 回）");
        }
    }

    static Route Say(string name, Grid grid, Rules rules)
    {
        Route? route = Search.Find(grid, rules);
        Print(name, grid, route);
        return route!;
    }

    static void Print(string name, Grid grid, Route? route)
    {
        Console.WriteLine($"{name}");
        if (route == null) { Console.WriteLine("  道なし"); return; }
        var straights = Search.Straights(grid, route.Places).Select(c => c * grid.Cell / 100.0).ToList();
        const int r = Ceiling.Diameter / 2;
        var cm = route.Places[1..^1].Select(grid.Cm).ToList();
        int outside = cm.Count(p => !Ceiling.Inside(p.X, p.Y, p.Z, r)), hits = cm.Count(p => Ceiling.Things.Any(b => b.Hits(p.X, p.Y, p.Z, r)));
        Console.WriteLine($"  {route.Length / 100.0:0.0} m、曲がり {route.Bends} 回、費用 {route.Cost / 100.0:0.0} m 分、調べた点 {route.Looked:N0}" +
            $"、いちばん短いまっすぐ {straights.Min():0.0} m{(outside + hits > 0 ? $"、太さを入れると、壁や 3 m の線からはみ出す点 {outside}、物にめり込む点 {hits}" : "")}");
        if (route.Bends <= 8) Console.WriteLine("  " + string.Join(" → ", Corners(grid, route).Select(c => $"({c.X / 100.0}, {c.Y / 100.0}, {c.Z / 100.0})")));
    }

    public static IEnumerable<(int X, int Y, int Z)> Corners(Grid grid, Route route)
    {
        int[] p = route.Places;
        for (int i = 0; i < p.Length; i++)
            if (i == 0 || i == p.Length - 1 || Search.WayBetween(grid, p[i - 1], p[i]) != Search.WayBetween(grid, p[i], p[i + 1]))
                yield return grid.Cm(p[i]);
    }

    // 上から見た絵と、手前の横から見た絵。1 文字が 50 cm
    static void Draw(Grid grid, Route route)
    {
        var on = route.Places.Select(grid.At).ToList();
        Console.WriteLine("上から見た絵（右が x、上が奥。# は梁・空調機・管）");
        for (int y = grid.SizeY - 1; y >= 0; y--)
            Console.WriteLine("  " + string.Concat(Enumerable.Range(0, grid.SizeX).Select(x => on.Any(p => p.X == x && p.Y == y) ? 'o'
                : Ceiling.Things.Any(b => x * 50 >= b.X1 - 20 && x * 50 <= b.X2 + 20 && y * 50 >= b.Y1 && y * 50 <= b.Y2) ? '#' : '.')));
        Console.WriteLine("横から見た絵（右が x、上が高いほう。下の端が 3 m、上の端が 6 m）");
        for (int z = grid.SizeZ - 1; z >= 0; z--)
            Console.WriteLine("  " + string.Concat(Enumerable.Range(0, grid.SizeX).Select(x => on.Any(p => p.X == x && p.Z == z) ? 'o'
                : Ceiling.Things[..3].Any(b => x * 50 >= b.X1 - 20 && x * 50 <= b.X2 + 20 && z * 50 + 300 >= b.Z1) ? '#' : '.')));
    }
}
