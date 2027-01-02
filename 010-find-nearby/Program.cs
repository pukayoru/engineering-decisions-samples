// 使い方: dotnet run -c Release -- <名前>。名前の一覧は、何も付けずに動かすと出る
Console.OutputEncoding = System.Text.Encoding.UTF8;
switch (args.FirstOrDefault())
{
    case "two": Demo.Two(); break;
    case "people": Demo.People(); break;
    case "cells": Demo.Cells(); break;
    case "nine": Demo.Nine(); break;
    case "negative": Demo.Negative(); break;
    case "sized": Sized.Write(); break;
    case "degrees": Demo.Degrees(); break;
    case "wide": WideMap.Counts(); break;
    case "check": Check.Run(); break;
    case "time-shops": Timing.Shops(); break;
    case "time-people": Timing.People(); break;
    case "time-pairs": Timing.Pairs(); break;
    case "time-limit": Timing.Limit(); break;
    case "time-cells": Timing.Cells(); break;
    case "time-nearest": Timing.Nearest(); break;
    case "time-wide": WideMap.Time(); break;
    case "time-wide-people": WideMap.TimePeople(); break;
    case "wide-gaps": WideMap.Gaps(); break;
    case "examples": Example.Others(); break;
    case "pictures": Pictures.Write(); break;
    default: Console.WriteLine("two | people | cells | nine | negative | sized | degrees | wide | wide-gaps | examples | check | time-shops | time-people | time-pairs | time-limit | time-cells | time-nearest | time-wide | time-wide-people | pictures"); break;
}
