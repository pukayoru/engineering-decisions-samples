// 順番の側。距離の表だけを見て、回る順を決める。地図も道も知らない。
//
// table[a, b]  a から b への長さ。0 は出発点、1..n が回る場所。
// finish[a]    a が最後の場所だったとき、終わりまでに足す長さ。
//              出発点に戻る = table[a, 0] / どこで終わってもよい = 0 / 終わりが決まっている = そこまでの長さ
static class Routes
{
    public static int Length(int[,] table, int[] finish, int[] order)
    {
        int here = 0, sum = 0;
        foreach (int place in order)
        {
            sum += table[here, place];
            here = place;
        }
        return sum + finish[here];
    }

    // 全部試す。cut を true にすると、もう勝てない途中の順を打ち切る。
    // limit[p] があれば、道のりで limit[p] までに p へ着けない順を捨てる。
    public static (int[]? Order, int Length) TryAll(
        int[,] table, int[] finish, bool cut, int[]? limit = null)
    {
        int n = table.GetLength(0) - 1, best = int.MaxValue;
        int[]? bestOrder = null;
        var order = new int[n];
        var used = new bool[n + 1];
        Go(0, 0, 0);
        return (bestOrder, best);

        void Go(int depth, int here, int length)
        {
            if (cut && length >= best) return;
            if (depth == n)
            {
                if (length + finish[here] >= best) return;
                best = length + finish[here];
                bestOrder = (int[])order.Clone();
                return;
            }
            for (int place = 1; place <= n; place++)
            {
                if (used[place]) continue;
                int arrive = length + table[here, place];
                if (limit != null && arrive > limit[place]) continue;
                used[place] = true;
                order[depth] = place;
                Go(depth + 1, place, arrive);
                used[place] = false;
            }
        }
    }

    // 覚えながら解く（Held–Karp の動的計画法）。
    // best[済んだ場所の組, いまの場所] = そこまでの、いちばん短い長さ。どの順で済ませたかは忘れる。
    public static (int[] Order, int Length) Remember(int[,] table, int[] finish)
    {
        int n = table.GetLength(0) - 1, all = (1 << n) - 1;
        var best = new int[(1 << n) * n];
        Array.Fill(best, int.MaxValue);
        for (int p = 0; p < n; p++) best[(1 << p) * n + p] = table[0, p + 1];

        for (int done = 1; done <= all; done++)
            for (int here = 0; here < n; here++)
            {
                int soFar = best[done * n + here];
                if (soFar == int.MaxValue) continue;
                for (int next = 0; next < n; next++)
                {
                    if ((done >> next & 1) != 0) continue;
                    ref int cell = ref best[(done | 1 << next) * n + next];
                    cell = Math.Min(cell, soFar + table[here + 1, next + 1]);
                }
            }

        // 終わりから逆にたどって、順番を取り出す
        int last = Enumerable.Range(0, n).MinBy(p => best[all * n + p] + finish[p + 1]);
        int length = best[all * n + last] + finish[last + 1];
        var order = new int[n];
        for (int i = n - 1, done = all; i >= 0; i--)
        {
            order[i] = last + 1;
            int soFar = best[done * n + last], before = done & ~(1 << last), to = last;
            if (i > 0)
                last = Enumerable.Range(0, n).First(p => (before >> p & 1) != 0
                    && best[before * n + p] + table[p + 1, to + 1] == soFar);
            done = before;
        }
        return (order, length);
    }

    // 近い順。いまいる場所から、いちばん近い、まだの場所へ行く。
    // first を渡すと、最初の 1 か所だけは、それに決める。
    public static int[] Nearest(int[,] table, int first = 0)
    {
        int n = table.GetLength(0) - 1, here = 0;
        var left = Enumerable.Range(1, n).ToList();
        var order = new List<int>();
        while (left.Count > 0)
        {
            here = order.Count == 0 && first != 0 ? first : left.MinBy(p => table[here, p]);
            order.Add(here);
            left.Remove(here);
        }
        return order.ToArray();
    }

    // 2-opt。順番の一部を逆向きにして、短くなったら採る。短くできる所がなくなったら終わり。
    // 毎回、全体を測り直す。遅いが、終わり方が変わっても、行きと帰りで長さが違っても正しい。
    public static int TwoOpt(int[,] table, int[] finish, int[] order)
    {
        int best = Length(table, finish, order);
        for (bool better = true; better;)
        {
            better = false;
            for (int i = 0; i < order.Length - 1; i++)
                for (int j = i + 1; j < order.Length; j++)
                {
                    Array.Reverse(order, i, j - i + 1);
                    int length = Length(table, finish, order);
                    if (length < best) { best = length; better = true; }
                    else Array.Reverse(order, i, j - i + 1);    // 戻す
                }
        }
        return best;
    }

    // 2-opt の速い版。変わる両端だけを計算する。
    // 逆向きにした所の中の長さは変わらない、と決めつけているので、行きと帰りで長さが違うと正しくない。
    // maxRounds 回くり返しても終わらなければ、あきらめて false を返す。
    public static bool TwoOptSameBothWays(int[,] table, int[] finish, int[] order, int maxRounds = 1000)
    {
        int n = order.Length;
        for (int round = 0; round < maxRounds; round++)
        {
            bool better = false;
            for (int i = 0; i < n - 1; i++)
                for (int j = i + 1; j < n; j++)
                {
                    int before = i == 0 ? 0 : order[i - 1], a = order[i], b = order[j];
                    int oldEnd = j == n - 1 ? finish[b] : table[b, order[j + 1]];
                    int newEnd = j == n - 1 ? finish[a] : table[a, order[j + 1]];
                    if (table[before, b] + newEnd >= table[before, a] + oldEnd) continue;
                    Array.Reverse(order, i, j - i + 1);
                    better = true;
                }
            if (!better) return true;
        }
        return false;
    }

    // 最初の 1 か所を全部試し、それぞれを近い順 + 2-opt で直して、いちばん良いものを返す。
    public static (int[] Order, int Length) ManyStarts(int[,] table, int[] finish)
    {
        int n = table.GetLength(0) - 1;
        return Enumerable.Range(1, n)
            .Select(first => { int[] o = Nearest(table, first); return (o, TwoOpt(table, finish, o)); })
            .MinBy(r => r.Item2);
    }

    // 終わり方の 3 つ
    public static int[] BackToStart(int[,] table) =>
        Enumerable.Range(0, table.GetLength(0)).Select(p => table[p, 0]).ToArray();
    public static int[] AnywhereIsFine(int[,] table) => new int[table.GetLength(0)];
}
