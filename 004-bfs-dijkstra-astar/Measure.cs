using System.Diagnostics;

static class Measure
{
    // 見積もりを使わない別の解き方（全部の隣どうしを、変わらなくなるまで比べ直す）と、答えを突き合わせる
    public static void Check()
    {
        int maps = 0, noWay = 0, wrong = 0, greedyLonger = 0;
        foreach (var (map, start, goal) in Cases())
        {
            maps++;
            int[] fewest = Settle(map, start, countSteps: true), fastest = Settle(map, start, countSteps: false);
            var four = Demo.Four(map, goal, Demo.FastestMsPerCm).Select(m => Searches.Search(map, start, goal, m.Rule)).ToArray();
            Found straight = Searches.Search(map, start, goal, Searches.ByAStarStraight(map, goal, Demo.FastestMsPerCm));
            Found queue = Searches.Breadth(map, start, goal), depth = Searches.Depth(map, start, goal);
            if (fastest[goal] == int.MaxValue)
            {
                noWay++;
                if (four.Append(queue).Append(depth).Any(f => f.Reached) || Searches.Reach(map, start).Contains(goal)) wrong++;
                continue;
            }
            if (!four.Append(queue).Append(depth).All(f => f.Reached && Walkable(map, f))) wrong++;
            if (four[0].Steps[goal] != fewest[goal] || queue.Steps[goal] != fewest[goal]) wrong++;
            if (four[1].Ms[goal] != fastest[goal] || four[2].Ms[goal] != fastest[goal] || straight.Ms[goal] != fastest[goal]) wrong++;
            if (four[3].Ms[goal] < fastest[goal] || depth.Ms[goal] < fastest[goal]) wrong++;
            if (four[3].Ms[goal] > fastest[goal]) greedyLonger++;
        }
        Console.WriteLine($"地図 {maps:N0} 枚（うち、道なし {noWay}）。貪欲が最短を外した地図 {greedyLonger:N0}");
        Console.WriteLine($"食い違い: {wrong}");

        // 出口から 1 回広げた時間と、それぞれの点から出口まで 1 回ずつ求めた時間
        Grid flow = Maps.Warehouse(upperFlow: true);
        int exit = flow.At(Warehouse.Shipping), different = 0, points = 0;
        int[] field = Searches.Search(flow.Reversed(), exit, -1, Searches.ByDijkstra).Ms;
        for (int at = 0; at < flow.Open.Length; at++)
            if (flow.Open[at]) { points++; if (Searches.Search(flow, at, exit, Searches.ByDijkstra).Ms[exit] != field[at]) different++; }
        Console.WriteLine($"出口から 1 回広げた時間: {points:N0} 点。食い違い: {different}");

        // 箱の積み直し。全部の積み方について、手数を決めて全部試す方法と比べる
        var goals = new HashSet<string> { "DBAC||" };
        var open = new Queue<string>(goals);
        while (open.TryDequeue(out string? here)) foreach (string n in Boxes.Next(here)) if (goals.Add(n)) open.Enqueue(n);
        int bad = goals.Count(g => { int n = Boxes.Fewest("DBAC||", g).Path.Length - 1; return !Within("DBAC||", g, n) || n > 0 && Within("DBAC||", g, n - 1); });
        Console.WriteLine($"箱の積み直し: {goals.Count} 通り。食い違い: {bad}");

        static bool Within(string at, string goal, int moves) =>
            at == goal || moves > 0 && Boxes.Next(at).Any(n => Within(n, goal, moves - 1));
    }

    static IEnumerable<(Grid, int, int)> Cases()
    {
        for (int seed = 1; seed <= 3000; seed++) yield return Maps.Small(seed);
        for (int seed = 1; seed <= 20; seed++)
        {
            yield return Maps.Scattered(seed, 0.10);
            yield return Maps.Scattered(seed, 0.35);
            yield return Maps.Pocket(seed);
        }
        Grid map = Maps.Warehouse();
        foreach (int goal in Maps.ShelfFronts(map).Append(map.At(Warehouse.Shipping))) yield return (map, map.At(Warehouse.Receiving), goal);
    }

