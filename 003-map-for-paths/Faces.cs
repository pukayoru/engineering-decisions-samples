// 4. 面。台車の中心を置ける床を、長方形に分ける。隣り合う長方形は、共通の辺（入口）でつながる。
//    ナビゲーションメッシュの考え方を、棚が長方形のこの倉庫だけで動くように、簡単にしたもの
class Faces
{
    public readonly List<Box> Boxes = [];
    public readonly List<Door> Doors = [];
    public readonly record struct Door(int A, int B, double Y, double Left, double Right)
    {
        public Spot Middle => new((Left + Right) / 2, Y);
    }

    public Faces(double margin)
    {
        Box[] blocked = [.. Warehouse.Blocked.Select(b => b.Grow(margin))];
        double left = margin, right = Warehouse.Width - margin, bottom = margin, top = Warehouse.Height - margin;
        double[] ys = [.. blocked.SelectMany(b => new[] { b.Bottom, b.Top }).Where(y => y > bottom && y < top)
            .Append(bottom).Append(top).Distinct().Order()];
        var below = new List<int>();
        for (int i = 1; i < ys.Length; i++)                     // 横に切った帯ごとに、棚のない所を長方形にする
        {
            var band = new List<int>();
            double x = left;
            foreach (Box b in blocked.Where(b => b.Bottom < ys[i] && b.Top > ys[i - 1]).OrderBy(b => b.Left))
            {
                if (b.Left > x) band.Add(AddBox(new(x, ys[i - 1], b.Left, ys[i])));
                x = Math.Max(x, b.Right);
            }
            if (x < right) band.Add(AddBox(new(x, ys[i - 1], right, ys[i])));
            foreach (int a in below)
                foreach (int b in band)
                {
                    double l = Math.Max(Boxes[a].Left, Boxes[b].Left), r = Math.Min(Boxes[a].Right, Boxes[b].Right);
                    if (l < r) Doors.Add(new(a, b, ys[i - 1], l, r));
                }
            below = band;
        }
        int AddBox(Box b) { Boxes.Add(b); return Boxes.Count - 1; }
    }

    public int FaceOf(Spot p) => Boxes.FindIndex(b => p.X >= b.Left && p.X <= b.Right && p.Y >= b.Bottom && p.Y <= b.Top);

    // 入口のまん中どうしの長さで、通る入口の順を選ぶ。点は、入口のまん中と、出発点（0 番）と、行き先（1 番）
    public Map DoorMap(Spot start, Spot goal)
    {
        var map = new Map();
        map.Add(start);
        map.Add(goal);
        foreach (Door d in Doors) map.Add(d.Middle);
        for (int f = 0; f < Boxes.Count; f++)
        {
            var on = Enumerable.Range(0, Doors.Count).Where(d => Doors[d].A == f || Doors[d].B == f).Select(d => d + 2).ToList();
            if (FaceOf(start) == f) on.Add(0);
            if (FaceOf(goal) == f) on.Add(1);
            for (int i = 0; i < on.Count; i++)
                for (int j = i + 1; j < on.Count; j++) map.Link(on[i], on[j], map.Points[on[i]].To(map.Points[on[j]]));
        }
        return map;
    }

    // 選んだ入口の順の中で、ひもをぴんと張る。曲がるのは入口の端だけなので、端と端を順に試す
    public List<Spot> Pull(Spot start, Spot goal, IReadOnlyList<Door> doors)
    {
        var points = new List<(Spot At, int Door)> { (start, -1) };
        for (int d = 0; d < doors.Count; d++)
        {
            points.Add((new(doors[d].Left, doors[d].Y), d));
            points.Add((new(doors[d].Right, doors[d].Y), d));
        }
        points.Add((goal, doors.Count));
        var length = new double[points.Count];
        var from = new int[points.Count];
        for (int j = 1; j < points.Count; j++)
        {
            length[j] = double.PositiveInfinity;
            for (int i = 0; i < j; i++)
            {
                double total = length[i] + points[i].At.To(points[j].At);
                if (total < length[j] && Passes(points[i], points[j])) (length[j], from[j]) = (total, i);
            }
        }
        var path = new List<Spot> { goal };
        for (int at = points.Count - 1; at > 0; at = from[at]) path.Add(points[from[at]].At);
        path.Reverse();
        return path;

        // a から b への直線が、間の入口を全部通るか
        bool Passes((Spot At, int Door) a, (Spot At, int Door) b)
        {
            for (int d = a.Door + 1; d < b.Door; d++)
            {
                double rise = b.At.Y - a.At.Y;
                if (Math.Abs(rise) < 1e-9) return false;
                double t = (doors[d].Y - a.At.Y) / rise, x = a.At.X + (b.At.X - a.At.X) * t;
                if (t < -1e-9 || t > 1 + 1e-9 || x < doors[d].Left - 1e-9 || x > doors[d].Right + 1e-9) return false;
            }
            return true;
        }
    }

    // 入口のまん中で選んで（Chosen）、ひもを張った道（Path）
    public (double Chosen, List<Spot> Path, int[] Doors) Find(Spot start, Spot goal)
    {
        var (cost, path, _) = Search.Run(DoorMap(start, goal), 0, 1);
        int[] order = [.. path.Skip(1).SkipLast(1).Select(i => i - 2)];
        return (cost, Pull(start, goal, [.. order.Select(i => Doors[i])]), order);
    }

    // 確かめ用。同じ面を 2 度通らない入口の順を全部試して、ひもを張った長さの、いちばん短いもの
    public double TryAll(Spot start, Spot goal)
    {
        double best = double.PositiveInfinity;
        int end = FaceOf(goal);
        var used = new bool[Boxes.Count];
        var order = new List<Door>();
        Go(FaceOf(start));
        return best;

        void Go(int face)
        {
            if (face == end) { best = Math.Min(best, Maps.Length(Pull(start, goal, order))); return; }
            used[face] = true;
            foreach (Door d in Doors.Where(d => d.A == face || d.B == face))
            {
                int to = d.A == face ? d.B : d.A;
                if (used[to]) continue;
                order.Add(d);
                Go(to);
                order.RemoveAt(order.Count - 1);
            }
            used[face] = false;
        }
    }
}
