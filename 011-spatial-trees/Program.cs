// 使い方: dotnet run -c Release -- <名前>
Console.OutputEncoding = System.Text.Encoding.UTF8;
switch (args.FirstOrDefault())
{
    case "small": Small.Trace(); break;
    case "shops": Measure.Shops(); break;
    case "buildings": Measure.Buildings(); break;
    case "longs": Measure.Longs(); break;
    case "same": Measure.Same(); break;
    case "shape": Small.Shape(); break;
    case "height": Measure.Height(); break;
    case "add": Measure.Add(); break;
    case "move": Measure.Move(); break;
    case "check": Measure.Check(); break;
    case "time-near": Measure.TimeNear(); break;
    case "time-build": Measure.TimeBuild(); break;
    case "pictures": Small.Pictures(); break;
    default: Console.WriteLine("small | shops | buildings | longs | same | shape | height | add | move | check | time-near | time-build | pictures"); break;
}
