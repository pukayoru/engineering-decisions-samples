// 使い方: dotnet run -c Release -- <下の名前のどれか>
Console.OutputEncoding = System.Text.Encoding.UTF8;
var commands = new (string Name, Action Run)[]
{
    ("sizes", Demo.Grow), ("fix", Demo.Fix), ("equal", Demo.Equal), ("closed", Demo.Closed), ("weight", Demo.Weight), ("cells", Demo.Cells),
    ("memory", Measure.Memory), ("check", Measure.Check),
    ("time-where", Measure.Where), ("time-inside", Measure.Inside), ("time-fix", Measure.Fixes), ("time-goals", Measure.Goals), ("time-size", Measure.Size),
    ("time-closed", Measure.Closed), ("time-weight", Measure.Weight), ("time-cells", Measure.Cells), ("time-reuse", Measure.Reuse), ("pictures", Pictures.Write),
};
var chosen = commands.FirstOrDefault(c => c.Name == args.FirstOrDefault());
if (chosen.Run != null) chosen.Run();
else Console.WriteLine(string.Join(" | ", commands.Select(c => c.Name)));
