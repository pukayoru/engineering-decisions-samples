// 周りの 9 マスで止めると、違う店が返る所の実物。絵にするので、まわりの店が少ない所を選ぶ
static class Example
{
    public const float Cell = 25;

    public static (Point Me, int Nine, int Right) Find(Point[] shops)
    {
        var grid = new Grid(shops, Cell, Town.Size);
        var tree = new Tree(shops);
        (Point, int, int) best = default;
        double most = 0;
        foreach (var p in Maps.Askers(10_000, clustered: false))
        {
            var me = new Point(MathF.Round(p.X), MathF.Round(p.Y));      // 画面に出せるように、1 m きざみにする
            int nine = grid.NearestInNine(me.X, me.Y), right = tree.Nearest(me.X, me.Y);
            if (nine < 0) continue;
            double gap = Brute.Distance(shops[nine], me) - Brute.Distance(shops[right], me);
            if (gap > most) (best, most) = ((me, nine, right), gap);
        }
        return best;
    }

    public static void Write()
    {
        var shops = Town.Shops();
        var places = Maps.ShopPlaces();
        var (me, nine, right) = Find(places);
        Console.WriteLine($"違う店が返る例（25 m のマス）: いる所 ({me.X}, {me.Y})、マス {CellOf(me)}");
        Console.WriteLine($"  9 マスで止めた答え: {Line(nine)}");
        Console.WriteLine($"  本当に近い店:       {Line(right)}");
        Console.WriteLine("  まわり（いる所のマスから、縦横 3 マスずつ外まで）の店:");
        foreach (int i in Around(places, me)) Console.WriteLine($"    {Line(i)}");

        string Line(int i) => $"{shops[i].Name}（{places[i].X:F1}, {places[i].Y:F1}）マス {CellOf(places[i])}、{Brute.Distance(places[i], me):F1} m";
    }

    public static (int X, int Y) CellOf(Point p) => ((int)MathF.Floor(p.X / Cell), (int)MathF.Floor(p.Y / Cell));

    public static int[] Around(Point[] shops, Point me) =>
        [.. Enumerable.Range(0, shops.Length).Where(i => Math.Abs(CellOf(shops[i]).X - CellOf(me).X) <= 3 && Math.Abs(CellOf(shops[i]).Y - CellOf(me).Y) <= 3).OrderBy(i => Brute.Distance(shops[i], me))];

    // 50 m のマスで、50 m 以内の人を探す 1 人。平均（見る数 16、近い人 5）に近く、9 マスの外にも人がいる所
    public static (int Me, int[] Near, int[] Looked) Person(Point[] people)
    {
        for (int i = 0; ; i++)
        {
            var me = people[i];
            int cx = (int)(me.X / 50), cy = (int)(me.Y / 50);
            int[] looked = [.. Enumerable.Range(0, people.Length).Where(k => k != i && Math.Abs((int)(people[k].X / 50) - cx) <= 1 && Math.Abs((int)(people[k].Y / 50) - cy) <= 1)];
            int[] near = [.. looked.Where(k => Brute.Distance(people[k], me) <= 50)];
            if (looked.Length == 15 && near.Length == 5) return (i, near, looked);
        }
    }

    // 店 300 件の木で、近い店を 1 つ探すときに、開けたいちばん先の箱と、開けずに済んだ箱
    public static (Tree.Box Root, Point Me, int Nearest, HashSet<Tree.Box> Opened) Walk(Point[] shops)
    {
        var root = new Tree(shops).Outline(Town.Size);
        var me = new Point(4300, 5200);
        var opened = new HashSet<Tree.Box>(ReferenceEqualityComparer.Instance);
        (int Id, float D) best = (-1, float.MaxValue);
        Open(root);
        return (root, me, best.Id, opened);

        void Open(Tree.Box box)
        {
            opened.Add(box);
            if (box.Low == null || box.High == null) { foreach (int i in box.Ids) Look(i); return; }
            Look(box.OnLine);
            bool lineIsUpright = box.Low.Right < box.Right;
            float toLine = lineIsUpright ? me.X - box.Low.Right : me.Y - box.Low.Top;
            Open(toLine < 0 ? box.Low : box.High);
            if (toLine * toLine < best.D) Open(toLine < 0 ? box.High : box.Low);
        }
        void Look(int i)
        {
            float d = Brute.Distance2(shops[i], me.X, me.Y);
            if (d < best.D) best = (i, d);
        }
    }

    public static void Others()
    {
        var people = Maps.People(10_000);
        var (i, near, looked) = Person(people);
        Console.WriteLine($"1 人の例（1 万人、50 m のマス）: いる所 ({people[i].X:F1}, {people[i].Y:F1})、マス ({(int)(people[i].X / 50)}, {(int)(people[i].Y / 50)})。9 マスにいるほかの人 {looked.Length}、うち 50 m 以内 {near.Length}（{string.Join("、", near.Select(k => $"{Brute.Distance(people[k], people[i]):F1} m").Order())}）。見なかった人 {people.Length - 1 - looked.Length:N0}");

        var shops = Maps.ShopPlaces()[..300];
        var (root, me, nearest, opened) = Walk(shops);
        var tips = Tips(root).ToArray();
        Console.WriteLine($"木の例（店 300 件）: いる所 ({me.X}, {me.Y})、近い店 ({shops[nearest].X:F1}, {shops[nearest].Y:F1})、{Brute.Distance(shops[nearest], me):F1} m。いちばん先の箱 {tips.Length}、うち開けた箱 {tips.Count(opened.Contains)}、開けた箱の店 {tips.Where(opened.Contains).Sum(t => t.Ids.Length)}。途中で分けた線の上の店も、1 件ずつ比べる（{opened.Count(b => b.Low != null)} 件）");
    }

    public static IEnumerable<Tree.Box> Tips(Tree.Box box) => box.Low == null || box.High == null ? [box] : Tips(box.Low).Concat(Tips(box.High));
}
