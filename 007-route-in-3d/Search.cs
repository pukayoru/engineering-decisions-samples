// 1 つの点に、何を覚えさせるか。これを「状態」と呼ぶ。
enum Memory { Place, PlaceAndWay, PlaceWayAndStraight }

// 同じ費用の候補が並んだとき、どれを先に取り出すか。Leave は PriorityQueue に任せる
enum Tie { Leave, OldFirst, NewFirst, Random }

record Rules(Memory Memory, int BendCost = 0)
{
    public int MinStraight { get; init; } = 0;      // 曲がりと曲がりの間の、最低のマス数。0 なら、角のまま曲がる
    public int MinEnd { get; init; } = 0;           // 口から最初の曲がり、最後の曲がりから口までの、最低のマス数
    public int CheapestPercent { get; init; } = 100; // 見積もりに使う、いちばん安い 1 歩の割合
    public bool Estimate { get; init; } = true;     // false なら、見積もりなし（ダイクストラ）
    // 同じ費用のときの選び方。答えの良さではなく、「同じ費用のどれが出るか」だけを変えるはずのもの
    public Tie Tie { get; init; } = Tie.Leave;
    public int[] WayOrder { get; init; } = [0, 1, 2, 3, 4, 5];
    public bool ReplaceEqual { get; init; } = false;
    public int Seed { get; init; } = 1;
}

record Route(int[] Places, int Length, int Bends, int Cost, int Looked);

static class Search
{
    readonly record struct State(int Place, int Way, int Straight);     // Way = どちら向きに着いたか、Straight = 曲がってから進んだマス数

    public static Route? Find(Grid grid, Rules rules)
    {
        int cap = Math.Max(1, Math.Max(rules.MinStraight, rules.MinEnd));
        // ★ ここが「1 つの点」の決め方。同じ番号になる 2 つは、安いほうだけが残る
        int Key(State s) => rules.Memory switch
        {
            Memory.Place => s.Place,
            Memory.PlaceAndWay => s.Place * 7 + s.Way + 1,
            _ => (s.Place * 7 + s.Way + 1) * (cap + 1) + s.Straight,
        };
        int keys = grid.Free.Length * (rules.Memory == Memory.Place ? 1 : rules.Memory == Memory.PlaceAndWay ? 7 : 7 * (cap + 1));

        var best = new int[keys];
        var from = new int[keys];
        var at = new State[keys];                   // その番号で、いま残っている状態
        var done = new bool[keys];
        Array.Fill(best, int.MaxValue);
        var queue = new PriorityQueue<State, (int, int)>();
        var dice = new Random(rules.Seed);
        int count = 0, looked = 0;
        var goal = grid.At(grid.Goal);

        void Add(State s, int cost, int fromKey)
        {
            int key = Key(s);
            if (done[key] || cost > best[key] || cost == best[key] && !rules.ReplaceEqual) return;
            (best[key], from[key], at[key]) = (cost, fromKey, s);
            count++;
            queue.Enqueue(s, (cost + Left(s.Place), rules.Tie switch { Tie.Leave => 0, Tie.OldFirst => count, Tie.NewFirst => -count, _ => dice.Next() }));
        }

        int Left(int id)
        {
            if (!rules.Estimate) return 0;
            var (x, y, z) = grid.At(id);
            return (Math.Abs(x - goal.X) + Math.Abs(y - goal.Y) + Math.Abs(z - goal.Z)) * grid.Cell * rules.CheapestPercent / 100;
        }

        Add(new State(grid.Start, -1, Math.Max(0, rules.MinStraight - rules.MinEnd)), 0, -1);
        while (queue.TryDequeue(out State here, out _))
        {
            int key = Key(here);
            if (done[key] || here != at[key]) continue;
            done[key] = true;
            looked++;
            if (here.Place == grid.Goal && here.Straight >= rules.MinEnd) return Trace(key);

            foreach (int way in rules.WayOrder)
            {
                int to = grid.Next(here.Place, way);
                if (to < 0 || here.Way >= 0 && Grid.Opposite(way, here.Way)) continue;
                bool bend = here.Way >= 0 && way != here.Way;
                if (bend && rules.MinStraight > 0 && !CanBend(grid, rules, here.Place, here.Way, way, here.Straight)) continue;
                int cost = best[key] + grid.Cell * grid.Percent[to] / 100 + (bend ? rules.BendCost : 0);
                Add(new State(to, way, Math.Min(cap, bend ? 1 : here.Straight + 1)), cost, key);
            }
        }
        return null;        // この地図には、決まりを守る道がない

        Route Trace(int last)
        {
            var places = new List<int>();
            for (int k = last; k >= 0; k = from[k]) places.Add(at[k].Place);
            places.Reverse();
            return new Route([.. places], (places.Count - 1) * grid.Cell, Bends(grid, places), best[last], looked);
        }
    }

    static bool CanBend(Grid grid, Rules rules, int place, int from, int to, int straight) =>
        straight >= rules.MinStraight && (grid.RoundFits == null || grid.RoundFits[place * 36 + from * 6 + to]);

    // 別の作り方。1 マスずつではなく、「決めた長さ以上のまっすぐ」を 1 歩にする。覚えるのは、場所と向きだけで済む。
    // 上の Find と答えが同じになるかを確かめるのに使う（見積もりなし）。
    public static int? CostByStraights(Grid grid, Rules rules, bool round = true)
    {
        var best = new Dictionary<(int Place, int Way), int>();
        var queue = new PriorityQueue<(int Place, int Way), int>();
        queue.Enqueue((grid.Start, -1), 0);
        while (queue.TryDequeue(out var here, out int soFar))
        {
            if (here.Place == grid.Goal && here.Way >= 0) return soFar;
            if (!best.TryAdd(here, soFar)) continue;
            for (int way = 0; way < 6; way++)
            {
                if (here.Way >= 0 && (way / 2 == here.Way / 2 || round && grid.RoundFits != null && !grid.RoundFits[here.Place * 36 + here.Way * 6 + way])) continue;
                int cost = soFar + (here.Way >= 0 ? rules.BendCost : 0);
                int cells = 0;
                for (int to = grid.Next(here.Place, way); to >= 0; to = grid.Next(to, way))
                {
                    cells++;
                    cost += grid.Cell * grid.Percent[to] / 100;
                    bool last = to == grid.Goal, first = here.Way < 0;
                    int need = first && last ? Math.Max(1, 2 * rules.MinEnd - rules.MinStraight) : first || last ? rules.MinEnd : rules.MinStraight;
                    if (cells >= need) queue.Enqueue((to, way), cost);
                }
            }
        }
        return null;
    }

    public static int WayBetween(Grid grid, int a, int b)
    {
        var (p, q) = (grid.At(a), grid.At(b));
        return Array.IndexOf(Grid.Ways, (q.X - p.X, q.Y - p.Y, q.Z - p.Z));
    }

    public static int Bends(Grid grid, IReadOnlyList<int> places)
    {
        int bends = 0;
        for (int i = 2; i < places.Count; i++)
            if (WayBetween(grid, places[i - 2], places[i - 1]) != WayBetween(grid, places[i - 1], places[i])) bends++;
        return bends;
    }

    // まっすぐな所ごとのマス数
    public static List<int> Straights(Grid grid, int[] places)
    {
        var cells = new List<int> { 1 };
        for (int i = 2; i < places.Length; i++)
            if (WayBetween(grid, places[i - 2], places[i - 1]) != WayBetween(grid, places[i - 1], places[i])) cells.Add(1);
            else cells[^1]++;
        return cells;
    }
}
