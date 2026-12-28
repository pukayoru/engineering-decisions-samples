using System.Text.Json;

// 動画の絵に使うデータ。マスの番号は、左下から右へ、次に上へ。Looked は、調べた順
static class Pictures
{
    record Way(string Name, double Meters, double Seconds, int[] Looked, int[] Path);
    record Picture(string Name, int Width, int Height, int Start, int Goal, int[] Closed, Way[] Ways);

    public static void Write()
    {
        Grid map = Maps.Warehouse();
        int start = map.At(Warehouse.Receiving), goal = map.At(Warehouse.Shipping);
        var pictures = new List<Picture> { Make("倉庫", map, start, goal, Demo.FastestMsPerCm), Make("どこも同じ速さの倉庫", Maps.Warehouse(even: true), start, goal, 10) };
        foreach (var (name, make) in Measure.Kinds)
        {
            // 貪欲の答えが、最短にいちばん近い地図と、いちばん遠い地図（200 通りの中で）
            var maps = Enumerable.Range(1, 200).Select(make).OrderBy(m =>
                (double)Searches.Search(m.Map, m.Start, m.Goal, Searches.ByGreedy(m.Map, m.Goal)).Ms[m.Goal]
                / Searches.Search(m.Map, m.Start, m.Goal, Searches.ByDijkstra).Ms[m.Goal]).ToArray();
            pictures.Add(Make(name + "・貪欲が良い", maps[0].Map, maps[0].Start, maps[0].Goal, 10));
            pictures.Add(Make(name + "・貪欲がひどい", maps[^1].Map, maps[^1].Start, maps[^1].Goal, 10));
        }
        // 幅優先で、梱包台からどこまで行けるか。荷物を 1 か所ずつ足す
        (int, int, int, int) left = (700, 1100, 800, 1400), right = (1500, 1100, 1600, 1400), aisle = (1120, 900, 1220, 1000);
        pictures.Add(Reach("荷物なし", map));
        pictures.Add(Reach("上の通路の 2 か所に荷物", Maps.Warehouse(pallets: [left, right])));
        pictures.Add(Reach("細い通路にも荷物", Maps.Warehouse(pallets: [left, right, aisle])));
        pictures.Add(ToExit(map));
        Console.WriteLine(JsonSerializer.Serialize(pictures, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        }));
    }

    static IEnumerable<int> Closed(Grid map) => Enumerable.Range(0, map.Open.Length).Where(at => !map.Open[at]);

    static Picture Reach(string name, Grid map)
    {
        int start = map.At(Warehouse.Packing);
        return new(name, map.Width, map.Height, start, map.At(Warehouse.Shipping), [.. Closed(map)], [new("幅優先", 0, 0, [.. Searches.Reach(map, start)], [])]);
    }

    // 出口から 1 回だけ、全部へ広げる。道は、4 か所から出口まで
    static Picture ToExit(Grid map)
    {
        int exit = map.At(Warehouse.Shipping);
        var log = new List<int>();
        Found f = Searches.Search(map, exit, -1, Searches.ByDijkstra, log);
        (int X, int Y)[] people = [Warehouse.Receiving, (1170, 150), Warehouse.Packing, (350, 1250)];
        return new("出口から広げる", map.Width, map.Height, exit, exit, [.. Closed(map)], [new("ダイクストラ", 0, 0, [.. log], []), .. people.Select((p, i) =>
        {
            int[] path = [.. (f with { Goal = map.At(p) }).Path.Reverse()];
            return new Way($"{i + 1} 人目", (path.Length - 1) / 5.0, f.Ms[map.At(p)] / 1000.0, [], path);
        })]);
    }

    static Picture Make(string name, Grid map, int start, int goal, int msPerCm) =>
        new(name, map.Width, map.Height, start, goal, [.. Enumerable.Range(0, map.Open.Length).Where(at => !map.Open[at])],
            [.. Demo.Four(map, goal, msPerCm).Select(m =>
            {
                var log = new List<int>();
                Found f = Searches.Search(map, start, goal, m.Rule, log);
                return new Way(m.Name, f.Steps[goal] / 5.0, f.Ms[goal] / 1000.0, [.. log], f.Path);
            })]);
}
