using System.Text.Json;

// 動画の絵に使うデータ。conditions と gap で測ったのと同じ町・同じ配置を、種 1 から順に取り出す。
static class Pictures
{
    const int Trials = 2000, Places = 10, Shown = 24;

    public static void Write()
    {
        var towns = Enumerable.Range(1, Trials).Select(OneTown).ToArray();
        var fields = Enumerable.Range(1, Trials).Select(OneField).ToArray();
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            trials = Trials,
            bridge = new { shown = towns[..Shown], worst = towns.MaxBy(t => (double)t.Got / t.Best) },
            field = new { shown = fields[..Shown], worst = fields.MaxBy(f => (double)f.Got / f.Best) },
        }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    }

    // Xs・Ys は道の位置。Stops は場所の角（x の番号, y の番号）で、0 番目が倉庫。
    // GotPath・BestPath は、通った角の番号を、回る順に並べたもの
    record TownTrial(int Seed, int[] Xs, int[] Ys, int Bridge, int[] Stops, int[] GotOrder, int[] BestOrder,
        int Got, int Best, int[] GotPath, int[] BestPath);

    // 橋 1 本の町。直線の表で決めた順を道で回った長さ（Got）と、最短（Best）
    static TownTrial OneTown(int seed)
    {
        var town = new RandomTown(seed, Places, 1);
        int[] back = Routes.BackToStart(town.Road);
        int[] got = Routes.Remember(town.Straight, Routes.BackToStart(town.Straight)).Order;
        var best = Routes.Remember(town.Road, back);
        return new(seed, town.X, town.Y, town.Bridges[0], town.Places, got, best.Order,
            Routes.Length(town.Road, back, got), best.Length, Path(town, got), Path(town, best.Order));
    }

    static int[] Path(RandomTown town, int[] order)
    {
        var path = new List<int> { town.Places[0] };
        foreach (int place in order.Append(0))
        {
            int start = path[^1];
            int[] from = town.Roads.ShortestFrom(start).From;
            var leg = new List<int>();
            for (int at = town.Places[place]; at != start; at = from[at]) leg.Add(at);
            leg.Reverse();
            path.AddRange(leg);
        }
        return [.. path];
    }

    record FieldTrial(int Seed, int[][] Points, int[] GotOrder, int[] BestOrder, int Near, int Got, int Best);

    // 道のない原っぱ。近い順（Near）、2-opt で直したもの（Got）、最短（Best）
    static FieldTrial OneField(int seed)
    {
        int[,] table = Geometry.Field(seed, Places);
        int[] back = Routes.BackToStart(table), order = Routes.Nearest(table);
        int near = Routes.Length(table, back, order), got = Routes.TwoOpt(table, back, order);
        var best = Routes.Remember(table, back);
        return new(seed, [.. Geometry.FieldPoints(seed, Places).Select(p => new[] { p.X, p.Y })],
            order, best.Order, near, got, best.Length);
    }
}