    static int[] Settle(Grid map, int start, bool countSteps)
    {
        var far = Enumerable.Repeat(int.MaxValue, map.Open.Length).ToArray();
        far[start] = 0;
        for (bool changed = true; changed;)
        {
            changed = false;
            for (int at = 0; at < far.Length; at++)
                if (far[at] != int.MaxValue)
                    foreach (var (to, ms) in map.Next[at])
                        if (far[at] + (countSteps ? 1 : ms) < far[to]) { far[to] = far[at] + (countSteps ? 1 : ms); changed = true; }
        }
        return far;
    }

    // 道が隣どうしでつながっていて、足し直した時間と歩数が合うか
    static bool Walkable(Grid map, Found f)
    {
        int[] path = f.Path;
        int ms = 0;
        for (int i = 1; i < path.Length; i++)
        {
            int step = map.Next[path[i - 1]].Where(n => n.To == path[i]).Select(n => n.Ms).DefaultIfEmpty(-1).First();
            if (step < 0) return false;
            ms += step;
        }
        return path[0] == f.Start && path[^1] == f.Goal && ms == f.Ms[f.Goal] && path.Length - 1 == f.Steps[f.Goal];
    }

    public static readonly (string Name, Func<int, (Grid Map, int Start, int Goal)> Make)[] Kinds =
    [
        ("障害物が少ない（10%）", seed => Maps.Scattered(seed, 0.10)),
        ("障害物が多い（35%）", seed => Maps.Scattered(seed, 0.35)),
        ("コの字の壁", Maps.Pocket),
    ];

    // 3 種類の地図を、200 通りずつ
    public static void ThreeMaps()
    {
        const int Trials = 200;
        foreach (var (kind, make) in Kinds)
        {
            Console.WriteLine($"■ {kind}  {Trials} 通り");
            var maps = Enumerable.Range(1, Trials).Select(make).ToArray();
            int[] star = [.. maps.Select(m => Searches.Search(m.Map, m.Start, m.Goal, Searches.ByAStar(m.Map, m.Goal, 10)).Looked)];
            var best = maps.Select(m => Searches.Search(m.Map, m.Start, m.Goal, Searches.ByDijkstra).Ms[m.Goal]).ToArray();
            for (int i = 0; i < 4; i++)
            {
                var found = maps.Select(m => Searches.Search(m.Map, m.Start, m.Goal, Demo.Four(m.Map, m.Goal, 10)[i].Rule)).ToArray();
                double[] over = [.. found.Select((f, n) => 100.0 * f.Ms[maps[n].Goal] / best[n] - 100)];
                Console.WriteLine($"  調べた点 平均 {found.Average(f => f.Looked),5:N0} / 最多 {found.Max(f => f.Looked),5:N0}" +
                    $"  最短より 平均 {over.Average(),5:N1}% / 最悪 {over.Max(),5:N1}%（種 {Array.IndexOf(over, over.Max()) + 1}）  ぴったり最短 {over.Count(o => o == 0),3}  A* より多く調べた {found.Where((f, n) => f.Looked > star[n]).Count(),3}  {Demo.Four(maps[0].Map, 0, 10)[i].Name}");
            }
        }
    }

