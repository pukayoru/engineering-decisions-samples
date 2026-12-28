// 次に取り出す順を決める数。小さいものから取り出す
delegate int Rule(int steps, int ms, int at);

// Goal が負なら、行ける所の全部に広げた結果
record Found(int Start, int Goal, int Looked, int[] Steps, int[] Ms, int[] From)
{
    public bool Reached => Goal >= 0 && (Goal == Start || From[Goal] >= 0);
    public int[] Path
    {
        get
        {
            var path = new List<int>();
            for (int at = Goal; at >= 0; at = From[at]) path.Add(at);
            path.Reverse();
            return [.. path];
        }
    }
}

static class Searches
{
    // 4 つの方法の違いは、この 1 行ずつだけ。msPerCm は、見積もりで「1 cm 進む時間」とする数
    public static Rule ByBreadth => (steps, ms, at) => steps;                                    // 幅優先
    public static Rule ByDijkstra => (steps, ms, at) => ms;                                      // ダイクストラ
    public static Rule ByAStar(Grid map, int goal, int msPerCm) =>
        (steps, ms, at) => ms + map.Between(at, goal) * msPerCm;                                 // A*
    public static Rule ByAStarStraight(Grid map, int goal, int msPerCm) =>
        (steps, ms, at) => ms + map.Straight(at, goal) * msPerCm;                                // A*（残りを直線で見積もる）
    public static Rule ByGreedy(Grid map, int goal) => (steps, ms, at) => map.Between(at, goal);  // 貪欲

    // 候補から 1 つ取り出し、隣を候補に足す
    public static Found Search(Grid map, int start, int goal, Rule rule, List<int>? log = null)
    {
        int looked = 0, count = map.Open.Length;
        int[] best = Filled(count, int.MaxValue), steps = new int[count], ms = Filled(count, int.MaxValue), from = Filled(count, -1);
        var open = new PriorityQueue<int, int>();       // 候補
        (best[start], ms[start]) = (0, 0);
        open.Enqueue(start, 0);
        while (open.TryDequeue(out int here, out int order))
        {
            if (order > best[here]) continue;           // もっと良い行き方が、あとから見つかった
            looked++;
            log?.Add(here);
            if (here == goal) break;
            foreach (var (next, stepMs) in map.Next[here])
            {
                int newSteps = steps[here] + 1, newMs = ms[here] + stepMs;
                int newOrder = rule(newSteps, newMs, next);         // ★ 違うのは、ここだけ
                if (newOrder >= best[next]) continue;
                (best[next], steps[next], ms[next], from[next]) = (newOrder, newSteps, newMs, here);
                open.Enqueue(next, newOrder);
            }
        }
        return new(start, goal, looked, steps, ms, from);
    }

    // 幅優先の、ふつうの書き方。先に入れたものから取り出すだけなので、優先度つきの列は要らない
    public static Found Breadth(Grid map, int start, int goal)
    {
        int looked = 0, count = map.Open.Length;
        int[] steps = Filled(count, -1), ms = new int[count], from = Filled(count, -1);
        var open = new Queue<int>();
        steps[start] = 0;
        open.Enqueue(start);
        while (open.TryDequeue(out int here))
        {
            looked++;
            if (here == goal) break;
            foreach (var (next, stepMs) in map.Next[here])
            {
                if (steps[next] >= 0) continue;         // もう候補に入れた
                (steps[next], ms[next], from[next]) = (steps[here] + 1, ms[here] + stepMs, here);
                open.Enqueue(next);
            }
        }
        return new(start, goal, looked, steps, ms, from);
    }

    // 深さ優先。進めるだけ進み、行き止まりで戻る
    public static Found Depth(Grid map, int start, int goal)
    {
        int looked = 0, count = map.Open.Length;
        int[] steps = Filled(count, -1), ms = new int[count], from = Filled(count, -1);
        var open = new Stack<(int At, int From, int Ms)>();
        open.Push((start, -1, 0));
        while (open.TryPop(out var c))
        {
            if (steps[c.At] >= 0) continue;
            (steps[c.At], ms[c.At], from[c.At]) = c.From < 0 ? (0, 0, -1) : (steps[c.From] + 1, ms[c.From] + c.Ms, c.From);
            looked++;
            if (c.At == goal) break;
            foreach (var (next, stepMs) in map.Next[c.At]) open.Push((next, c.At, stepMs));
        }
        return new(start, goal, looked, steps, ms, from);
    }

    // start から行ける所の全部。行き先がここに入っていなければ、道はない
    public static HashSet<int> Reach(Grid map, int start)
    {
        var seen = new HashSet<int> { start };
        var open = new Queue<int>(seen);
        while (open.TryDequeue(out int here))
            foreach (var (next, _) in map.Next[here])
                if (seen.Add(next)) open.Enqueue(next);
        return seen;
    }

    static int[] Filled(int count, int value) { var a = new int[count]; Array.Fill(a, value); return a; }
}
