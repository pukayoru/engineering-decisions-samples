// k-d 木。点の数が半分ずつになる所に線を引いて、2 つに分ける。16 個以下になったら、分けるのをやめる
public sealed class Tree
{
    const int Few = 16;
    int[] ids = [];
    Point[] sorted = [];           // lo から hi の手前までの、まん中 (lo + hi) / 2 に、線を引いた点がある
    float[] key = [];
    bool[] byX = [];               // その線が、たて線（X で分けた）か

    public long Looked, Opened;    // 比べた点の数と、開けた箱の数（説明用）

    public Tree(Point[] points) => Rebuild(points);

    // 2 回目からは、前の並びから始める。少ししか動いていなければ、入れ替えが少なくて済む
    public void Rebuild(Point[] points)
    {
        if (ids.Length != points.Length)
            (ids, sorted, key, byX) = ([.. Enumerable.Range(0, points.Length)], new Point[points.Length], new float[points.Length], new bool[points.Length]);
        for (int i = 0; i < ids.Length; i++) sorted[i] = points[ids[i]];
        Build(0, ids.Length);
    }

    void Build(int lo, int hi)
    {
        if (hi - lo <= Few) return;
        float left = float.MaxValue, right = float.MinValue, bottom = float.MaxValue, top = float.MinValue;
        foreach (var p in sorted.AsSpan(lo..hi))
        {
            left = MathF.Min(left, p.X); right = MathF.Max(right, p.X);
            bottom = MathF.Min(bottom, p.Y); top = MathF.Max(top, p.Y);
        }
        int middle = (lo + hi) / 2;
        bool x = byX[middle] = right - left >= top - bottom;     // 長いほうを、半分にする
        for (int i = lo; i < hi; i++) key[i] = x ? sorted[i].X : sorted[i].Y;
        Halve(lo, hi - 1, middle);
        Build(lo, middle);
        Build(middle + 1, hi);
    }

    // middle より前に小さいもの、後ろに大きいものを集める（全部は並べない）
    void Halve(int lo, int hi, int middle)
    {
        while (lo < hi)
        {
            float pivot = key[(lo + hi) / 2];
            int i = lo, j = hi;
            while (i <= j)
            {
                while (key[i] < pivot) i++;
                while (key[j] > pivot) j--;
                if (i > j) break;
                (key[i], key[j]) = (key[j], key[i]);
                (ids[i], ids[j]) = (ids[j], ids[i]);
                (sorted[i], sorted[j]) = (sorted[j], sorted[i]);
                i++; j--;
            }
            if (middle <= j) hi = j;
            else if (middle >= i) lo = i;
            else return;
        }
    }

    public int Nearest(float x, float y)
    {
        var best = (Id: -1, D: float.MaxValue);
        Nearest(0, ids.Length, x, y, ref best);
        return best.Id;
    }

    void Nearest(int lo, int hi, float x, float y, ref (int Id, float D) best)
    {
        Opened++;
        if (hi - lo <= Few)
        {
            for (int i = lo; i < hi; i++) Look(i, x, y, ref best);
            return;
        }
        int middle = (lo + hi) / 2;
        float toLine = byX[middle] ? x - sorted[middle].X : y - sorted[middle].Y;
        Look(middle, x, y, ref best);
        var (near, far) = toLine < 0 ? ((lo, middle), (middle + 1, hi)) : ((middle + 1, hi), (lo, middle));
        Nearest(near.Item1, near.Item2, x, y, ref best);         // 自分のいる側
        if (toLine * toLine < best.D)                            // 線までのほうが遠ければ、向こう側は見なくてよい
            Nearest(far.Item1, far.Item2, x, y, ref best);
    }

    void Look(int i, float x, float y, ref (int Id, float D) best)
    {
        Looked++;
        float d = Brute.Distance2(sorted[i], x, y);
        if (d < best.D) best = (ids[i], d);
    }

    // 距離 r 以内に、何人いるか（自分も入る）
    public int Within(float x, float y, float r) => Within(0, ids.Length, x, y, r);

    int Within(int lo, int hi, float x, float y, float r)
    {
        Opened++;
        int found = 0;
        if (hi - lo <= Few)
        {
            foreach (var p in sorted.AsSpan(lo..hi))
                if (Brute.Distance2(p, x, y) <= r * r) found++;
            Looked += hi - lo;
            return found;
        }
        int middle = (lo + hi) / 2;
        float toLine = byX[middle] ? x - sorted[middle].X : y - sorted[middle].Y;
        Looked++;
        if (Brute.Distance2(sorted[middle], x, y) <= r * r) found++;
        if (toLine <= r) found += Within(lo, middle, x, y, r);
        if (toLine >= -r) found += Within(middle + 1, hi, x, y, r);
        return found;
    }

    // 絵に使う。木の箱の、四角と中身。Low と High は、線で分けた 2 つ（分けていなければ null）
    public record Box(float Left, float Bottom, float Right, float Top, int[] Ids, int OnLine, Box? Low, Box? High);

    public Box Outline(float area) => Outline(0, ids.Length, 0, 0, area, area);

    Box Outline(int lo, int hi, float left, float bottom, float right, float top)
    {
        if (hi - lo <= Few) return new Box(left, bottom, right, top, ids[lo..hi], -1, null, null);
        int middle = (lo + hi) / 2;
        var on = sorted[middle];
        return byX[middle]
            ? new Box(left, bottom, right, top, ids[lo..hi], ids[middle], Outline(lo, middle, left, bottom, on.X, top), Outline(middle + 1, hi, on.X, bottom, right, top))
            : new Box(left, bottom, right, top, ids[lo..hi], ids[middle], Outline(lo, middle, left, bottom, right, on.Y), Outline(middle + 1, hi, left, on.Y, right, top));
    }
}
