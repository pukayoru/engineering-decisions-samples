static class Demo
{
    static string Sec(double ms) => $"{ms / 1000:F1} 秒";

    // 動画の倉庫。荷受け口から出荷口まで
    public static void InWarehouse()
    {
        var grid = Grid.FromWarehouse();
        var roads = grid.Roads();
        int start = grid.At(Warehouse.Receiving), goal = grid.At(Warehouse.Shipping);

        Console.WriteLine("■ 同じ地図で比べる");
        var app = Line("アプリの A*（1 m に 1 秒で見積もる）", Search.AStar(roads, start, goal, grid.Remaining(goal, 10)));
        var ruler = Line("ものさし（見積もりなしのダイクストラ）", Search.Ruler(roads, start, goal));
        var right = Line("直した A*（1 m に 0.5 秒で見積もる）", Search.AStar(roads, start, goal, grid.Remaining(goal, grid.Fastest)));
        Line("見積もりを 0 にした、同じ A*", Search.AStar(roads, start, goal, _ => 0));

        Console.WriteLine("■ 倉庫の人の道を、アプリの地図の上で足す");
        int[] known = Walk(grid, (150, 550), (150, 1150), (2250, 1150), (2250, 550));
        Console.WriteLine($"  {(known.Length - 1) * grid.Cell / 100.0:F1} m  {Sec(Search.Add(roads, known))}");

        Console.WriteLine("■ 見積もりの検査");
        int[] truth = Search.Repeat(roads, goal);       // 行き先から広げて、全部の点の、本当の残り
        foreach (int speed in new[] { 10, 5 })
        {
            var estimate = grid.Remaining(goal, speed);
            int[] can = [.. Enumerable.Range(0, truth.Length).Where(p => truth[p] != int.MaxValue)];
            Console.WriteLine($"  1 m に {speed / 10.0:F1} 秒: 本当の残りを超えた点 {can.Count(p => estimate(p) > truth[p]):N0} / {can.Length:N0}、"
                + $"1 歩で減りすぎる所 {Search.DropsTooMuch(roads, goal, estimate):N0}");
        }
        int entrance = grid.At((150, 1150));
        Console.WriteLine($"  上の通路の入口: ここまで {Sec(Search.Ruler(roads, start, entrance).Time)}、本当の残り {Sec(truth[entrance])}、"
            + $"見積もり {Sec(grid.Remaining(goal, 10)(entrance))}（直すと {Sec(grid.Remaining(goal, 5)(entrance))}）");

        Console.WriteLine("■ 地図の側に、費用を付け忘れたとき（上の通路の速さを入れない）");
        var forgot = Grid.FromWarehouse();
        for (int p = 0; p < forgot.Speed.Length; p++) forgot.Speed[p] = Math.Max(forgot.Speed[p], 10);
        var wrongRoads = forgot.Roads();
        Line("A*（1 m に 1 秒で見積もる）", Search.AStar(wrongRoads, start, goal, grid.Remaining(goal, 10)));
        Line("ものさし", Search.Ruler(wrongRoads, start, goal));
        Console.WriteLine($"  倉庫の人の道を、この地図で足すと {Sec(Search.Add(wrongRoads, known))}");

        Console.WriteLine("■ 絵（1 文字は横 0.4 m、縦 0.8 m。* 道、o 調べた所、. まだの所、# 台車の中心が入れない所）");
        Draw("アプリの A*", grid.Remaining(goal, 10));
        Draw("直した A*", grid.Remaining(goal, 5));

        Answer Line(string what, Answer a)
        {
            if (Search.Add(roads, a.Path!) is int real && real != a.Time && a.Path!.Length > 0)
                what += $"  ※ 正しい地図で足すと {Sec(real)}";
            Console.WriteLine($"  {(a.Path!.Length - 1) * grid.Cell / 100.0:F1} m  {Sec(a.Time)}  調べた点 {a.Looked,5:N0}  … {what}");
            return a;
        }

        void Draw(string what, Func<int, int> estimate)
        {
            var looked = new HashSet<int>();
            var path = Search.AStar(roads, start, goal, estimate, (p, _, _) => looked.Add(p)).Path!.ToHashSet();
            Console.WriteLine($"  {what}");
            for (int y = grid.Rows - 2; y >= 0; y -= 4)
                Console.WriteLine("  " + string.Concat(Enumerable.Range(0, grid.Columns / 2).Select(x =>
                {
                    int[] cells = [.. from dy in Enumerable.Range(0, 4) from dx in Enumerable.Range(0, 2)
                        where y - dy >= 0 select (y - dy) * grid.Columns + x * 2 + dx];
                    return cells.Any(path.Contains) ? '*' : cells.Any(looked.Contains) ? 'o' : cells.Any(p => grid.Open[p]) ? '.' : '#';
                })));
        }
    }

    // 曲がり角をつないで、マスの列にする
    static int[] Walk(Grid grid, params (int X, int Y)[] corners)
    {
        var path = new List<int> { grid.At(corners[0]) };
        for (int i = 1; i < corners.Length; i++)
        {
            int step = Math.Sign(corners[i].X - corners[i - 1].X) + Math.Sign(corners[i].Y - corners[i - 1].Y) * grid.Columns;
            while (path[^1] != grid.At(corners[i])) path.Add(path[^1] + step);
        }
        return [.. path];
    }

    // 倉庫を 10 個の点にまとめた、手で追える例。時間は、倉庫のマス目を通ったときと同じ
    static readonly (string Name, int X, int Y)[] Points =
    [
        ("荷受け口", 150, 550), ("まん中の入口", 150, 650), ("まん中の出口", 2250, 650),
        ("下の入口", 150, 250), ("下の途中", 1210, 250), ("下の出口", 2250, 250),
        ("上の入口", 150, 1150), ("上の途中", 1210, 1150), ("上の出口", 2250, 1150), ("出荷口", 2250, 550),
    ];

    public static void Trace()
    {
        var grid = Grid.FromWarehouse();
        var cells = grid.Roads();
        var roads = new List<(int, int)>[Points.Length];
        for (int p = 0; p < roads.Length; p++) roads[p] = [];
        foreach (var (a, b) in new[] { (0, 1), (1, 2), (2, 9), (0, 3), (3, 4), (4, 5), (5, 9), (0, 6), (6, 7), (7, 8), (8, 9) })
        {
            int time = Search.Add(cells, Walk(grid, (Points[a].X, Points[a].Y), (Points[b].X, Points[b].Y)));
            roads[a].Add((b, time));
            roads[b].Add((a, time));
            Console.WriteLine($"  {Points[a].Name} — {Points[b].Name}: {time / 1000.0:F2} 秒");
        }
        foreach (int speed in new[] { 10, 5 })
        {
            Console.WriteLine($"■ 1 m に {speed / 10.0:F1} 秒で見積もる（かかった時間 + 見積もり = 合計）");
            int Estimate(int p) => (Math.Abs(Points[p].X - 2250) + Math.Abs(Points[p].Y - 550)) * speed;
            string Text(int p, int time) => $"{Points[p].Name} {time / 1000.0:F2} + {Estimate(p) / 1000.0:F2} = {(time + Estimate(p)) / 1000.0:F2}";
            int step = 0;
            var answer = Search.AStar([.. roads.Select(r => r.ToArray())], 0, 9, Estimate, (here, time, candidates) =>
            {
                step++;
                var others = candidates.UnorderedItems.OrderBy(c => c.Priority).Select(c => Text(c.Element.Point, c.Element.Time));
                Console.WriteLine($"  {step}. 候補: {string.Join("、", others.Prepend(Text(here, time)))}");
                Console.WriteLine($"     → {Points[here].Name}を取り出す");
            });
            Console.WriteLine($"  答え: {string.Join(" → ", answer.Path!.Select(p => Points[p].Name))}、{answer.Time / 1000.0:F1} 秒、取り出した点 {answer.Looked}");
        }
    }

    // 見積もりは超えていないのに、調べ直さないと外れる、いちばん小さな例。点は 4 つ
    public static void Again()
    {
        string[] name = ["出発", "A", "B", "行き先"];
        int[] estimate = [0, 0, 6, 0];
        (int, int)[][] roads = [[(1, 3), (2, 1)], [(0, 3), (2, 1), (3, 5)], [(0, 1), (1, 1)], [(1, 5)]];
        int[] truth = Search.Repeat(roads, 3);
        for (int p = 0; p < 4; p++) Console.WriteLine($"  {name[p]}: 見積もり {estimate[p]}、本当の残り {truth[p]}");
        Console.WriteLine($"  1 歩で減りすぎる所: {Search.DropsTooMuch(roads, 3, p => estimate[p])}");
        Show("調べ直す", Search.AStar(roads, 0, 3, p => estimate[p]));
        Show("調べ直さない", Search.Broken(roads, 0, 3, p => estimate[p], neverAgain: true));
        void Show(string what, Answer a) => Console.WriteLine($"  {what}: {string.Join(" → ", a.Path!.Select(p => name[p]))}、{a.Time} 秒");
    }
}
