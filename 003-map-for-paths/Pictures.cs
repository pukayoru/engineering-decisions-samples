using System.Text.Json;

// 動画の絵に使うデータ。単位は cm。道は、通った点を順に並べたもの
static class Pictures
{
    const double Cart = Warehouse.CartWidth / 2;

    public static void Write()
    {
        var faces = new Faces(Cart);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            shelves = Warehouse.Shelves,
            grown = Warehouse.Shelves.Select(s => s.Grow(Cart)),
            faces = faces.Boxes,
            doors = faces.Doors,
            lines = new { x = Maps.LineX, y = Maps.LineY },
            freeCells = new[] { 100.0, 20 }.Select(c => new { cell = c, centers = Maps.Grid(c, Cart).Points.Select(P) }),
            pairs = new[]
            {
                Pair("台車置き場 → 梱包台", Warehouse.CartPark, Warehouse.Packing),
                Pair("荷受け口 → 梱包台", Warehouse.Receiving, Warehouse.Packing),
                Pair("荷受け口 → 出荷口", Warehouse.Receiving, Warehouse.Shipping),
            },
        }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    }

    static object Pair(string name, Spot a, Spot b)
    {
        Map eightMap = Maps.Grid(20, Cart, diagonal: true), lines = Maps.Lines(a, b), corners = Maps.Corners(a, b, Cart);
        List<Spot> eight = Demo.OnGrid(eightMap, a, b).Path;
        return new
        {
            name,
            grid100 = Path(Demo.OnGrid(Maps.Grid(100, Cart), a, b).Path),
            grid4 = Path(Demo.OnGrid(Maps.Grid(20, Cart), a, b).Path),
            grid8 = Path(eight),
            straightened = Path(Maps.Straighten(eight, Cart)),
            lines = Path(Demo.Spots(lines, Search.Run(lines, 0, 1).Path)),
            faces = Path(new Faces(Cart).Find(a, b).Path),
            corners = Path(Demo.Spots(corners, Search.Run(corners, 0, 1).Path)),
        };
        static IEnumerable<double[]> Path(List<Spot> path) => path.Select(P);
    }

    static double[] P(Spot p) => [p.X, p.Y];
}
