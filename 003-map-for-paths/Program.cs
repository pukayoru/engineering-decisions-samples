// 使い方: dotnet run -c Release -- <名前>
Console.OutputEncoding = System.Text.Encoding.UTF8;
var commands = new Dictionary<string, Action>
{
    ["story"] = Demo.Story, ["compare"] = Demo.Compare, ["size"] = Demo.Size, ["change"] = Demo.Change, ["cost"] = Demo.Cost,
    ["aisle"] = Gaps.Aisle, ["slant"] = Gaps.Slant,
    ["pairs"] = Measure.Pairs, ["finer"] = Measure.Finer, ["check"] = Measure.Check, ["time-grid"] = Measure.TimeGrid,
    ["pictures"] = Pictures.Write,
};
if (args.Length > 0 && commands.TryGetValue(args[0], out var run)) run();
else Console.WriteLine(string.Join(" | ", commands.Keys));
