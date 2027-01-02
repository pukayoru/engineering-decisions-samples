// 使い方: dotnet run -c Release -- <memo | cut | fold | compare | test | index | check | time-find | time-index | time-size | time-compare | lists | export>
Console.OutputEncoding = new System.Text.UTF8Encoding(false);
switch (args.FirstOrDefault())
{
    case "memo": Demo.Memo(); break;
    case "cut": Demo.Cut(); break;
    case "fold": Demo.Fold(); break;
    case "compare": Demo.Compare(); break;
    case "test": Demo.Test(); break;
    case "index": Demo.Index(); break;
    case "check": Measure.Check(); break;
    case "time-find": Measure.TimeFind(); break;
    case "time-index": Measure.TimeIndex(); break;
    case "time-size": Measure.TimeSize(); break;
    case "time-compare": Measure.TimeCompare(); break;
    case "lists": Demo.Lists(); break;
    case "export": Demo.Export(); break;
    default: Console.WriteLine("memo | cut | fold | compare | test | index | check | time-find | time-index | time-size | time-compare | lists | export"); break;
}
