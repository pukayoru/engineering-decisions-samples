// 倉庫の天井の下。単位は cm。x は右へ、y は奥へ、z は上へ増える。
// ダクトは、中心の線だけを考える。太さとすき間は、じゃまな物のほうを太らせて入れる。
readonly record struct Box(string Name, int X1, int Y1, int Z1, int X2, int Y2, int Z2)
{
    // 中心が (x, y, z) のダクトが、margin のすき間を残せないほど近いか
    public bool Hits(int x, int y, int z, int margin) =>
        x > X1 - margin && x < X2 + margin && y > Y1 - margin && y < Y2 + margin && z > Z1 - margin && z < Z2 + margin;
}

static class Ceiling
{
    public const int Width = 2400, Depth = 1400, Height = 600;  // 24 m × 14 m、天井の高さ 6 m
    public const int LowestZ = 300;             // 棚と人がいるので、3 m より下には出さない
    public const int Diameter = 40, Gap = 10;   // ダクトの太さと、まわりに残すすき間
    public const int Margin = Diameter / 2 + Gap;               // じゃまな物を太らせる分
    public const int Cell = Diameter + Gap;     // マスの大きさ。隣のマスに別のダクトを通しても、すき間が残る
    public const int BendRadius = Diameter * 3 / 2;             // 曲がりの半径（中心の線で）

    public static readonly Box[] Things =
    [
        new("梁 1", 780, 0, 510, 820, 1400, 600), new("梁 2", 1580, 0, 510, 1620, 1400, 600),
        new("空調機", 1900, 200, 350, 2300, 700, 600),
        new("消火の管", 0, 1090, 440, 2400, 1110, 460),
    ];

    // 壁の口（換気扇がある）から、作業台の上の吸い込み口まで。口の所だけは、壁や下の限りに触れてよい
    public static readonly (int X, int Y, int Z) Fan = (0, 450, 550), Hood = (2100, 1100, 300);
    // 2 本目のダクト。3 本目は、1 本目の通り方しだいで、通せなくなる例
    public static readonly (int X, int Y, int Z) Fan2 = (0, 1150, 400), Hood2 = (1600, 800, 300);
    public static readonly (int X, int Y, int Z) Fan3 = (0, 1250, 550), Hood3 = (750, 850, 300);

    public static bool Inside(int x, int y, int z, int margin) =>
        x >= margin && y >= margin && z >= LowestZ + margin &&
        x <= Width - margin && y <= Depth - margin && z <= Height - margin;
}
