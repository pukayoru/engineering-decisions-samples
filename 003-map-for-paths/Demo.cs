static class Demo
{
    const double Cart = Warehouse.CartWidth / 2;

    static string Name(Method m) => m switch { Method.BreadthFirst => "幅優先", Method.Dijkstra => "ダイクストラ", _ => "A*" };
    public static string M(double cm) => double.IsInfinity(cm) ? "道なし" : $"{cm / 100:0.0} m";
    public static List<Spot> Spots(Map map, int[] path) => [.. path.Select(i => map.Points[i])];

    // マス目の地図で、2 か所の間の道を探す。2 か所は、いちばん近いマスに合わせる
    public static (double Cost, List<Spot> Path, int Looked) OnGrid(Map map, Spot a, Spot b, Method method = Method.AStar)
    {
        var (cost, path, looked) = Search.Run(map, map.Nearest(a), map.Nearest(b), method);
        return (cost, Spots(map, path), looked);
    }

    // はじめの困りごと。台車置き場から梱包台まで
    public static void Story()
    {
        Console.WriteLine($"細い通路の幅 1.0 m、台車の幅 {Warehouse.CartWidth / 100.0} m。台車置き場から梱包台まで");
        foreach (double cell in new[] { 100.0, 20 })
        {
            Map map = Maps.Grid(cell, Cart);
            int all = (int)(Warehouse.Width / cell) * (int)(Warehouse.Height / cell);
            Console.WriteLine($"マス {cell / 100} m（全部で {all:N0} マス、台車を置けるのは {map.Points.Count:N0}）");
            foreach (Method method in Enum.GetValues<Method>())
            {
                var (cost, _, looked) = OnGrid(map, Warehouse.CartPark, Warehouse.Packing, method);
                Console.WriteLine($"  {M(cost)}  調べた点 {looked,5:N0}  … {Name(method)}");
            }
        }
        var (_, path, _) = OnGrid(Maps.Grid(100, Cart), Warehouse.CartPark, Warehouse.Packing);
        Console.WriteLine("マス 1 m の地図（# は台車を置けないマス、* は道）");
        for (double y = 1350; y > 0; y -= 100)
            Console.WriteLine("  " + string.Concat(Enumerable.Range(0, 24).Select(c =>
                path.Contains(new(c * 100 + 50, y)) ? '*' : Warehouse.Fits(c * 100 + 50, y, Cart) ? '.' : '#')));
    }

    // 同じ 2 か所を、4 つの表し方で
    public static void Compare()
    {
        OnePair("台車置き場 → 梱包台", Warehouse.CartPark, Warehouse.Packing);
        OnePair("荷受け口 → 梱包台", Warehouse.Receiving, Warehouse.Packing);
        OnePair("荷受け口 → 出荷口", Warehouse.Receiving, Warehouse.Shipping);
    }

    static void OnePair(string name, Spot a, Spot b)
    {
        Console.WriteLine($"■ {name}（長さが短い道）");
        Map corners = Maps.Corners(a, b, Cart);
        double truth = Search.Run(corners, 0, 1).Cost;
        foreach (bool diagonal in new[] { false, true })
        {
            Map map = Maps.Grid(20, Cart, diagonal);
            var (cost, path, _) = OnGrid(map, a, b);
            Line(diagonal ? "マス目 0.2 m、8 方向" : "マス目 0.2 m、4 方向", map.Points.Count, cost);
            if (diagonal) Line("  同じ道を、直線でつなぎ直す", map.Points.Count, Maps.Length(Maps.Straighten(path, Cart)));
        }
        Map lines = Maps.Lines(a, b);
        Line("点と線（人が引いた通路）", lines.Points.Count, Search.Run(lines, 0, 1).Cost);
        var faces = new Faces(Cart);
        var (chosen, pulled, _) = faces.Find(a, b);
        Line($"面（{faces.Boxes.Count} 枚）、入口のまん中を通る", faces.Doors.Count + 2, chosen);
        Line("  選んだ面の中で、ひもを張る", faces.Doors.Count + 2, Maps.Length(pulled));
        Line("障害物の角をつなぐ", corners.Points.Count, truth);

        void Line(string what, int points, double cost) => Console.WriteLine(
            $"  {cost / 100,6:0.00} m  本当の最短より {(cost / truth - 1) * 100,5:0.0}% 長い  点 {points,5:N0}  … {what}");
    }

    // 大きさの違う台車。余裕の地図 1 枚で、台車ごとに通れるマスを決める
    public static void Size()
    {
        Console.WriteLine("台車置き場から梱包台まで。マス 0.2 m、4 方向");
        foreach (double width in new[] { 60.0, 80, 120, 160 })
        {
            Map map = Maps.Grid(20, width / 2);
            var (cost, path, _) = OnGrid(map, Warehouse.CartPark, Warehouse.Packing);
            string way = path.Any(p => p.Y is > 300 and < 600 && p.X is > 1120 and < 1220) ? "細い通路" : "回り道";
            Console.WriteLine($"  幅 {width / 100:0.0} m  置けるマス {map.Points.Count,5:N0}  {M(cost)}（{way}）");
        }
        Map small = Maps.Grid(20, Cart);
        var wrong = OnGrid(small, Warehouse.CartPark, Warehouse.Packing).Path;
        Console.WriteLine($"  幅 0.8 m の地図の道を、幅 1.2 m の台車で通ると、{wrong.Count} マスのうち {wrong.Count(p => !Warehouse.Fits(p.X, p.Y, 60))} マスで棚に当たる");
    }

    // 棚 1 と棚 2 の間に、60 cm 四方の荷物を置いた日
    public static void Change()
    {
        Map before = Maps.Grid(20, Cart);
        var hand = Search.Run(Maps.Lines(Warehouse.CartPark, Warehouse.Packing), 0, 1);
        var handPath = Spots(Maps.Lines(Warehouse.CartPark, Warehouse.Packing), hand.Path);
        int faces = new Faces(Cart).Boxes.Count;

        var cargo = new Box(1140, 420, 1200, 480);
        Warehouse.Blocked = [.. Warehouse.Shelves, cargo];
        Map after = Maps.Grid(20, Cart);
        Console.WriteLine("細い通路に、60 cm 四方の荷物を置いた日。台車置き場から梱包台まで");
        Console.WriteLine($"  マス目: {before.Points.Count:N0} マスのうち {before.Points.Count - after.Points.Count} マスを「通れない」に替える");
        Console.WriteLine($"    前 {M(OnGrid(before, Warehouse.CartPark, Warehouse.Packing).Cost)} → 後 {M(OnGrid(after, Warehouse.CartPark, Warehouse.Packing).Cost)}");
        bool hits = handPath.Zip(handPath.Skip(1)).Any(p => !Maps.CanSee(p.First, p.Second, Cart));
        Console.WriteLine($"  点と線: 線を直さないと、前と同じ {M(hand.Cost)} の道を返す。荷物に当たるか: {(hits ? "当たる" : "当たらない")}");
        Map redrawn = Maps.Lines(Warehouse.CartPark, Warehouse.Packing, recheck: true);
        Console.WriteLine($"    荷物に当たる線を外すと {M(Search.Run(redrawn, 0, 1).Cost)}");
        Console.WriteLine($"  面: {faces} 枚を、{new Faces(Cart).Boxes.Count} 枚に作り直す。道は {M(Maps.Length(new Faces(Cart).Find(Warehouse.CartPark, Warehouse.Packing).Path))}");
        Console.WriteLine($"  角をつなぐ: 点が {Maps.Corners(Warehouse.CartPark, Warehouse.Packing, Cart).Points.Count} 個になる。道は {M(Search.Run(Maps.Corners(Warehouse.CartPark, Warehouse.Packing, Cart), 0, 1).Cost)}");
        Warehouse.Blocked = Warehouse.Shelves;
    }

    // 場所ごとに進む速さが違うとき。荷受け口から出荷口まで
    public static void Cost()
    {
        Spot a = Warehouse.Receiving, b = Warehouse.Shipping;
        Console.WriteLine("荷受け口 → 出荷口。上の通路は 1 m に 0.5 秒、人の多いまん中は 3 秒、ほかは 1 秒");
        foreach (bool diagonal in new[] { false, true })
        {
            Map byTime = Maps.Grid(20, Cart, diagonal, cost: Half), byLength = Maps.Grid(20, Cart, diagonal);
            string ways = diagonal ? "8 方向" : "4 方向";
            // ここの A* の見積もりは長さ用なので、時間はダイクストラで求める
            Show($"マス目、{ways}、長さが最短", OnGrid(byLength, a, b, Method.Dijkstra).Path);
            Show($"マス目、{ways}、時間が最短", OnGrid(byTime, a, b, Method.Dijkstra).Path);
        }
        Map corners = Maps.Corners(a, b, Cart), cornersByTime = Maps.Corners(a, b, Cart, Walk);
        Show("角をつなぐ、長さが最短", Spots(corners, Search.Run(corners, 0, 1).Path));
        Show("角をつなぐ、時間が最短（角だけで曲がる中で）", Spots(cornersByTime, Search.Run(cornersByTime, 0, 1, Method.Dijkstra).Path));

        Map eight = Maps.Grid(20, Cart, diagonal: true, cost: Half);
        var pairs = Measure.RandomPairs(1000, seed: 3);
        double[] ratio = [.. pairs.Select(p =>
        {
            var grid = OnGrid(eight, p.A, p.B, Method.Dijkstra).Path;
            return Search.Run(Maps.Corners(p.A, p.B, Cart, Walk), 0, 1, Method.Dijkstra).Cost / grid.Zip(grid.Skip(1), Walk).Sum();
        })];
        Console.WriteLine($"出発点と行き先を 1,000 通りに変えて、時間が最短の道を比べる（種 3）");
        Console.WriteLine($"  角をつなぐほうが、8 方向のマス目より 1% 以上遅く着く: {ratio.Count(r => r > 1.01)} 通り。最悪で {(ratio.Max() - 1) * 100:0.0}% 遅い");
        Console.WriteLine($"  8 方向のマス目のほうが、1% 以上遅く着く: {ratio.Count(r => r < 0.99)} 通り。最悪で {(1 / ratio.Min() - 1) * 100:0.0}% 遅い");

        static double Half(Spot p, Spot q) =>
            p.To(q) * (Warehouse.MillisecondsPerCm(p.X, p.Y) + Warehouse.MillisecondsPerCm(q.X, q.Y)) / 2;
        static double Walk(Spot p, Spot q)       // 直線を 1 cm ごとに見て、時間を足す
        {
            int parts = (int)Math.Ceiling(p.To(q));
            return Enumerable.Range(0, parts).Sum(i => (double)Warehouse.MillisecondsPerCm(
                p.X + (q.X - p.X) * (i + 0.5) / parts, p.Y + (q.Y - p.Y) * (i + 0.5) / parts)) * p.To(q) / parts;
        }
        static void Show(string what, List<Spot> path) => Console.WriteLine(
            $"  {Maps.Length(path) / 100,5:0.0} m  {path.Zip(path.Skip(1), Walk).Sum() / 1000,5:0.0} 秒  … {what}");
    }
}