    // 行き先が何か所あると、ダイクストラ 1 回のほうが、調べる点が少なくなるか
    public static void Goals()
    {
        const int Trials = 1000;
        Grid map = Maps.Warehouse();
        int start = map.At(Warehouse.Receiving);
        int[] fronts = Maps.ShelfFronts(map);
        var log = new List<int>();
        int all = Searches.Search(map, start, -1, Searches.ByDijkstra, log).Looked;
        var turn = fronts.ToDictionary(f => f, f => log.IndexOf(f) + 1);        // 何番目に調べたか
        var star = fronts.ToDictionary(f => f, f => Searches.Search(map, start, f, Searches.ByAStar(map, f, Demo.FastestMsPerCm)).Looked);
        Console.WriteLine($"棚の前 {fronts.Length} か所から、行き先をくじで選ぶ。数ごとに {Trials:N0} 通り。全部に広げるダイクストラは {all:N0} 点");
        Console.WriteLine("  行き先    A* を 1 か所ずつ（平均 / 最多）   ダイクストラ 1 回、全部に着くまで（平均 / 最多）   ダイクストラのほうが少ない   いちばん近い 1 か所に着くまで（平均 / 最多）");
        foreach (int count in new[] { 1, 2, 3, 4, 5, 10, 20 })
        {
            var dice = new Random(count);
            var draws = Enumerable.Range(0, Trials).Select(_ => { int[] f = [.. fronts]; dice.Shuffle(f); return f[..count]; }).ToArray();
            int[] a = [.. draws.Select(d => d.Sum(f => star[f]))], b = [.. draws.Select(d => d.Max(f => turn[f]))], near = [.. draws.Select(d => d.Min(f => turn[f]))];
            Console.WriteLine($"  {count,3} か所  {a.Average(),7:N0} / {a.Max(),7:N0}   {b.Average(),7:N0} / {b.Max(),7:N0}   " +
                $"{100.0 * a.Zip(b).Count(p => p.Second < p.First) / Trials,5:N1}%   {near.Average(),7:N0} / {near.Max(),7:N0}");
        }
    }

    // 大勢が同じ出口へ。上の通路は、左から右へ人が流れていて、逆らうと 4 倍かかる
    public static void ToExit()
    {
        Grid map = Maps.Warehouse(upperFlow: true);
        int exit = map.At(Warehouse.Shipping);
        Found right = Searches.Search(map.Reversed(), exit, -1, Searches.ByDijkstra), wrong = Searches.Search(map, exit, -1, Searches.ByDijkstra);
        var all = Enumerable.Range(0, map.Open.Length).Where(at => map.Open[at] && at != exit).ToArray();
        // 間違えた表の矢印のとおりに、出口まで歩いたときの、本当の時間
        int Walk(int at)
        {
            int ms = 0;
            for (; at != exit; at = wrong.From[at]) ms += map.Next[at].First(n => n.To == wrong.From[at]).Ms;
            return ms;
        }
        var walk = all.Select(at => (Shown: wrong.Ms[at], Walked: Walk(at), Best: right.Ms[at])).ToArray();
        Console.WriteLine($"出口から 1 回広げる: 調べた点 {right.Looked:N0}。出口のほかの {all.Length:N0} 点の全部の道が決まる");
        Console.WriteLine($"帰りの時間のまま広げると、表の時間が違う点 {walk.Count(w => w.Shown != w.Best):N0}（{100.0 * walk.Count(w => w.Shown != w.Best) / all.Length:N1}%）、遠回りになる点 {walk.Count(w => w.Walked > w.Best):N0}（{100.0 * walk.Count(w => w.Walked > w.Best) / all.Length:N1}%）");
        Console.WriteLine($"  遠回りの分: 全部の点の平均 {walk.Average(w => 100.0 * w.Walked / w.Best - 100):N1}%、最悪 {walk.Max(w => 100.0 * w.Walked / w.Best - 100):N1}%");
        foreach (var (name, cm) in new[] { ("荷受け口", Warehouse.Receiving), ("梱包台", Warehouse.Packing), ("台車置き場", Warehouse.CartPark) })
        {
            int at = map.At(cm);
            Console.WriteLine($"  {name}から出荷口: 正しい表 {right.Ms[at] / 1000.0:N1} 秒 / 間違えた表 {wrong.Ms[at] / 1000.0:N1} 秒、そのとおり歩くと {Walk(at) / 1000.0:N1} 秒");
        }
    }

