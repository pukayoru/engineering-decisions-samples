// 広い地図で、近い店を 1 つ探す。格子はマスの大きさを変えて、木と比べる
static class WideMap
{
    const int Asks = 2_000, Sets = 5;
    const int MostCells = 5_000;           // 縦横のマスは、ここまで（2,500 万マス。表だけで 100 MB）
    static readonly float[] CellKm = [0.1f, 0.2f, 0.5f, 1, 2, 3, 5, 7, 10, 20, 50];

    public static readonly Maps.Wide Usual = new("もとの広い地図");
    public static readonly Maps.Wide Spread = new("町の広がり 5 km", SpreadKm: 5);
    public static readonly Maps.Wide Emptiest = new("同じく、3,000 km 四方", Count: 1_000_000, SpreadKm: 0.5f, Alone: 0, SideKm: 3000);
    static readonly Maps.Wide[] Kinds =
    [
        Usual,
        new("町の外の店 0%", Alone: 0),
        new("町の外の店 20%", Alone: 0.2),
        new("全部ばらばら", Alone: 1),
        new("町の大きさがそろう", Skew: 1),
        new("町の広がり 0.5 km", SpreadKm: 0.5f),
        Spread,
        new("100 km 四方", SideKm: 100),
        new("3,000 km 四方", SideKm: 3000),
        new("店 1 万", Count: 10_000),
        new("店 100 万", Count: 1_000_000),
        new("店 100 万、広がり 0.5 km", Count: 1_000_000, SpreadKm: 0.5f),
        new("店 100 万、広がり 0.5 km、外 0%", Count: 1_000_000, SpreadKm: 0.5f, Alone: 0),
        Emptiest,
    ];

    // 町の中から（店のある所から、縦横 200 m までずらす）と、地図のどこからでも
    static Point[][] InTown(Maps.Wide map, Point[] shops)
    {
        var random = new Random(7);
        float Move(float v) => Math.Clamp(v + random.Next(-200, 201), 0, map.Side - 1);
        return [.. Enumerable.Range(0, Sets).Select(_ => Enumerable.Range(0, Asks).Select(_ => shops[random.Next(shops.Length)]).Select(p => new Point(Move(p.X), Move(p.Y))).ToArray())];
    }
    static Point[][] Anywhere(Maps.Wide map) => [.. map.Anywhere(Asks * Sets).Chunk(Asks)];

    // 比べた店の数と、のぞいたマスの数（木なら、開けた箱の数）
    public static void Counts()
    {
        var map = Usual;
        var shops = map.Points();
        Console.WriteLine($"{map.Name}: {map.SideKm:N0} km 四方、町 {map.Towns}、町の広がり {map.SpreadKm} km、町の外の店 {map.Alone:P0}、店 {shops.Length:N0}。{Asks * Sets:N0} か所から、近い 1 つ。平均 / 最多");
        var (town, any) = (InTown(map, shops), Anywhere(map));
        var tree = new Tree(shops);
        Line("木", "箱", tree.Nearest, () => (tree.Looked, tree.Opened));
        foreach (float km in CellKm.Where(km => map.SideKm / km <= MostCells))
        {
            var grid = new Grid(shops, km * 1000, map.Side);
            Line($"格子 {km} km", "マス", grid.Nearest, () => (grid.Looked, grid.Opened));
            Console.WriteLine($"      マス {grid.Cells:N0}。いちばん混んだマスに {grid.Most:N0} 件");
        }
        void Line(string name, string box, Func<float, float, int> nearest, Func<(long, long)> counts)
        {
            foreach (var (from, asks) in new[] { ("町の中から    ", town), ("どこからでも  ", any) })
            {
                var each = asks.SelectMany(a => a).Select(q =>
                {
                    (long l, long o) = counts();
                    nearest(q.X, q.Y);
                    return (Shops: counts().Item1 - l, Boxes: counts().Item2 - o);
                }).ToArray();
                Console.WriteLine($"  {name} {from} 店 {each.Average(e => e.Shops),7:N0} / {each.Max(e => e.Shops),6:N0}  {box} {each.Average(e => e.Boxes),6:N0} / {each.Max(e => e.Boxes),7:N0}");
            }
        }
    }

