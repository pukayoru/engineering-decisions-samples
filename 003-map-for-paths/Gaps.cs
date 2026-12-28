// マスの大きさと、すき間。マスの置き方を 50 通りにずらして、細い通路が残るかを数える
static class Gaps
{
    const int Shifts = 50;

    // 倉庫の細い通路（幅 1.0 m）を、幅 0.8 m の台車が通る。すき間に残る幅は 0.2 m
    public static void Aisle()
    {
        Console.WriteLine($"マスを横に {Shifts} 通りずらして、台車置き場から梱包台まで細い通路で行けた数");
        Console.WriteLine("  マス   | 中心だけ見る | マス全体を見る | 棚に触れたマスを消し、台車の半分をマスの数で削る");
        foreach (double cell in new[] { 100.0, 50, 25, 20, 40 / 3.0, 10, 8, 40 / 6.0, 6.5, 5.6, 5 })
        {
            double half = Warehouse.CartWidth / 2;
            double[] margins = [half, half + cell / 2, Math.Ceiling(half / cell - 1e-9) * cell + cell / 2];
            Console.WriteLine($"  {cell / 100:0.000} m | " + string.Join(" | ", margins.Select(m =>
                $"{Enumerable.Range(0, Shifts).Count(k => GoesThrough(cell, m, k)),2}（式 {Shifts * Math.Clamp((100 - 2 * m) / cell, 0, 1):0.0}）")));
        }
    }

    // 通路のまわりだけの地図で、下から上へ行けるか。回り道は 26 m あるので、15 m より短ければ細い通路を通っている
    static bool GoesThrough(double cell, double margin, int shift)
    {
        Map map = Maps.Grid(cell, margin, firstX: cell * (shift + 0.5) / Shifts);
        Spot below = new(1170, 200), above = new(1170, 1200);
        int a = map.Nearest(below), b = map.Nearest(above);
        return Search.Run(map, a, b).Cost < 1500;
    }

    // ななめの通路。中心を置ける幅が 0.2 m の、長さ 10 m の帯を、角度を変えて調べる
    public static void Slant()
    {
        const double strip = 20, length = 1000;
        Console.WriteLine($"中心を置ける幅 0.2 m、長さ 10 m の通路。マスの置き方を {Shifts} 通りにずらす");
        Console.WriteLine("  傾き | マス 0.2 m で通れた数（4 方向 / 8 方向） | 50 通り全部で通れた、いちばん大きいマス（4 方向 / 8 方向） | 式");
        foreach (int degrees in new[] { 0, 1, 5, 10, 20, 30, 40, 45 })
        {
            double t = degrees * Math.PI / 180, cos = Math.Cos(t), sin = Math.Sin(t);
            int Count(double cell, bool diagonal) => Enumerable.Range(0, Shifts).Count(k => Connected(strip, length, degrees, cell, diagonal, k));
            double Largest(bool diagonal)
            {
                double cell = 10;
                while (Count(cell + 0.1, diagonal) == Shifts) cell += 0.1;
                return cell;
            }
            Console.WriteLine($"  {degrees,2} 度 | {Count(20, false),2} / {Count(20, true),2} | {Largest(false):0.0} / {Largest(true):0.0} cm | "
                + $"{strip / (cos + sin):0.0} / {strip / Math.Max(cos, sin):0.0} cm");
        }
        // マス全体を見るときは、中心を置ける幅が、マスの大きさ × (cos + sin) だけ狭くなる
        foreach (double part in new[] { 2.0, 3 })
        {
            int center = 0, whole = 0;
            for (int degrees = 0; degrees <= 45; degrees++)
                for (int k = 0; k < Shifts; k++)
                {
                    double cell = strip / part, t = degrees * Math.PI / 180;
                    if (!Connected(strip, length, degrees, cell, false, k)) center++;
                    if (!Connected(strip - cell * (Math.Cos(t) + Math.Sin(t)), length, degrees, cell, false, k)) whole++;
                }
            Console.WriteLine($"  マスを幅の {part} 分の 1 にして、0〜45 度を 1 度ずつ、4 方向、{46 * Shifts:N0} 通り: 通れなかったのは、中心を見ると {center}、マス全体を見ると {whole}");
        }
    }

    // 帯の下の端から上の端まで、中心が帯に入るマスだけで、つながるか。両端の外は広い部屋
    static bool Connected(double strip, double length, int degrees, double cell, bool diagonal, int shift)
    {
        double t = degrees * Math.PI / 180, cos = Math.Cos(t), sin = Math.Sin(t);
        double dx = cell * (shift + 0.5) / Shifts, dy = cell * ((shift * 7 + 3) % Shifts + 0.5) / Shifts;
        (double Along, double Across) Place(int c, int r)
        {
            double x = c * cell + dx, y = r * cell + dy;
            return (x * sin + y * cos, x * cos - y * sin);
        }
        bool Free(int c, int r)
        {
            var (along, across) = Place(c, r);
            return along > -60 && along < length + 60 && Math.Abs(across) <= (along >= 0 && along <= length ? strip / 2 : 60);
        }
        var seen = new HashSet<(int, int)>();
        var next = new Stack<(int, int)>();
        for (int c = -10; c <= 10; c++)
            for (int r = -10; r <= 10; r++)
                if (Free(c, r) && Place(c, r).Along < 0 && seen.Add((c, r))) next.Push((c, r));
        while (next.TryPop(out var at))
        {
            var (c, r) = at;
            if (Place(c, r).Along > length) return true;
            for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                    if ((diagonal || i == 0 || j == 0) && Free(c + i, r + j) && seen.Add((c + i, r + j))) next.Push((c + i, r + j));
        }
        return false;
    }
}
