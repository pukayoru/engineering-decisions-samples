// 使い方: dotnet run -c Release -- <route | ties | small | round | wall | two | cells | random | prices | check | time-cells | pictures>
Console.OutputEncoding = System.Text.Encoding.UTF8;
switch (args.FirstOrDefault())
{
    case "route": Demo.Route(); break;
    case "ties": Measure.Ties(); break;
    case "small": Demo.Small(); break;
    case "round": Demo.Round(); break;
    case "wall": Demo.Wall(); break;
    case "two": Demo.Two(); break;
    case "cells": Measure.Cells(); break;
    case "random": Measure.RandomCeilings(); break;
    case "prices": Measure.Prices(); break;
    case "check": Measure.Check(); break;
    case "time-cells": Measure.TimeCells(); break;
    case "pictures": Pictures.Write(); break;
    default: Console.WriteLine("route | ties | small | round | wall | two | cells | random | prices | check | time-cells | pictures"); break;
}
