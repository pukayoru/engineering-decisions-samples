// A* の本体は 1 つだけ。候補の持ち方（TOpen）、調べ終えた点の持ち方（TDone）、
// 前より早い行き方のときだけ候補に入れるか（onlyBetter）を差し替えて、時間を比べる。

readonly record struct Candidate(int Total, int Soonest, int Cell, int From);   // 合計の見込み、ここまでの時間、場所、ひとつ手前
record Answer(int Milliseconds, int Looked, int Added, int MostWaiting, int[] Route);     // 道の時間（-1 は道なし）、調べた点、候補に入れた回数、候補の最大の数

interface IOpen { int Count { get; } void Add(in Candidate c); bool TryTake(out Candidate c); }
interface IDone { void Add(int cell); bool Contains(int cell); }

static class Search
{
    public static Answer Find<TOpen, TDone>(Floor floor, int start, int goal, TOpen open, TDone done, bool onlyBetter, double weight = 1)
        where TOpen : struct, IOpen where TDone : struct, IDone
    {
        int looked = 0, added = 1, most = 1;
        var from = new int[floor.Count];
        var best = new int[floor.Count];
        Array.Fill(best, int.MaxValue);

        best[start] = 0;
        open.Add(new(Rest(start), 0, start, start));
        while (open.TryTake(out var now))                               // 合計の見込みが、いちばん早い候補
        {
            if (done.Contains(now.Cell)) continue;
            done.Add(now.Cell);
            from[now.Cell] = now.From;
            looked++;
            if (now.Cell == goal) return new(now.Soonest, looked, added, most, Trace(from, start, goal));
            for (int way = 0; way < 4; way++)
            {
                int next = floor.Next(now.Cell, way);
                if (next < 0 || done.Contains(next)) continue;
                int arrive = now.Soonest + floor.Step(now.Cell, next);
                if (onlyBetter && arrive >= best[next]) continue;       // 前と同じか、おそいなら入れない
                best[next] = arrive;
                open.Add(new(arrive + Rest(next), arrive, next, now.Cell));
                added++;
            }
            most = Math.Max(most, open.Count);
        }
        return new(-1, looked, added, most, []);

        int Rest(int cell) => weight == 1 ? floor.Rest(cell, goal) : (int)(floor.Rest(cell, goal) * weight);
    }

    // 正しい作り。weight は、見積もりを重くする倍率
    public static Answer Good(Floor floor, int start, int goal, double weight = 1) =>
        Find(floor, start, goal, Heap.New(), new Marks(floor.Count), onlyBetter: true, weight);

    static int[] Trace(int[] from, int start, int goal)
    {
        var route = new List<int> { goal };
        while (route[^1] != start) route.Add(from[route[^1]]);
        route.Reverse();
        return [.. route];
    }
}

// 候補の持ち方 3 つ
readonly struct SortEveryTime(List<Candidate> list) : IOpen     // 毎回、全部を並べ替えて、先頭を取る
{
    public static SortEveryTime New() => new([]);
    public int Count => list.Count;
    public void Add(in Candidate c) => list.Add(c);
    public bool TryTake(out Candidate c)
    {
        c = default;
        if (list.Count == 0) return false;
        list.Sort((a, b) => a.Total.CompareTo(b.Total));
        c = list[0];
        list.RemoveAt(0);
        return true;
    }
}

readonly struct ScanEveryTime(List<Candidate> list) : IOpen     // 毎回、端から全部見て、いちばん早いものを探す
{
    public static ScanEveryTime New() => new([]);
    public int Count => list.Count;
    public void Add(in Candidate c) => list.Add(c);
    public bool TryTake(out Candidate c)
    {
        c = default;
        if (list.Count == 0) return false;
        int first = 0;
        for (int i = 1; i < list.Count; i++)
            if (list[i].Total < list[first].Total) first = i;
        c = list[first];
        list[first] = list[^1];
        list.RemoveAt(list.Count - 1);
        return true;
    }
}

readonly struct Heap(PriorityQueue<Candidate, int> queue) : IOpen   // 優先度付きキュー。先頭だけが、いつも分かる
{
    public static Heap New() => new(new());
    public int Count => queue.Count;
    public void Add(in Candidate c) => queue.Enqueue(c, c.Total);
    public bool TryTake(out Candidate c) => queue.TryDequeue(out c, out _);
}

// 調べ終えた点の持ち方 3 つ
readonly struct DoneList(List<int> list) : IDone                // Contains は、端から順に見る
{
    public static DoneList New() => new([]);
    public void Add(int cell) => list.Add(cell);
    public bool Contains(int cell) => list.Contains(cell);
}

readonly struct DoneSet(HashSet<int> set) : IDone
{
    public static DoneSet New() => new([]);
    public void Add(int cell) => set.Add(cell);
    public bool Contains(int cell) => set.Contains(cell);
}

readonly struct Marks(int count) : IDone                        // 点の番号の所に、印を付けるだけ
{
    readonly bool[] mark = new bool[count];
    public void Add(int cell) => mark[cell] = true;
    public bool Contains(int cell) => mark[cell];
}
