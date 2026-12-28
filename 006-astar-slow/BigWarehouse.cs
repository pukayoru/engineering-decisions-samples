// 1 区画（24 m × 14 m）を、横に Across、縦に Up だけ並べた大きい倉庫を、マス目にしたもの。
// 区画の間に壁はない。外側の壁と棚から、台車の幅の半分以上離れたマスだけを通れる。
class BigWarehouse
{
    public readonly int Across, Up, CellCm, Columns, Rows;
    public readonly byte[] MsPerCm;     // 1 cm 進むのにかかるミリ秒。0 は、通れない
    readonly List<(int Left, int Bottom, int Right, int Top)> solid = [];

    // boxes は、あとから通路に置かれた荷物など
    public BigWarehouse(int across, int up, int cellCm = 20, params (int Left, int Bottom, int Right, int Top)[] boxes)
    {
        (Across, Up, CellCm) = (across, up, cellCm);
        (Columns, Rows) = (across * Warehouse.Width / cellCm, up * Warehouse.Height / cellCm);
        for (int j = 0; j < up; j++)
            for (int i = 0; i < across; i++)
                foreach (var s in Warehouse.Shelves)
                    solid.Add((s.Left + i * Warehouse.Width, s.Bottom + j * Warehouse.Height,
                               s.Right + i * Warehouse.Width, s.Top + j * Warehouse.Height));
        solid.AddRange(boxes);

        MsPerCm = new byte[Columns * Rows];
        for (int cell = 0; cell < MsPerCm.Length; cell++)
        {
            var (x, y) = Center(cell);
            if (Fits(x, y))
                MsPerCm[cell] = (byte)Warehouse.MillisecondsPerCm(x % Warehouse.Width, y % Warehouse.Height);
        }
    }

    bool Fits(int x, int y)
    {
        const int margin = Warehouse.CartWidth / 2;
        if (x < margin || y < margin || x > Across * Warehouse.Width - margin || y > Up * Warehouse.Height - margin) return false;
        foreach (var s in solid)
            if (x > s.Left - margin && x < s.Right + margin && y > s.Bottom - margin && y < s.Top + margin) return false;
        return true;
    }

    public (int X, int Y) Center(int cell) =>
        (cell % Columns * CellCm + CellCm / 2, cell / Columns * CellCm + CellCm / 2);

    // 区画 (i, j) の中の場所 (x, y) を、マスの番号にする
    public int Cell(int i, int j, (int X, int Y) at) =>
        (j * Warehouse.Height + at.Y) / CellCm * Columns + (i * Warehouse.Width + at.X) / CellCm;

    public Floor Floor => new(Columns, Rows, CellCm, MsPerCm);

    // 動画の行き先: 左下の区画の荷受け口から、右上の区画の出荷口まで
    public (int Start, int Goal) FarTrip => (Cell(0, 0, Warehouse.Receiving), Cell(Across - 1, Up - 1, Warehouse.Shipping));

    // 行けない行き先: 右上の区画の、棚 1 と棚 2 の間の細い通路。両方の口に荷物が置かれて、中に入れない
    public static (int, int, int, int)[] BoxesAtAisle(int i, int j)
    {
        int x = i * Warehouse.Width, y = j * Warehouse.Height;
        return [(x + 1120, y + 300, x + 1220, y + 340), (x + 1120, y + 560, x + 1220, y + 600)];
    }
    public int InsideAisle(int i, int j) => Cell(i, j, (1170, 450));

    // くじで選んだ、行ける行き先。出発点は荷受け口
    public int[] RandomGoals(int seed, int count)
    {
        var random = new Random(seed);
        var goals = new List<int>();
        while (goals.Count < count)
        {
            int cell = random.Next(MsPerCm.Length);
            if (MsPerCm[cell] > 0) goals.Add(cell);
        }
        return [.. goals];
    }
}

// 道を探す側が見る地図。マスごとの、1 cm にかかるミリ秒だけを持つ（0 は、通れない）
readonly record struct Floor(int Columns, int Rows, int CellCm, byte[] MsPerCm)
{
    public int Count => MsPerCm.Length;
    static readonly (int X, int Y)[] Ways = [(1, 0), (0, 1), (-1, 0), (0, -1)];

    // way は 0〜3（右、上、左、下）。地図の外と、通れないマスは -1
    public int Next(int cell, int way)
    {
        int x = cell % Columns + Ways[way].X, y = cell / Columns + Ways[way].Y;
        if (x < 0 || y < 0 || x >= Columns || y >= Rows) return -1;
        int next = y * Columns + x;
        return MsPerCm[next] == 0 ? -1 : next;
    }

    // 隣のマスへ進む時間（ミリ秒）。2 つのマスの平均
    public int Step(int a, int b) => CellCm * (MsPerCm[a] + MsPerCm[b]) / 2;

    // 残りの見積もり（ミリ秒）。縦と横の長さを、いちばん速く進める所（1 m に 0.5 秒）の時間に直す
    public int Rest(int cell, int goal) =>
        (Math.Abs(cell % Columns - goal % Columns) + Math.Abs(cell / Columns - goal / Columns)) * CellCm * 5;
}
