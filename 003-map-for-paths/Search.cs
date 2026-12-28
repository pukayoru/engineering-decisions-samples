// 道を探す所。どの地図でも、この 1 つを使う。地図が決めるのは「点はどこか」「どの点の隣がどれか」だけ。
class Map
{
    public readonly List<Spot> Points = [];
    public readonly List<List<(int To, double Cost)>> Next = [];

    public int Add(Spot p) { Points.Add(p); Next.Add([]); return Points.Count - 1; }
    public void Link(int a, int b, double cost) { Next[a].Add((b, cost)); Next[b].Add((a, cost)); }
    public int Nearest(Spot p) => Enumerable.Range(0, Points.Count).MinBy(i => Points[i].To(p));
}

enum Method { BreadthFirst, Dijkstra, AStar }

static class Search
{
    // Cost は道の費用（ふつうは長さ cm）。道がなければ無限大。Looked は、取り出して調べた点の数
    public static (double Cost, int[] Path, int Looked) Run(Map map, int start, int goal, Method method = Method.AStar)
    {
        int n = map.Points.Count, looked = 0;
        var cost = new double[n];
        var steps = new int[n];
        var from = new int[n];
        var done = new bool[n];
        Array.Fill(cost, double.PositiveInfinity);
        var waiting = new PriorityQueue<int, double>();
        cost[start] = 0;
        from[start] = -1;
        waiting.Enqueue(start, 0);
        while (waiting.TryDequeue(out int here, out _))
        {
            if (done[here]) continue;
            done[here] = true;
            looked++;
            if (here == goal) break;
            foreach (var (to, length) in map.Next[here])
            {
                bool better = method == Method.BreadthFirst
                    ? double.IsInfinity(cost[to]) : cost[here] + length < cost[to];
                if (!better) continue;
                cost[to] = cost[here] + length;
                steps[to] = steps[here] + 1;
                from[to] = here;
                waiting.Enqueue(to, method switch
                {
                    Method.BreadthFirst => steps[to],
                    Method.Dijkstra => cost[to],
                    _ => cost[to] + map.Points[to].To(map.Points[goal]),
                });
            }
        }
        if (double.IsInfinity(cost[goal])) return (cost[goal], [], looked);
        var path = new List<int>();
        for (int at = goal; at >= 0; at = from[at]) path.Add(at);
        path.Reverse();
        return (cost[goal], [.. path], looked);
    }
}
