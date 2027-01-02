// 格子。場所を同じ大きさのマスに分け、同じマスの点を、続けて置いておく
public sealed class Grid
{
    readonly float size;           // マスの 1 辺（m）
    readonly int width;            // 横（と縦）のマスの数
    readonly int[] start;          // マス c の点は、sorted の start[c] から start[c + 1] の手前まで
    int[] next = [], ids = [];
    Point[] sorted = [];

    public long Looked, Opened;    // 比べた点の数と、のぞいたマスの数（説明用）

    // area は、地図の 1 辺（m）。地図は (0, 0) から始まる
    public Grid(Point[] points, float size, float area)
    {
        this.size = size;
        width = (int)MathF.Ceiling(area / size);
        start = new int[width * width + 1];
        Rebuild(points);
    }

    public int Cells => width * width;
    public int Most => Enumerable.Range(0, Cells).Max(c => start[c + 1] - start[c]);

    // 1 回目に、マスごとの人数を数える。2 回目に、マスの順に置く。並べ替えは要らない
    public void Rebuild(Point[] points)
    {
        if (ids.Length != points.Length) (ids, sorted) = (new int[points.Length], new Point[points.Length]);
        Array.Clear(start);
        foreach (var p in points) start[CellOf(p) + 1]++;
        for (int c = 0; c < Cells; c++) start[c + 1] += start[c];
        if (next.Length != Cells) next = new int[Cells];
        Array.Copy(start, next, Cells);
        for (int i = 0; i < points.Length; i++)
        {
            int at = next[CellOf(points[i])]++;
            (ids[at], sorted[at]) = (i, points[i]);
        }
    }

    int CellOf(Point p) => Cell(p.Y) * width + Cell(p.X);
    int Cell(float v) => Math.Clamp((int)MathF.Floor(v / size), 0, width - 1);

    // 距離 r 以内に、何人いるか（自分も入る）。r がかかるマスだけを見る
    public int Within(float x, float y, float r)
    {
        int found = 0, looked = 0, left = Cell(x - r), right = Cell(x + r), bottom = Cell(y - r), top = Cell(y + r);
        for (int cy = bottom; cy <= top; cy++)
            for (int cx = left; cx <= right; cx++)
            {
                int c = cy * width + cx;
                foreach (var p in sorted.AsSpan(start[c]..start[c + 1]))
                    if (Brute.Distance2(p, x, y) <= r * r) found++;
                looked += start[c + 1] - start[c];
            }
        Looked += looked;
        Opened += (top - bottom + 1) * (right - left + 1);
        return found;
    }

    // 距離 r 以内にいる 2 人の一覧。同じ 2 人は 1 回だけ入れる。
    // sorted の中で、自分より後ろにいる人とだけ比べるので、重ならない
    public void Pairs(float r, List<(int A, int B)> found)
    {
        found.Clear();
        for (int a = 0; a < sorted.Length; a++)
        {
            var (x, y) = sorted[a];
            int left = Cell(x - r), right = Cell(x + r), top = Cell(y + r);
            for (int cy = Cell(y); cy <= top; cy++)              // 下の行の人は、みな自分より前にいる
                for (int cx = left; cx <= right; cx++)
                {
                    int c = cy * width + cx;
                    for (int b = Math.Max(start[c], a + 1); b < start[c + 1]; b++)
                        if (Brute.Distance2(sorted[b], x, y) <= r * r) found.Add((ids[a], ids[b]));
                }
        }
    }

    // いちばん近い 1 つ。自分のマス → 周りの 8 マス → その外側の 16 マス、と 1 周ずつ広げる
    public int Nearest(float x, float y)
    {
        int cx = Cell(x), cy = Cell(y);
        // 自分のマスの、いちばん近い辺まで
        float edge = MathF.Min(MathF.Min(x - cx * size, (cx + 1) * size - x), MathF.Min(y - cy * size, (cy + 1) * size - y));
        var best = (Id: -1, D: float.MaxValue);
        for (int ring = 0; ring < width; ring++)
        {
            float seen = (ring - 1) * size + edge;               // ここまでは、もう全部見た
            if (best.Id >= 0 && seen > 0 && best.D <= seen * seen) break;
            LookRing(cx, cy, ring, x, y, ref best);
        }
        return best.Id;
    }

    // まちがい: 周りの 8 マスまで見て、そこで止める
    public int NearestInNine(float x, float y)
    {
        var best = (Id: -1, D: float.MaxValue);
        for (int ring = 0; ring <= 1; ring++) LookRing(Cell(x), Cell(y), ring, x, y, ref best);
        return best.Id;
    }

    // 答えは合うが、むだが多い書き方: 1 周ごとに、内側のマスも通ってから飛ばす
    public int NearestWalkingInside(float x, float y)
    {
        int cx = Cell(x), cy = Cell(y);
        float edge = MathF.Min(MathF.Min(x - cx * size, (cx + 1) * size - x), MathF.Min(y - cy * size, (cy + 1) * size - y));
        var best = (Id: -1, D: float.MaxValue);
        for (int ring = 0; ring < width; ring++)
        {
            float seen = (ring - 1) * size + edge;
            if (best.Id >= 0 && seen > 0 && best.D <= seen * seen) break;
            for (int row = Math.Max(0, cy - ring); row <= Math.Min(width - 1, cy + ring); row++)
                for (int col = Math.Max(0, cx - ring); col <= Math.Min(width - 1, cx + ring); col++)
                    if (Math.Max(Math.Abs(row - cy), Math.Abs(col - cx)) == ring) LookCell(row * width + col, x, y, ref best);
        }
        return best.Id;
    }

    // ring 周目のマスだけを見る。内側のマスは通らない
    void LookRing(int cx, int cy, int ring, float x, float y, ref (int Id, float D) best)
    {
        int left = Math.Max(0, cx - ring), right = Math.Min(width - 1, cx + ring);
        for (int row = Math.Max(0, cy - ring); row <= Math.Min(width - 1, cy + ring); row++)
        {
            if (row == cy - ring || row == cy + ring)            // 上と下の辺は、横に全部
                for (int col = left; col <= right; col++) LookCell(row * width + col, x, y, ref best);
            else                                                 // 間の行は、左と右の端だけ
            {
                if (cx - ring >= 0) LookCell(row * width + cx - ring, x, y, ref best);
                if (cx + ring < width) LookCell(row * width + cx + ring, x, y, ref best);
            }
        }
    }

    void LookCell(int c, float x, float y, ref (int Id, float D) best)
    {
        Opened++;
        for (int k = start[c]; k < start[c + 1]; k++)
        {
            float d = Brute.Distance2(sorted[k], x, y);
            if (d < best.D) best = (ids[k], d);
        }
        Looked += start[c + 1] - start[c];
    }
}
