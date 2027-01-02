// 大きさのあるもの。建物を、縦横にまっすぐな長方形で表す
public readonly record struct Building(float Left, float Bottom, float Right, float Top)
{
    public Point Center => new((Left + Right) / 2, (Bottom + Top) / 2);

    // いる所から、建物のいちばん近い所まで（中にいれば 0）
    public double Distance(Point me)
    {
        float dx = MathF.Max(0, MathF.Max(Left - me.X, me.X - Right)), dy = MathF.Max(0, MathF.Max(Bottom - me.Y, me.Y - Top));
        return Math.Sqrt(dx * dx + dy * dy);
    }
}

static class Sized
{
    // 2 万の建物。100 に 1 つは、200〜1,000 m の細長いもの（公園、駅、倉庫のつもり）
    public static Building[] Buildings()
    {
        var random = new Random(11);
        return [.. Town.Points(20_000, clustered: true, seed: 10).Select(p =>
        {
            float w = random.Next(100) == 0 ? 200 + random.NextSingle() * 800 : 10 + random.NextSingle() * 40, h = 10 + random.NextSingle() * 40;
            if (random.Next(2) == 0) (w, h) = (h, w);
            return new Building(p.X, p.Y, p.X + w, p.Y + h);
        })];
    }

    public static void Write()
    {
        var all = Buildings();
        var asks = Maps.Askers(2_000, clustered: false);
        int wrong = 0, missed = 0, near = 0;
        (Point Me, int ByCenter, int Right, double Gap) worst = default;
        foreach (var p in asks)
        {
            var me = new Point(MathF.Round(p.X), MathF.Round(p.Y));
            int byCenter = Enumerable.Range(0, all.Length).MinBy(i => Brute.Distance(all[i].Center, me)), right = Nearest(all, me);
            double gap = all[byCenter].Distance(me) - all[right].Distance(me);
            if (gap > 0) wrong++;
            if (gap > worst.Gap) worst = (me, byCenter, right, gap);
            near += all.Count(b => b.Distance(me) <= 50);
            missed += all.Count(b => b.Distance(me) <= 50 && Brute.Distance(b.Center, me) > 50);
        }
        Console.WriteLine($"建物 {all.Length:N0}（うち細長いもの {all.Count(b => Math.Max(b.Right - b.Left, b.Top - b.Bottom) >= 200)}）。{asks.Length:N0} か所から");
        Console.WriteLine($"  まん中の点で比べると、違う建物が返る {wrong:N0} か所");
        Console.WriteLine($"  50 m 以内の建物 合計 {near:N0} のうち、まん中の点で比べると見落とす {missed:N0}");
        var (w, r) = (all[worst.ByCenter], all[worst.Right]);
        Console.WriteLine($"  差がいちばん大きい例: いる所 ({worst.Me.X}, {worst.Me.Y})");
        Console.WriteLine($"    まん中の点で選んだ建物: 左下 ({w.Left:F0}, {w.Bottom:F0}) 右上 ({w.Right:F0}, {w.Top:F0})。壁まで {w.Distance(worst.Me):F0} m、まん中まで {Brute.Distance(w.Center, worst.Me):F0} m");
        Console.WriteLine($"    本当に近い建物:         左下 ({r.Left:F0}, {r.Bottom:F0}) 右上 ({r.Right:F0}, {r.Top:F0})。壁まで {r.Distance(worst.Me):F0} m、まん中まで {Brute.Distance(r.Center, worst.Me):F0} m");
    }

    public static int Nearest(Building[] all, Point me)
    {
        int best = -1;
        double bestD = double.MaxValue;
        for (int i = 0; i < all.Length; i++)
        {
            double d = all[i].Distance(me);
            if (d < bestD) (best, bestD) = (i, d);
        }
        return best;
    }
}
