// 総当たり。全部と比べる
public static class Brute
{
    // いちばん近い 1 つ。距離は 2 乗のまま比べる（大小は同じで、平方根が要らない）
    public static int Nearest(Point[] all, float x, float y)
    {
        int best = -1;
        float bestD = float.MaxValue;
        for (int i = 0; i < all.Length; i++)
        {
            float d = Distance2(all[i], x, y);
            if (d < bestD) (best, bestD) = (i, d);
        }
        return best;
    }

    // 距離 r 以内に、何人いるか（自分も入る）
    public static int Within(Point[] all, float x, float y, float r)
    {
        int found = 0;
        foreach (var p in all)
            if (Distance2(p, x, y) <= r * r) found++;
        return found;
    }

    // 全員ぶん。1 人ずつ、全員と比べる
    public static int[] Everyone(Point[] all, float r) => [.. all.Select(p => Within(all, p.X, p.Y, r) - 1)];

    // 全員ぶん。A と B を比べたら、B と A は比べない
    public static int[] EveryPairOnce(Point[] all, float r)
    {
        var found = new int[all.Length];
        for (int a = 0; a < all.Length; a++)
        {
            var me = all[a];
            int mine = 0;
            for (int b = a + 1; b < all.Length; b++)
                if (Distance2(all[b], me.X, me.Y) <= r * r) { mine++; found[b]++; }
            found[a] += mine;
        }
        return found;
    }

    // 距離 r 以内にいる 2 人の一覧。同じ 2 人は 1 回だけ入れる
    public static void Pairs(Point[] all, float r, List<(int A, int B)> found)
    {
        found.Clear();
        for (int a = 0; a < all.Length; a++)
        {
            var me = all[a];
            for (int b = a + 1; b < all.Length; b++)
                if (Distance2(all[b], me.X, me.Y) <= r * r) found.Add((a, b));
        }
    }

    public static float Distance2(Point p, float x, float y) => (p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y);
    public static double Distance(Point p, Point q) => Math.Sqrt(Distance2(p, q.X, q.Y));
}
