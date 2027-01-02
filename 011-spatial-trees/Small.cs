using System.Text.Json;

// 動画の絵に使う、1 km 四方の小さい地図と、駅ビル。どの箱を開け、どれを捨てたかを、順に出す
public static class Small
{
    const int Max = 4, RMax = 8;                // 1 つの箱に入れる数。R 木だけ多い
    static readonly Box Area = new(0, 0, 1000, 1000);
    static readonly Spot Here = new(490, 600);

    // 店 32 件。はじめの 18 件は駅のまわり
    static readonly (int X, int Y)[] Places =
    [
        (694, 684), (646, 673), (778, 679), (838, 556), (696, 573), (616, 623), (738, 852), (772, 489), (641, 764), (669, 455), (578, 552),
        (593, 764), (726, 615), (702, 509), (736, 735), (832, 679), (878, 496), (667, 400), (47, 302), (938, 759), (416, 917), (306, 210),
        (447, 158), (341, 39), (72, 189), (767, 371), (303, 121), (953, 429), (225, 86), (666, 171), (68, 491), (264, 968),
    ];
    static readonly Box[] Shops = [.. Places.Select(p => Box.At(p.X, p.Y))];

    // 同じ場所を、幅と奥行き 24〜36 m の建物にして、アーケードと、川ぞいの公園を足す
    static readonly Box[] Buildings =
    [
        .. Places.Select((p, i) => { float w = (24 + i * 7 % 13) / 2f, h = (24 + i * 5 % 13) / 2f; return new Box(p.X - w, p.Y - h, p.X + w, p.Y + h); }),
        new(350, 850, 670, 868), new(180, 300, 202, 700),
    ];

    // 駅ビル。40 m 四方で 10 階建て。1 階の高さは 4 m
    static readonly (int X, int Y, int Floor)[] Rooms =
    [
        (16, 38, 9), (10, 24, 10), (32, 38, 2), (2, 32, 5), (36, 16, 4), (32, 36, 9), (32, 26, 3), (16, 10, 9), (26, 2, 2), (12, 38, 1), (32, 26, 7), (26, 38, 8),
        (10, 24, 2), (4, 10, 8), (14, 18, 7), (26, 38, 6), (36, 38, 7), (38, 16, 6), (2, 18, 10), (12, 22, 9), (14, 38, 5), (24, 6, 7), (10, 2, 5), (28, 28, 2),
    ];
    static readonly Box Tower = new(0, 0, 40, 40, 0, 40);
    static readonly Spot InTower = new(28, 26, High(6));
    static float High(int floor) => (floor - 1) * 4 + 1;
    static readonly Box[] TowerShops = [.. Rooms.Select(r => Box.At(r.X, r.Y, High(r.Floor)))];

    record Case(string Name, Box[] Things, Node Tree, Spot Here);

    static Case[] Cases()
    {
        int[] shops = Measure.All(Shops), buildings = Measure.All(Buildings), rooms = Measure.All(TowerShops);
        return
        [
            new("四分木", Shops, Trees.Quad(Shops, shops, Area, Max, b => b.Quarters()), Here),
            new("k-d 木", Shops, Trees.Kd(Shops, shops, Area, Max), Here),
            new("BVH", Shops, Trees.Bvh(Shops, shops, Max), Here),
            new("R 木", Shops, Trees.R(Shops, shops, RMax), Here),
            new("建物・四分木（またぐものを上に残す）", Buildings, Trees.QuadKeep(Buildings, buildings, Area, Max), Here),
            new("建物・四分木（かかる箱の全部に入れる）", Buildings, Trees.QuadAll(Buildings, buildings, Area, Max), Here),
            new("建物・四分木（箱に余白を付ける）", Buildings, Trees.QuadLoose(Buildings, buildings, Area, Max), Here),
            new("建物・BVH", Buildings, Trees.Bvh(Buildings, buildings, Max), Here),
            new("建物・R 木", Buildings, Trees.R(Buildings, buildings, RMax), Here),
            new("駅ビル・八分木", TowerShops, Trees.Quad(TowerShops, rooms, Tower, Max, b => b.Eighths()), InTower),
        ];
    }

    // 箱の名前。いちばん外が 0、その中が 1、2、3…、1 の中が 1-1、1-2…（下の段の左から）
    static Dictionary<Node, string> Names(Node tree)
    {
        var names = new Dictionary<Node, string> { [tree] = "0" };
        Give(tree, "");
        return names;

        void Give(Node box, string head)
        {
            int n = 0;
            foreach (Node kid in box.Kids.OrderBy(k => k.Box.Z0).ThenBy(k => k.Box.Y0).ThenBy(k => k.Box.X0))
            {
                names[kid] = $"{head}{++n}";
                Give(kid, $"{head}{n}-");
            }
        }
    }