    // 倉庫で、荷受け口から出荷口まで
    public static void TimeFour()
    {
        foreach (bool even in new[] { false, true })
        {
            Grid map = Maps.Warehouse(even);
            Console.WriteLine(even ? "■ どこも同じ速さなら" : "■ 場所ごとに速さが違う倉庫");
            Times([(map, map.At(Warehouse.Receiving), map.At(Warehouse.Shipping))], even ? 10 : 5, 1001);
        }
    }

    public static void TimeMaps()
    {
        foreach (var (kind, make) in Kinds)
        {
            Console.WriteLine($"■ {kind}  50 通り");
            Times([.. Enumerable.Range(1, 50).Select(make)], 10, 51);
        }
    }

    // 地図ごとに rounds 回動かした中央値を出し、その平均と最長を出す。方法は 1 回ごとに交代で動かす
    static void Times((Grid Map, int Start, int Goal)[] maps, int msPerCm, int rounds)
    {
        string[] names = [.. Demo.Four(maps[0].Map, 0, msPerCm).Select(f => f.Name), "幅優先（Queue）"];
        var medians = names.Select(_ => new List<double>()).ToArray();
        var looked = new long[names.Length];
        foreach (var (map, start, goal) in maps)
        {
            var rules = Demo.Four(map, goal, msPerCm);
            var times = names.Select(_ => new double[rounds]).ToArray();
            for (int round = -5; round < rounds; round++)       // はじめの 5 回は捨てる
                for (int i = 0; i < names.Length; i++)
                {
                    long from = Stopwatch.GetTimestamp();
                    Found f = i < 4 ? Searches.Search(map, start, goal, rules[i].Rule) : Searches.Breadth(map, start, goal);
                    double us = Stopwatch.GetElapsedTime(from).TotalMicroseconds;
                    if (round >= 0) times[i][round] = us;
                    if (round == 0) looked[i] += f.Looked;
                }
            for (int i = 0; i < names.Length; i++) { Array.Sort(times[i]); medians[i].Add(times[i][rounds / 2]); }
        }
        for (int i = 0; i < names.Length; i++)
        {
            double each = medians[i].Average(), points = (double)looked[i] / maps.Length;
            Console.WriteLine($"  平均 {each,6:N0} マイクロ秒 / 最長 {medians[i].Max(),6:N0}   調べた点の平均 {points,6:N0}   1 点あたり {1000 * each / points,4:N0} ナノ秒  {names[i]}");
        }
    }

    // 行き先の数ごとに、A* をその数だけ動かす時間と、全部に広げるダイクストラ 1 回の時間
    public static void TimeGoals()
    {
        Grid map = Maps.Warehouse();
        int start = map.At(Warehouse.Receiving);
        int[] fronts = Maps.ShelfFronts(map);
        foreach (int count in new[] { -1, 0, 1, 2, 3, 4, 5, 10 })
        {
            var times = new List<double>();
            var dice = new Random(1);
            for (int round = -20; round < 500; round++)
            {
                dice.Shuffle(fronts);
                long from = Stopwatch.GetTimestamp();
                if (count == 0) Searches.Search(map, start, -1, Searches.ByDijkstra);
                if (count == -1) Searches.Search(map, start, fronts[0], Searches.ByDijkstra);
                foreach (int goal in fronts[..Math.Max(count, 0)]) Searches.Search(map, start, goal, Searches.ByAStar(map, goal, Demo.FastestMsPerCm));
                if (round >= 0) times.Add(Stopwatch.GetElapsedTime(from).TotalMicroseconds);
            }
            times.Sort();
            Console.WriteLine($"  中央値 {times[250],6:N0} マイクロ秒 / 95% はこれ以下 {times[475],6:N0}   平均 {times.Average(),6:N0}   {(count switch { -1 => "ダイクストラを 1 か所ぶん（着いたら止める）", 0 => "ダイクストラ 1 回（全部に広げる）", _ => $"A* を {count} か所ぶん" })}");
        }
    }
}
