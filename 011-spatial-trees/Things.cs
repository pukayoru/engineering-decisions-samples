// 10 km 四方の町に入れるもの
public static class Things
{
    public static readonly Box Area = new(0, 0, Town.Size, Town.Size);

    public static Box[] Shops() => [.. Town.Shops().Select(s => Box.At(s.X, s.Y))];

    public static Box[] Even(int count) => [.. Town.Points(count, clustered: false, seed: 3).Select(p => Box.At(p.X, p.Y))];

    // 建物。幅も奥行きも 10〜50 m で、互いに重ならない。はじめの longs 個は、200〜1,000 m の細長いもの（アーケードや、川ぞいの公園）
    public static Box[] Buildings(int count, int longs)
    {
        var random = new Random(6);
        var used = new bool[2000, 2000];        // 5 m のマスが、もうふさがっているか
        var things = new List<Box>();
        foreach (Point p in Town.Points(count * 20, clustered: true, seed: 4))
        {
            float w = 10 + random.NextSingle() * 40, h = 10 + random.NextSingle() * 40, length = 200 + random.NextSingle() * 800;
            if (things.Count < longs) (w, h) = random.Next(2) == 0 ? (length, h) : (w, length);
            float x = Math.Clamp(p.X - w / 2, 0, Town.Size - w), y = Math.Clamp(p.Y - h / 2, 0, Town.Size - h);
            var cells = from cx in Enumerable.Range((int)(x / 5), (int)((x + w) / 5) - (int)(x / 5) + 1)
                        from cy in Enumerable.Range((int)(y / 5), (int)((y + h) / 5) - (int)(y / 5) + 1)
                        select (X: Math.Min(cx, 1999), Y: Math.Min(cy, 1999));
            if (cells.Any(c => used[c.X, c.Y])) continue;
            foreach (var c in cells) used[c.X, c.Y] = true;
            things.Add(new Box(x, y, x + w, y + h));
            if (things.Count == count) return [.. things];
        }
        throw new InvalidOperationException("置ききれない");
    }

    // 探す場所。町のどこか（even）か、店の集まり方と同じように駅の近く
    public static Spot[] Spots(int count, bool even) =>
        [.. Town.Points(count, clustered: !even, seed: 5).Select(p => new Spot(p.X, p.Y))];
}
