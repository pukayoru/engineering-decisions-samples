static class Demo
{
    // 輪になった道。倉 -3- A -3- B -3- C -3- D -4- 倉
    public static void Ring()
    {
        var roads = new Roads(5);
        foreach (var (a, b, km) in new[] { (0, 1, 3), (1, 2, 3), (2, 3, 3), (3, 4, 3), (4, 0, 4) })
            roads.BothWays(a, b, km);

        var (km0, from) = roads.ShortestFrom(0);
        Console.WriteLine("ダイクストラの答え（倉から、それぞれへ）");
        for (int p = 1; p < 5; p++)
            Console.WriteLine($"  {Program.Name(p)}: {km0[p]} km、ひとつ手前は {Program.Name(from[p])}");

        int[,] table = roads.Table([0, 1, 2, 3, 4]);
        int[] finish = Routes.BackToStart(table);
        int[] byDistance = [.. Enumerable.Range(1, 4).OrderBy(p => km0[p])];
        var best = Routes.TryAll(table, finish, cut: false);
        Console.WriteLine($"倉から近い順に並べる: {Program.Show(byDistance, "→倉")} = {Routes.Length(table, finish, byDistance)} km");
        Console.WriteLine($"24 通りを全部試す:    {Program.Show(best.Order!, "→倉")} = {best.Length} km");

        // B から C へだけ通れる一方通行にする
        roads = new Roads(5);
        foreach (var (a, b, km) in new[] { (0, 1, 3), (1, 2, 3), (3, 4, 3), (4, 0, 4) }) roads.BothWays(a, b, km);
        roads.OneWay(2, 3, 3);
        table = roads.Table([0, 1, 2, 3, 4]);
        finish = Routes.BackToStart(table);
        Console.WriteLine("B→C を一方通行にする");
        Console.WriteLine($"  表の中身: B→C {table[2, 3]} km、C→B {table[3, 2]} km");
        foreach (int[] order in new int[][] { [1, 2, 3, 4], [4, 3, 2, 1] })
            Console.WriteLine($"  {Program.Show(order, "→倉")} = {Routes.Length(table, finish, order)} km");
    }

    // 動画の配達の町。西倉庫を出て、10 軒を回る
    public static void Town()
    {
        int[,] straight = DeliveryTown.Straight(DeliveryTown.West);
        OneDay("いつもの日（橋は 2 本）", DeliveryTown.Road(DeliveryTown.West));
        OneDay("東の橋が通行止めの日（橋は西の 1 本だけ）", DeliveryTown.Road(DeliveryTown.West, bridges: 1));

        void OneDay(string day, int[,] road)
        {
            Console.WriteLine($"■ {day}");
            int[] back = Routes.BackToStart(road), any = Routes.AnywhereIsFine(road);
            int[] toA = [.. Enumerable.Range(0, 11).Select(p => p == 1 ? 0 : 1_000_000)];    // A 以外で終わると、大きな罰
            int[] best = Routes.TryAll(road, back, cut: false).Order!;

            Console.WriteLine(" 倉庫に戻る");
            Line("倉庫からの道のりが短い順に、並べただけ", [.. Enumerable.Range(1, 10).OrderBy(p => road[0, p])], back);
            Line("直線の表で、全部試す", Routes.TryAll(straight, Routes.BackToStart(straight), cut: false).Order!, back);
            int[] near = Routes.Nearest(road);
            Line("道のりの表で、近い順", near, back);
            Routes.TwoOpt(road, back, near);
            Line("道のりの表で、近い順 + 2-opt", near, back);
            Line("道のりの表で、全部試す", best, back);

            Console.WriteLine(" 倉庫に戻らない");
            int[] reversed = [.. best.Reverse()];
            Line("戻る順を求めて、最後だけ省く（どちら回りか、短いほう）",
                Routes.Length(road, any, best) <= Routes.Length(road, any, reversed) ? best : reversed, any);
            Line("どこで終わってもよい、で全部試す", Routes.TryAll(road, any, cut: false).Order!, any);
            Line("A で終わる、で全部試す", Routes.TryAll(road, toA, cut: false).Order!, toA);

            Console.WriteLine(" 倉庫に戻る。ただし A には、決めた道のりまでに着く");
            foreach (int limitA in new[] { 1000, 900 })
            {
                int[] limit = [.. Enumerable.Repeat(int.MaxValue, 11)];
                limit[1] = limitA;
                int[]? inTime = Routes.TryAll(road, back, cut: true, limit).Order;
                if (inTime == null) Console.WriteLine($"  （答えなし）      … A に {limitA:N0} m までに着く順は、1 つもない");
                else Line($"A に {limitA:N0} m までに着く", inTime, back);
            }

            void Line(string what, int[] order, int[] finish) => Console.WriteLine(
                $"  {Routes.Length(road, finish, order),6:N0} m  {string.Concat(order.Select(Program.Name))}  … {what}");
        }
    }

    // 通りの数を、式と、本当に並べて数えた数で比べる
    public static void Count()
    {
        Console.WriteLine("n = 回る場所の数（倉は数に入れない）");
        Console.WriteLine("  n | 倉から出る n! | うち、輪で向きを区別しない | 倉がなく、輪で回る | 倉がなく、輪で、向きも区別しない");
        for (int n = 3; n <= 7; n++)
        {
            var orders = Permute([.. Enumerable.Range(1, n)]).ToList();
            int Distinct(Func<int[], string> same) => orders.Select(same).Distinct().Count();
            string Text(IEnumerable<int> o) => string.Join(",", o);
            string EitherWay(int[] o) => new[] { Text(o), Text(o.Reverse()) }.Min(StringComparer.Ordinal)!;
            int[] From1(int[] o) { int i = Array.IndexOf(o, 1); return [.. o[i..], .. o[..i]]; }
            string LoopEitherWay(int[] o) =>
                new[] { Text(From1(o)), Text(From1([.. o.Reverse()])) }.Min(StringComparer.Ordinal)!;
            Console.WriteLine($"  {n} | {orders.Count} | {Distinct(EitherWay)} | {Distinct(o => Text(From1(o)))} | {Distinct(LoopEitherWay)}");
        }
        Console.WriteLine("  n! :");
        long f = 1;
        for (int n = 1; n <= 20; n++)
        {
            f *= n;
            if (n >= 8) Console.WriteLine($"  {n,2} | {f:N0}");
        }
    }

    public static IEnumerable<int[]> Permute(int[] items)
    {
        if (items.Length <= 1) { yield return items; yield break; }
        for (int i = 0; i < items.Length; i++)
            foreach (int[] rest in Permute([.. items[..i], .. items[(i + 1)..]]))
                yield return [items[i], .. rest];
    }
}
