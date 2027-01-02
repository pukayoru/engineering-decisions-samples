// 広さを決めない格子。人のいるマスだけを、Dictionary に入れる（空間ハッシュと呼ばれる形）
public sealed class OpenGrid
{
    readonly Dictionary<(int, int), List<int>> cells = [];
    readonly Point[] points;
    readonly Func<float, int> find;
    public long Looked;            // 比べた点の数（説明用）

    // store は入れるとき、find は探すときの、座標からマスの番号を出す式。正しくは、どちらも切り下げ
    public OpenGrid(Point[] points, Func<float, int> store, Func<float, int> find)
    {
        (this.points, this.find) = (points, find);
        for (int i = 0; i < points.Length; i++)
        {
            var cell = (store(points[i].X), store(points[i].Y));
            if (!cells.TryGetValue(cell, out var list)) cells[cell] = list = [];
            list.Add(i);
        }
    }

    public OpenGrid(Point[] points, float size) : this(points, v => (int)MathF.Floor(v / size), v => (int)MathF.Floor(v / size)) { }

    public int Cells => cells.Count;
    public IEnumerable<((int X, int Y) Cell, int Count)> Counts => cells.Select(c => (c.Key, c.Value.Count));

    // 距離 r 以内に、何人いるか（自分も入る）。自分のマスと、周りの 8 マスだけを見る。
    // マスの大きさが、探す距離以上のときに使える
    public int InNine(float x, float y, float r)
    {
        int found = 0, cx = find(x), cy = find(y);
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (cells.TryGetValue((cx + dx, cy + dy), out var list))
                {
                    foreach (int i in list)
                        if (Brute.Distance2(points[i], x, y) <= r * r) found++;
                    Looked += list.Count;
                }
        return found;
    }
}
