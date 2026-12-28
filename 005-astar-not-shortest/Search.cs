// 道の探し方。地図は「点ごとの、隣の点と、そこまでの時間（ミリ秒）」の表 roads で受け取る。
// どれも同じ roads を見る。候補の持ち方、止め方、見積もりは、共有しない。
sealed record Answer(int[]? Path, int Time, int Looked);

static class Search
{
    public delegate void Watch(int here, int time, PriorityQueue<(int Point, int Time), int> candidates);

    // A*。estimate は「その点から行き先まで、あと何ミリ秒か」の見積もり
    public static Answer AStar((int To, int Time)[][] roads, int start, int goal, Func<int, int> estimate, Watch? watch = null)
    {
        int[] soFar = Fill(roads.Length, int.MaxValue), from = Fill(roads.Length, -1);
        int looked = 0;
        var candidates = new PriorityQueue<(int Point, int Time), int>();
        soFar[start] = 0;
        candidates.Enqueue((start, 0), estimate(start));
        while (candidates.TryDequeue(out var here, out _))
        {
            if (here.Time > soFar[here.Point]) continue;    // もっと早い行き方が、あとで見つかっていた
            looked++;
            watch?.Invoke(here.Point, here.Time, candidates);
            if (here.Point == goal) return new(Trace(from, goal), here.Time, looked);   // 取り出したときに、止める
            foreach (var (next, time) in roads[here.Point])
            {
                int arrive = here.Time + time;
                if (arrive >= soFar[next]) continue;
                (soFar[next], from[next]) = (arrive, here.Point);
                candidates.Enqueue((next, arrive), arrive + estimate(next));
            }
        }
        return new(null, int.MaxValue, looked);
    }

    // ものさし。見積もりを使わず、行き先を取り出すまで調べるダイクストラ。AStar のコードは呼ばない
    public static Answer Ruler((int To, int Time)[][] roads, int start, int goal)
    {
        var decided = new Dictionary<int, int>();           // 決まった点と、ひとつ手前
        var candidates = new PriorityQueue<(int Point, int From), int>();
        candidates.Enqueue((start, -1), 0);
        while (candidates.TryDequeue(out var here, out int time))
        {
            if (!decided.TryAdd(here.Point, here.From)) continue;
            if (here.Point == goal) return new(Trace(decided, goal), time, decided.Count);
            foreach (var (next, more) in roads[here.Point]) candidates.Enqueue((next, here.Point), time + more);
        }
        return new(null, int.MaxValue, decided.Count);
    }

    // ものさしの確かめ。候補も、止める条件も使わず、短くできる所がなくなるまで、全部の道を見直す
    public static int[] Repeat((int To, int Time)[][] roads, int start)
    {
        int[] best = Fill(roads.Length, int.MaxValue);
        best[start] = 0;
        for (bool better = true; better;)
        {
            better = false;
            for (int p = 0; p < roads.Length; p++)
                if (best[p] != int.MaxValue)
                    foreach (var (next, time) in roads[p])
                        if (best[p] + time < best[next]) { best[next] = best[p] + time; better = true; }
        }
        return best;
    }

    // 返ってきた道を、地図の上でたどり直して、時間を足す。つながっていない所があれば止まる
    public static int Add((int To, int Time)[][] roads, int[] path)
    {
        int sum = 0;
        for (int i = 1; i < path.Length; i++) sum += roads[path[i - 1]].Single(r => r.To == path[i]).Time;
        return sum;
    }

    // 見積もりの検査。隣へ 1 歩進んだとき、見積もりが、その 1 歩の時間より多く減る所を数える。
    // 行き先で 0、減りすぎる所が 0 なら、見積もりは本当の残りを超えない
    public static int DropsTooMuch((int To, int Time)[][] roads, int goal, Func<int, int> estimate)
    {
        if (estimate(goal) != 0) throw new ArgumentException("行き先の見積もりが 0 でない");
        return Enumerable.Range(0, roads.Length).Sum(p => roads[p].Count(r => estimate(p) - estimate(r.To) > r.Time));
    }

    // ★ わざと崩した A*。stopWhenSeen: 行き先が候補に入った時点で止める。neverAgain: 一度調べた点を、調べ直さない
    public static Answer Broken((int To, int Time)[][] roads, int start, int goal, Func<int, int> estimate,
        bool stopWhenSeen = false, bool neverAgain = false)
    {
        int[] soFar = Fill(roads.Length, int.MaxValue), from = Fill(roads.Length, -1);
        var done = new bool[roads.Length];
        int looked = 0;
        var candidates = new PriorityQueue<(int Point, int Time), int>();
        soFar[start] = 0;
        candidates.Enqueue((start, 0), estimate(start));
        while (candidates.TryDequeue(out var here, out _))
        {
            if (here.Time > soFar[here.Point]) continue;
            looked++;
            done[here.Point] = true;
            if (here.Point == goal) return new(Trace(from, goal), here.Time, looked);
            foreach (var (next, time) in roads[here.Point])
            {
                int arrive = here.Time + time;
                if (arrive >= soFar[next] || neverAgain && done[next]) continue;            // ★
                (soFar[next], from[next]) = (arrive, here.Point);
                if (stopWhenSeen && next == goal) return new(Trace(from, goal), arrive, looked);   // ★
                candidates.Enqueue((next, arrive), arrive + estimate(next));
            }
        }
        return new(null, int.MaxValue, looked);
    }

    public static int[] Fill(int count, int value) { var a = new int[count]; Array.Fill(a, value); return a; }

    public static int[] Trace(IReadOnlyList<int> from, int goal) => Trace(p => from[p], goal);
    static int[] Trace(Dictionary<int, int> from, int goal) => Trace(p => from[p], goal);
    static int[] Trace(Func<int, int> from, int goal)
    {
        var path = new List<int>();
        for (int p = goal; p >= 0; p = from(p)) path.Add(p);
        path.Reverse();
        return [.. path];
    }
}
