// 6 方向（右、左、奥、手前、上、下）に動けるマス目。高さを 1 段にすれば、平らな地図になる。
class Grid
{
    public static readonly (int X, int Y, int Z)[] Ways =
        [(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)];
    public static bool Opposite(int a, int b) => (a ^ 1) == b;

    public readonly int SizeX, SizeY, SizeZ, Cell;
    public readonly bool[] Free;                // 中心の線を置けるか
    public readonly int[] Percent;              // その点へ 1 歩進むときの、費用の割合（ふつうは 100）
    public readonly bool[]? RoundFits;          // [点 * 36 + 入る向き * 6 + 出る向き] 丸く曲がっても、ぶつからないか
    public int Start, Goal;

    public Grid(int sizeX, int sizeY, int sizeZ, int cell, bool checkRound = false)
    {
        (SizeX, SizeY, SizeZ, Cell) = (sizeX, sizeY, sizeZ, cell);
        Free = new bool[sizeX * sizeY * sizeZ];
        Percent = new int[Free.Length];
        Array.Fill(Percent, 100);
        if (checkRound) RoundFits = new bool[Free.Length * 36];
    }

    public int Id(int x, int y, int z) => (z * SizeY + y) * SizeX + x;
    public (int X, int Y, int Z) At(int id) => (id % SizeX, id / SizeX % SizeY, id / SizeX / SizeY);

    // way の向きの隣。外に出るか、じゃまな物があるなら -1
    public int Next(int id, int way)
    {
        var (x, y, z) = At(id);
        x += Ways[way].X; y += Ways[way].Y; z += Ways[way].Z;
        if (x < 0 || y < 0 || z < 0 || x >= SizeX || y >= SizeY || z >= SizeZ) return -1;
        int to = Id(x, y, z);
        return Free[to] ? to : -1;
    }

    // 天井の地図を作る。margin だけ太らせた物と重なる点は、通れない。other は、先に通したほかのダクト
    public static Grid Of((int X, int Y, int Z) start, (int X, int Y, int Z) goal, int margin = Ceiling.Margin,
                          int cell = Ceiling.Cell, Box[]? things = null, IEnumerable<Box>? other = null, bool round = true)
    {
        Box[] all = [.. things ?? Ceiling.Things, .. other ?? []];
        var grid = new Grid(Ceiling.Width / cell + 1, Ceiling.Depth / cell + 1, (Ceiling.Height - Ceiling.LowestZ) / cell + 1, cell, round);
        bool Fits((int X, int Y, int Z) p) => Ceiling.Inside(p.X, p.Y, p.Z, margin) && !all.Any(b => b.Hits(p.X, p.Y, p.Z, margin));
        for (int id = 0; id < grid.Free.Length; id++) grid.Free[id] = Fits(grid.Cm(id));
        grid.Start = grid.IdOf(start);
        grid.Goal = grid.IdOf(goal);
        // 口からまっすぐ出る所だけは、壁や下の限りの近くでも通れる（壁の口からは右へ、吸い込み口からは上へ）
        for (int away = 0; away < Math.Max(1, margin); away += cell)
            grid.Free[grid.IdOf((start.X + away, start.Y, start.Z))] = grid.Free[grid.IdOf((goal.X, goal.Y, goal.Z + away))] = true;

        for (int id = 0; round && id < grid.Free.Length; id++)
            if (grid.Free[id])
                for (int turn = 0; turn < 36; turn++)
                    if (turn / 6 / 2 != turn % 6 / 2)
                        grid.RoundFits![id * 36 + turn] = Array.TrueForAll(Arcs[turn], o => Fits(Plus(grid.Cm(id), o)));
        return grid;
    }

    public int IdOf((int X, int Y, int Z) cm) => Id(cm.X / Cell, cm.Y / Cell, (cm.Z - Ceiling.LowestZ) / Cell);
    public (int X, int Y, int Z) Cm(int id)
    {
        var (x, y, z) = At(id);
        return (x * Cell, y * Cell, z * Cell + Ceiling.LowestZ);
    }

    static (int X, int Y, int Z) Plus((int X, int Y, int Z) a, (int X, int Y, int Z) b) => (a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    // 入る向き a から出る向き b へ、決めた半径で丸く曲がるときの、中心の線の上の点（角の点からのずれ）。[a * 6 + b]
    public static readonly (int X, int Y, int Z)[][] Arcs = [.. Enumerable.Range(0, 36).Select(turn => Arc(Ways[turn / 6], Ways[turn % 6]))];

    static (int X, int Y, int Z)[] Arc((int X, int Y, int Z) a, (int X, int Y, int Z) b)
    {
        const int r = Ceiling.BendRadius;
        return [.. Enumerable.Range(0, 13).Select(i =>
        {
            double t = Math.PI / 2 * i / 12, back = r * (1 - Math.Sin(t)), ahead = r * (1 - Math.Cos(t));
            int On(int from, int to) => (int)Math.Round(ahead * to - back * from);
            return (On(a.X, b.X), On(a.Y, b.Y), On(a.Z, b.Z));
        })];
    }
}
