// 使い方: dotnet run -c Release -- <名前>
Console.OutputEncoding = System.Text.Encoding.UTF8;
var commands = new (string Name, Action Run)[]
{
    ("town", ShowTown), ("looks", Demo.Looks), ("total", Demo.Total), ("lost", Demo.Lost), ("range", Demo.Range), ("duplicates", Demo.Duplicates),
    ("stale", Demo.Stale), ("memory", Demo.Memory), ("check", Measure.Check), ("pictures", Demo.Pictures),
    ("time-join", Measure.TimeJoin), ("time-scan", Measure.TimeScan), ("time-near", Measure.TimeNear), ("time-break", Measure.TimeBreak), ("time-product", Measure.TimeProduct), ("time-rebuild", Measure.TimeRebuild),
    ("time-small", Measure.TimeSmall), ("time-add", Measure.TimeAdd), ("time-set", Measure.TimeSet)
};
Action? run = commands.FirstOrDefault(c => c.Name == args.FirstOrDefault()).Run;
if (run is null) Console.WriteLine(string.Join(" | ", commands.Select(c => c.Name)));
else { run(); Measure.Finish(); }

// 店の一覧の確かめ
static void ShowTown()
{
    var shops = Town.Shops();
    foreach (var s in shops.Take(8)) Console.WriteLine($"{s.Id} {s.Name} {s.Budget:N0} 円 ({s.X:F0}, {s.Y:F0}) {s.Text}");
    Console.WriteLine($"店 {shops.Count:N0} 件。番号の重なり {shops.Count - shops.DistinctBy(s => s.Id).Count()}、予算の種類 {shops.DistinctBy(s => s.Budget).Count()}、予算 {shops.Min(s => s.Budget):N0}〜{shops.Max(s => s.Budget):N0} 円");
    Console.WriteLine($"照合: 番号の合計 {shops.Sum(s => (long)s.Id)}、予算の合計 {shops.Sum(s => (long)s.Budget)}");
}
