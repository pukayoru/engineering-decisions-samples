using System.Text.Encodings.Web;
using System.Text.Json;

// 動画の絵に使うデータを、JSON で出す。マスの番号は、左下から右へ、次に上へ。Looked は、調べた順
static class Pictures
{
    record Way(string Name, double Meters, double Seconds, int[] Looked, int[] Path);
    record Picture(string Name, int Width, int Height, int Start, int Goal, int[] Closed, Way[] Ways);
    record Trial(int Seed, int Start, int Goal, int[] Closed, int[] Speed, double App, double Ruler, int[] AppPath, int[] RulerPath);

    public static void Write()
    {
        var grid = Grid.FromWarehouse();
        int start = grid.At(Warehouse.Receiving), goal = grid.At(Warehouse.Shipping);
        var warehouse = new Picture("倉庫", grid.Columns, grid.Rows, start, goal, [.. Closed(grid)],
        [
            Make(grid, "見積もり 1 倍（直した A*）", start, goal, 1), Make(grid, "見積もり 2 倍（アプリの A*）", start, goal, 2),
            Make(grid, "見積もり 3 倍", start, goal, 3), Make(grid, "見積もり 5 倍", start, goal, 5), Make(grid, "見積もり 0", start, goal, 0),
        ]);
        // 動画に出したテストの、種 1〜23 と、はじめて違う答えが出る種 244。アプリの A*（1 m に 1 秒）と、ものさし
        var tests = Enumerable.Range(1, 23).Append(244).Select(seed =>
        {
            var small = Grid.Small(seed, 5, 10, 30);
            var roads = small.Roads();
            var (a, b) = small.TwoOpenCells(seed);
            Answer app = Search.AStar(roads, a, b, small.Remaining(b, 10)), ruler = Search.Ruler(roads, a, b);
            return new Trial(seed, a, b, [.. Closed(small)], small.Speed, Seconds(app), Seconds(ruler), app.Path ?? [], ruler.Path ?? []);
        });
        Console.WriteLine(JsonSerializer.Serialize(new { warehouse, tests }, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        }));
    }

    static double Seconds(Answer a) => a.Path == null ? -1 : a.Time / 1000.0;
    static IEnumerable<int> Closed(Grid grid) => Enumerable.Range(0, grid.Open.Length).Where(p => !grid.Open[p]);

    static Way Make(Grid grid, string name, int start, int goal, int times)
    {
        var log = new List<int>();
        Answer a = Search.AStar(grid.Roads(), start, goal, grid.Remaining(goal, grid.Fastest * times), (here, _, _) => log.Add(here));
        return new(name, (a.Path!.Length - 1) * grid.Cell / 100.0, a.Time / 1000.0, [.. log], a.Path);
    }
}
