// 使い方: dotnet run -c Release -- <ring | town | count | check | time-all | time-dp | time-near | gap | conditions | pictures>
Console.OutputEncoding = System.Text.Encoding.UTF8;
switch (args.FirstOrDefault())
{
    case "ring": Demo.Ring(); break;
    case "town": Demo.Town(); break;
    case "count": Demo.Count(); break;
    case "check": Measure.Check(); break;
    case "time-all": Measure.TimeTryAll(); break;
    case "time-dp": Measure.TimeRemember(); break;
    case "time-near": Measure.TimeNearest(); break;
    case "gap": Measure.Gap(); break;
    case "conditions": Measure.Conditions(); break;
    case "pictures": Pictures.Write(); break;
    default: Console.WriteLine("ring | town | count | check | time-all | time-dp | time-near | gap | conditions | pictures"); break;
}

partial class Program
{
    public static string Name(int place) => place == 0 ? "倉" : ((char)('A' + place - 1)).ToString();
    public static string Show(int[] order, string end = "") =>
        "倉→" + string.Join("→", order.Select(Name)) + end;
}
