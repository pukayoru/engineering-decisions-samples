using System.Text.Encodings.Web;
using System.Text.Json;

// 動画の絵に使うデータを、JSON で出す。マスの番号は、左下から右へ、次に上へ。Looked は、調べた順
static class Pictures
{
    record Way(string Name, double Seconds, int[] Looked, int[] Path);
    record Picture(string Name, int Width, int Height, int Start, int Goal, int[] Closed, Way[] Ways);

    // 印を付けた順を、書き残すだけの部品。探し方は変わらない
    readonly struct Logged(Marks marks, List<int> log) : IDone
    {
        public void Add(int cell) { marks.Add(cell); log.Add(cell); }
        public bool Contains(int cell) => marks.Contains(cell);
    }

    public static void Write()
    {
        var big = new BigWarehouse(2, 3);
        var (start, goal) = big.FarTrip;
        var shut = new BigWarehouse(2, 3, 20, BigWarehouse.BoxesAtAisle(0, 0));
        int near = big.InsideAisle(0, 0);
        int[] region = Other.Regions(shut.Floor);
        var (hall, from, to) = Other.DeadEndHall();
        Picture[] pictures =
        [
            Make("大きい倉庫", big.Floor, start, goal, 1, 1.5, 2),
            Make("すぐ隣の通路・荷物なし", big.Floor, start, near, 1),
            Make("すぐ隣の通路・荷物あり", shut.Floor, start, near, 1),
            Make("すぐ隣の通路・荷物あり", shut.Floor, start, near) with
            {
                Name = "番号を付ける",
                Ways = [.. Enumerable.Range(1, region.Max()).Select(n => new Way($"番号 {n}", 0, [.. Enumerable.Range(0, region.Length).Where(c => region[c] == n)], []))],
            },
            Make("行き止まりの作業場", hall, from, to, 1, 2),
        ];
        Console.WriteLine(JsonSerializer.Serialize(pictures, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        }));
    }

    static Picture Make(string name, Floor floor, int start, int goal, params double[] weights) =>
        new(name, floor.Columns, floor.Rows, start, goal, [.. Enumerable.Range(0, floor.Count).Where(c => floor.MsPerCm[c] == 0)],
            [.. weights.Select(w =>
            {
                var log = new List<int>();
                Answer a = Search.Find(floor, start, goal, Heap.New(), new Logged(new Marks(floor.Count), log), onlyBetter: true, w);
                return new Way($"見積もり {w} 倍", a.Milliseconds / 1000.0, [.. log], a.Route);
            })]);
}