    static string Edges(Box b, bool high) => $"横 {b.X0:0.#}〜{b.X1:0.#}、縦 {b.Y0:0.#}〜{b.Y1:0.#}" + (high ? $"、高さ {b.Z0:0.#}〜{b.Z1:0.#}" : "");

    // 探した順に出す
    public static void Trace()
    {
        foreach (Case c in Cases())
        {
            var names = Names(c.Tree);
            bool high = c.Name.Contains("ビル");
            var search = new Search(c.Things) { Log = [] };
            search.Near(c.Tree, c.Here);
            float right = c.Things.Min(t => t.From(c.Here));
            Console.WriteLine($"■ {c.Name}。箱 {names.Count}、深さ {c.Tree.Depth}。開けた箱 {search.Opened}、捨てた箱 {search.Log.Count(s => s.What == "捨てた")}、調べたもの {search.Looked}/{c.Things.Length}。" +
                $"答え {search.Found + 1} 番 {Math.Sqrt(search.Best):F1} m（総当たりと{(right == search.Best ? "同じ" : "違う")}）");
            foreach (Step s in search.Log)
                Console.WriteLine(s.What switch
                {
                    "開けた" => $"  開けた  箱 {names[s.Box]}（{Edges(s.Box.Box, high)}）まで {s.Meters:F1} m",
                    "捨てた" => $"  捨てた  箱 {names[s.Box]}（{Edges(s.Box.Box, high)}）まで {s.Meters:F1} m。中の {s.Box.All().SelectMany(n => n.Items).Distinct().Count()} は見ない",
                    _ => $"    見た    {s.Thing + 1} 番 {s.Meters:F1} m{(s.Best ? "  ← いちばん近い" : "")}",
                });
        }
    }

    // 箱は当たっても、本当の形は当たらない例。南西の角から北東の角への、ななめの道
    public static void Shape()
    {
        Box road = Area, screen = new(0, 800, 200, 1000);       // 道を囲む箱は、地図の全部になる
        double meters = new[] { (screen.X0, screen.Y0), (screen.X1, screen.Y0), (screen.X0, screen.Y1), (screen.X1, screen.Y1) }
            .Min(c => Math.Abs(c.Item1 - c.Item2) / Math.Sqrt(2));
        Console.WriteLine($"  画面（{Edges(screen, false)}）と、道の箱は{(road.Touches(screen) ? "重なる" : "重ならない")}。でも、道そのものまでは {meters:F1} m 離れている");
    }

    // 箱を、左、下、右、上、床、天井の順の 6 つの数にする
    static float[] Numbers(Box b) => [b.X0, b.Y0, b.X1, b.Y1, b.Z0, b.Z1];

    // 絵に使うデータ。番号（Items、Thing）は 1 から
    public static void Pictures()
    {
        // 町の店 300 件を、4 つの木で区切ったもの（探した順は、なし）
        Box[] some = [.. Things.Shops().Take(300)];
        int[] ids = Measure.All(some);
        Case[] big =
        [
            new("町の店 300・四分木", some, Trees.Quad(some, ids, Things.Area, Max, b => b.Quarters()), new(5000, 5000)),
            new("町の店 300・k-d 木", some, Trees.Kd(some, ids, Things.Area, Max), new(5000, 5000)),
            new("町の店 300・BVH", some, Trees.Bvh(some, ids, Max), new(5000, 5000)),
            new("町の店 300・R 木", some, Trees.R(some, ids, RMax), new(5000, 5000)),
        ];
        var pictures = Cases().Concat(big).Select(c =>
        {
            var names = Names(c.Tree);
            var search = new Search(c.Things) { Log = [] };
            search.Near(c.Tree, c.Here);
            return new
            {
                c.Name, Here = new[] { c.Here.X, c.Here.Y, c.Here.Z }, Things = c.Things.Select(Numbers), Answer = search.Found + 1, Meters = Math.Round(Math.Sqrt(search.Best), 1),
                Boxes = names.OrderBy(n => n.Value, StringComparer.Ordinal).Select(n => new { Name = n.Value, Edges = Numbers(n.Key.Box), Items = n.Key.Items.Select(i => i + 1) }),
                Steps = search.Log.Select(s => new { s.What, Box = names[s.Box], Thing = s.Thing + 1, Meters = Math.Round(s.Meters, 1), s.Best }),
            };
        });
        Console.WriteLine(JsonSerializer.Serialize(pictures, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        }));
    }
}
