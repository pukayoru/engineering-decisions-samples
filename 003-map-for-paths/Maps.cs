// 同じ倉庫を、4 つの表し方で地図にする。margin は、通るものの幅の半分（中心を、棚と壁からどれだけ離すか）。
static class Maps
{
    // 1. マス目。マスの中心に台車を置けたら、通れるマス。上下左右、または、ななめも隣にする。
    //    firstX・firstY は、左下のマスの中心（省くと、壁の角からマスを敷く）
    public static Map Grid(double cell, double margin, bool diagonal = false,
        double? firstX = null, double? firstY = null, Func<Spot, Spot, double>? cost = null)
    {
        double x0 = firstX ?? cell / 2, y0 = firstY ?? cell / 2;
        var map = new Map();
        cost ??= (a, b) => a.To(b);
        int columns = (int)((Warehouse.Width - x0) / cell) + 1, rows = (int)((Warehouse.Height - y0) / cell) + 1;
        var number = new int[columns, rows];
        for (int c = 0; c < columns; c++)
            for (int r = 0; r < rows; r++)
            {
                var center = new Spot(x0 + c * cell, y0 + r * cell);
                number[c, r] = Warehouse.Fits(center.X, center.Y, margin) ? map.Add(center) : -1;
            }
        int At(int c, int r) => c >= 0 && r >= 0 && c < columns && r < rows ? number[c, r] : -1;
        void Link(int a, int b) { if (a >= 0 && b >= 0) map.Link(a, b, cost(map.Points[a], map.Points[b])); }
        for (int c = 0; c < columns; c++)
            for (int r = 0; r < rows; r++)
            {
                Link(At(c, r), At(c + 1, r));
                Link(At(c, r), At(c, r + 1));
                if (!diagonal) continue;
                if (At(c + 1, r) >= 0 && At(c, r + 1) >= 0)      // ななめは、両どなりも空いているときだけ
                    Link(At(c, r), At(c + 1, r + 1));
                if (At(c - 1, r) >= 0 && At(c, r + 1) >= 0) Link(At(c, r), At(c - 1, r + 1));
            }
        return map;
    }

    // 2. 点と線。通路のまん中に、人が引いた線。縦 3 本、横 3 本。
    //    recheck を true にすると、いま床にある物に当たる線を外す（false なら、引いたときのまま）
    public static readonly double[] LineX = [200, 1170, 2200], LineY = [150, 700, 1250];

    public static Map Lines(Spot start, Spot goal, bool recheck = false)
    {
        var map = new Map();
        int s = map.Add(start), g = map.Add(goal);
        var numbers = new Dictionary<Spot, int>();
        int At(Spot p) => numbers.TryGetValue(p, out int i) ? i : numbers[p] = map.Add(p);
        foreach (bool vertical in new[] { true, false })
            foreach (double at in vertical ? LineX : LineY)
            {
                double[] crossings = vertical ? LineY : LineX;
                Spot On(double along) => vertical ? new(at, along) : new(along, at);
                var stops = crossings.ToHashSet();
                foreach (var (place, i) in new[] { (start, s), (goal, g) })     // 線の、いちばん近い所から乗る
                {
                    double along = Math.Clamp(vertical ? place.Y : place.X, crossings[0], crossings[^1]);
                    if (!CanSee(place, On(along), Warehouse.CartWidth / 2)) continue;
                    stops.Add(along);
                    map.Link(i, At(On(along)), place.To(On(along)));
                }
                double[] order = [.. stops.Order()];
                for (int i = 1; i < order.Length; i++)
                    if (!recheck || CanSee(On(order[i - 1]), On(order[i]), Warehouse.CartWidth / 2))
                        map.Link(At(On(order[i - 1])), At(On(order[i])), order[i] - order[i - 1]);
            }
        return map;
    }

    // 3. 障害物の角をつなぐ。太らせた棚の角どうしを、見通せるならつなぐ。
    //    平らな所で、障害物が多角形、どこも同じ費用なら、この中の最短が、本当の最短になる
    public static Map Corners(Spot start, Spot goal, double margin, Func<Spot, Spot, double>? cost = null)
    {
        cost ??= (a, b) => a.To(b);
        var map = new Map();
        map.Add(start);
        map.Add(goal);
        foreach (Box b in Warehouse.Blocked.Select(b => b.Grow(margin)))
            foreach (Spot p in new Spot[] { new(b.Left, b.Bottom), new(b.Right, b.Bottom), new(b.Right, b.Top), new(b.Left, b.Top) })
                if (Warehouse.Fits(p.X, p.Y, margin)) map.Add(p);
        for (int a = 0; a < map.Points.Count; a++)
            for (int b = a + 1; b < map.Points.Count; b++)
                if (CanSee(map.Points[a], map.Points[b], margin))
                    map.Link(a, b, cost(map.Points[a], map.Points[b]));
        return map;
    }

    public static bool CanSee(Spot a, Spot b, double margin) => !Warehouse.Blocked.Any(s => s.Grow(margin).Crosses(a, b));

    // マス目の道を、見通せる所まで直線でつなぎ直す
    public static List<Spot> Straighten(List<Spot> path, double margin)
    {
        var result = new List<Spot> { path[0] };
        for (int at = 0; at < path.Count - 1;)
        {
            int next = path.Count - 1;
            while (next > at + 1 && !CanSee(path[at], path[next], margin)) next--;
            result.Add(path[next]);
            at = next;
        }
        return result;
    }

    public static double Length(IReadOnlyList<Spot> path) => path.Zip(path.Skip(1), (a, b) => a.To(b)).Sum();
}
