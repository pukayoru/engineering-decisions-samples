// 使い方: dotnet run -c Release -- <four | reach | maps | goals | exit | puzzle | check | time-four | time-maps | time-goals | pictures>
Console.OutputEncoding = System.Text.Encoding.UTF8;
switch (args.FirstOrDefault())
{
    case "four": Demo.Four(); break;
    case "reach": Demo.Reach(); break;
    case "maps": Measure.ThreeMaps(); break;
    case "goals": Measure.Goals(); break;
    case "exit": Measure.ToExit(); break;
    case "puzzle": Demo.Puzzle(); break;
    case "check": Measure.Check(); break;
    case "time-four": Measure.TimeFour(); break;
    case "time-maps": Measure.TimeMaps(); break;
    case "time-goals": Measure.TimeGoals(); break;
    case "pictures": Pictures.Write(); break;
    default: Console.WriteLine("four | reach | maps | goals | exit | puzzle | check | time-four | time-maps | time-goals | pictures"); break;
}
