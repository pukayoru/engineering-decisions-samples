using System.Text.Encodings.Web;
using System.Text.Json;

// 動画の絵に使う、天井の物と、段階ごとのダクトの角の点を、JSON で出す（単位は cm）
static class Pictures
{
    public static void Write()
    {
        Grid thin = Grid.Of(Ceiling.Fan, Ceiling.Hood, margin: 0), grid = Grid.Of(Ceiling.Fan, Ceiling.Hood);
        // 長さだけで選んだ道のうち、曲がりの回数が、最短の道全部のまん中（27 回）と同じもの
        Rules typical = Enumerable.Range(1, 1000).Select(seed => new Rules(Memory.Place) { Tie = Tie.Random, Seed = seed })
            .First(r => Search.Find(grid, r)!.Bends == 27);
        var data = new
        {
            room = new[] { Ceiling.Width, Ceiling.Depth, Ceiling.Height },
            lowest = Ceiling.LowestZ,
            things = Ceiling.Things.Select(b => new { b.Name, from = new[] { b.X1, b.Y1, b.Z1 }, to = new[] { b.X2, b.Y2, b.Z2 } }),
            routes = new Dictionary<string, object>
            {
                ["長さだけ・太さなし"] = Corners(thin, new Rules(Memory.Place)),
                ["長さだけ・太さあり"] = Corners(grid, new Rules(Memory.Place)),
                ["長さだけ・太さあり・曲がり 27 回"] = Corners(grid, typical),
                ["曲がり・場所だけ"] = Corners(grid, new Rules(Memory.Place, Demo.BendCost)),
                ["曲がり・場所と向き"] = Corners(grid, new Rules(Memory.PlaceAndWay, Demo.BendCost)),
                ["半径も守る"] = Corners(grid, Demo.Buildable()),
                ["2 本・1 本目が先・1 本目"] = One(Ceiling.Fan, Ceiling.Hood, null).Corners,
                ["2 本・1 本目が先・2 本目"] = One(Ceiling.Fan2, Ceiling.Hood2, One(Ceiling.Fan, Ceiling.Hood, null).Things).Corners,
                ["2 本・2 本目が先・2 本目"] = One(Ceiling.Fan2, Ceiling.Hood2, null).Corners,
                ["2 本・2 本目が先・1 本目"] = One(Ceiling.Fan, Ceiling.Hood, One(Ceiling.Fan2, Ceiling.Hood2, null).Things).Corners,
                ["壁に沿わせる"] = Corners(Demo.WithCheapWalls(60), Demo.Buildable() with { CheapestPercent = 60 }),
            },
        };
        Console.WriteLine(JsonSerializer.Serialize(data, new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
    }

    static int[][] Corners(Grid grid, Rules rules) => Corners(grid, Search.Find(grid, rules)!);
    static int[][] Corners(Grid grid, Route route) => [.. Demo.Corners(grid, route).Select(c => new[] { c.X, c.Y, c.Z })];

    static (int[][] Corners, IEnumerable<Box> Things) One((int, int, int) from, (int, int, int) to, IEnumerable<Box>? other)
    {
        Grid grid = Grid.Of(from, to, other: other);
        Route route = Search.Find(grid, Demo.Buildable())!;
        return (Corners(grid, route), Demo.AsThings(grid, route));
    }
}