    // 混んだ所と空いた所の、店の間隔の差。どちらも中央値
    public static void Gaps()
    {
        Console.WriteLine("店の間隔（店から、いちばん近い別の店まで）と、空き（地図のどこからでも、いちばん近い店まで）。中央値");
        foreach (var map in Kinds)
        {
            var shops = map.Points();
            var tree = new Tree(shops);
            double between = Middle(shops[..500].Select((me, i) => shops.Where((_, k) => k != i).Min(p => Brute.Distance2(p, me.X, me.Y))).Select(d => Math.Sqrt(d)));
            double empty = Middle(map.Anywhere(Asks).Select(q => Brute.Distance(shops[tree.Nearest(q.X, q.Y)], q)));
            Console.WriteLine($"  {map.Name}: 店の間隔 {between:N0} m、空き {empty / 1000:F1} km、差 {empty / between:N0} 倍");
        }
        static double Middle(IEnumerable<double> all) { var sorted = all.Order().ToArray(); return sorted[sorted.Length / 2]; }
    }

    // 時間。地図を変えても、木がよいか
    public static void Time()
    {
        Console.WriteLine($"近い 1 つを探す時間（1 回ぶん、マイクロ秒。町の中から / どこからでも。{Asks:N0} か所の平均を、場所を替えて {Sets} 回。その中央値）");
        Console.WriteLine("格子の「いちばんよい」は、木と比べた倍率の、悪いほうがいちばん小さくなるマス");
        foreach (var map in Kinds)
        {
            var shops = map.Points();
            var (town, any) = (InTown(map, shops), Anywhere(map));
            var tree = Both(new Tree(shops).Nearest);
            var grids = CellKm.Where(km => map.SideKm / km <= MostCells).Select(km => (Km: km, Time: Both(new Grid(shops, km * 1000, map.Side).Nearest))).ToArray();
            double Bad((double Town, double Any) t) => Math.Max(t.Town / tree.Town, t.Any / tree.Any);
            var best = grids.MinBy(g => Bad(g.Time));
            Console.WriteLine($"■ {map.Name}");
            Console.WriteLine($"  木 {Show(tree)}   格子（いちばんよい {best.Km} km）{Show(best.Time)}  木の {best.Time.Town / tree.Town:F1} / {best.Time.Any / tree.Any:F1} 倍");
            var (inTown, away) = (Math.Round(best.Time.Town / tree.Town, 1), Math.Round(best.Time.Any / tree.Any, 1));
            Console.WriteLine($"  {(Math.Max(inTown, away) <= 2 && Math.Min(inTown, away) >= 0.5 ? "どちらとも言えない（どちらの倍率も 0.5〜2）" : Math.Min(inTown, away) >= 1 ? "木" : Math.Max(inTown, away) <= 1 ? "格子" : "所によって違う")}");
            Console.WriteLine($"  マスを変えると: {string.Join("  ", grids.Select(g => $"{g.Km} km {Show(g.Time)}"))}");

            if (map == Usual)
                Console.WriteLine($"  0.5 km で、1 周ごとに内側のマスも通り直すと: {Show(Both(new Grid(shops, 500, map.Side).NearestWalkingInside))}");

            (double Town, double Any) Both(Func<float, float, int> nearest) => (One(town, nearest), One(any, nearest));
        }
        static double One(Point[][] sets, Func<float, float, int> nearest)
        {
            long Ask(Point[] from) { long sum = 0; foreach (var q in from) sum += nearest(q.X, q.Y); return sum; }
            Ask(sets[^1]);
            return sets.Select(from => Clock.Once(() => Ask(from))).Order().ElementAt(sets.Length / 2) * 1000 / Asks;
        }
        static string Show((double Town, double Any) t) => $"{t.Town:F2} / {t.Any:F2}";
    }

    // 広い地図で、10 万人の全員が、50 m 以内の人を探す（距離が決まっているとき）
    public static void TimePeople()
    {
        var people = Usual.Points(100_000, seed: 12);
        Console.WriteLine($"{Usual.Name}の {people.Length:N0} 人が、50 m 以内の人を（ミリ秒。5 回の中央値）");
        Line("木", () => { var tree = new Tree(people); return p => tree.Within(p.X, p.Y, 50); });
        Line("人のいるマスだけの格子 50 m", () => { var grid = new OpenGrid(people, 50); return p => grid.InNine(p.X, p.Y, 50); });
        foreach (float size in new[] { 200f, 500, 1000, 2000, 5000 })
            Line($"格子 {size:N0} m", () => { var grid = new Grid(people, size, Usual.Side); return p => grid.Within(p.X, p.Y, 50); });

        void Line(string name, Func<Func<Point, int>> make)
        {
            Func<Point, int> ask = make();
            double build = Clock.Median(5, () => { ask = make(); return ask(people[0]); }), all = Clock.Median(5, () => people.Sum(p => (long)ask(p)));
            Console.WriteLine($"  {name}: 作る {build:F1} + 探す {all:F1} = {build + all:F1}（見つけた数 {people.Sum(p => (long)ask(p)) - people.Length:N0}）");
        }
    }
}
