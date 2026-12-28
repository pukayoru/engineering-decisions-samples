// 使い方: dotnet run -c Release -- <名前>
Console.OutputEncoding = System.Text.Encoding.UTF8;
switch (args.FirstOrDefault())
{
    case "warehouse": Demo.InWarehouse(); break;
    case "trace": Demo.Trace(); break;
    case "again": Demo.Again(); break;
    case "breaks": Measure.Breaks(); break;
    case "weight": Measure.Weight(); break;
    case "holes": Measure.Holes(); break;
    case "random-test": RandomTest.Run(); break;
    case "test": Measure.Test(); break;
    case "check": Measure.Check(); break;
    case "ties": Measure.Ties(); break;
    case "time-test": Measure.TimeTest(); break;
    case "pictures": Pictures.Write(); break;
    default: Console.WriteLine("warehouse | trace | again | breaks | weight | holes | random-test | test | check | ties | time-test | pictures"); break;
}
