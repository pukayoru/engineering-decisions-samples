using System.Text.Json;

// 動画の絵に使うデータを、JSON で出す。場所は [横, 縦]。単位は m（広い地図だけ km）
static class Pictures
{
    public static void Write()
    {
        var shops = Maps.ShopPlaces();
        var people = Maps.People(10_000);
        var (person, near, looked) = Example.Person(people);
        var (me, nine, right) = Example.Find(shops);
        var few = shops[..300];
        var (root, from, nearest, opened) = Example.Walk(few);
        var data = new
        {
            Shops = Places(shops.Take(4_000)),
            People = Places(people.Take(1_000)),
            Person = new
            {
                Me = Place(people[person]), CellSize = 50, Near = Places(near.Select(i => people[i])), LookedButFar = Places(looked.Except(near).Select(i => people[i])),
                NotLooked = Places(people.Where((p, i) => i != person && !looked.Contains(i) && Math.Abs(p.X - people[person].X) < 200 && Math.Abs(p.Y - people[person].Y) < 200)),
            },
            NineCells = new { Me = Place(me), CellSize = Example.Cell, Wrong = Place(shops[nine]), Right = Place(shops[right]), Around = Places(Example.Around(shops, me).Select(i => shops[i])) },
            WideMapKm = Kilometers(WideMap.Usual),
            SpreadMapKm = Kilometers(WideMap.Spread),
            EmptyMapKm = Kilometers(WideMap.Emptiest),
            Tree = new
            {
                Shops = Places(few), Me = Place(from), Nearest = Place(few[nearest]),
                Boxes = Example.Tips(root).Select(b => new { b.Left, b.Bottom, b.Right, b.Top, Count = b.Ids.Length, Opened = opened.Contains(b) }),
            },
        };
        Console.WriteLine(JsonSerializer.Serialize(data, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    }

    static double[][] Kilometers(Maps.Wide map) => Places(map.Points().Take(4_000).Select(p => new Point(p.X / 1000, p.Y / 1000)));
    static double[] Place(Point p) => [Math.Round(p.X, 1), Math.Round(p.Y, 1)];
    static double[][] Places(IEnumerable<Point> points) => [.. points.Select(Place)];
}
