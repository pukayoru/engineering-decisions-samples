// 道の側。道のつながりから、場所どうしの距離の表を作る。
class Roads(int count)
{
    readonly List<(int To, int Meters)>[] next =
        Enumerable.Range(0, count).Select(_ => new List<(int, int)>()).ToArray();

    public void OneWay(int from, int to, int meters) => next[from].Add((to, meters));

    public void BothWays(int a, int b, int meters)
    {
        OneWay(a, b, meters);
        OneWay(b, a, meters);
    }

    // ダイクストラ法。start から、ほかの全部の場所への、いちばん短い長さ。
    // from[x] は、x のひとつ手前の場所（最短の木）。
    public (int[] Meters, int[] From) ShortestFrom(int start)
    {
        var meters = Enumerable.Repeat(int.MaxValue, count).ToArray();
        var from = Enumerable.Repeat(-1, count).ToArray();
        var queue = new PriorityQueue<int, int>();
        meters[start] = 0;
        queue.Enqueue(start, 0);
        while (queue.TryDequeue(out int here, out int soFar))
        {
            if (soFar > meters[here]) continue;     // もっと短い行き方が、先に見つかっている
            foreach (var (to, road) in next[here])
            {
                if (soFar + road >= meters[to]) continue;
                meters[to] = soFar + road;
                from[to] = here;
                queue.Enqueue(to, meters[to]);
            }
        }
        return (meters, from);
    }

    // 距離の表。table[a, b] = a 番目の場所から b 番目の場所への、道での長さ。
    public int[,] Table(int[] places)
    {
        int n = places.Length;
        var table = new int[n, n];
        for (int a = 0; a < n; a++)
        {
            int[] meters = ShortestFrom(places[a]).Meters;
            for (int b = 0; b < n; b++)
                table[a, b] = meters[places[b]] != int.MaxValue
                    ? meters[places[b]]
                    : throw new InvalidOperationException($"{a} から {b} へ行く道がない");
        }
        return table;
    }
}
