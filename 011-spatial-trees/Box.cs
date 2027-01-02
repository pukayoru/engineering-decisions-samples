// 探す場所。高さ（Z）は、八分木の例でだけ使う。単位は m
public readonly record struct Spot(float X, float Y, float Z = 0);

// 縦横（と高さ）にまっすぐな箱。店は大きさ 0 の箱、建物は大きさのある箱として、同じ形で入れる
public readonly record struct Box(float X0, float Y0, float X1, float Y1, float Z0 = 0, float Z1 = 0)
{
    public static Box At(float x, float y, float z = 0) => new(x, y, x, y, z, z);

    public float MidX => (X0 + X1) / 2;
    public float MidY => (Y0 + Y1) / 2;
    public float MidZ => (Z0 + Z1) / 2;
    public float Longest => MathF.Max(MathF.Max(X1 - X0, Y1 - Y0), Z1 - Z0);

    // 探す場所から、箱のいちばん近い所までの直線の距離（の 2 乗）。箱の中なら 0
    public float From(Spot here)
    {
        float x = MathF.Max(0, MathF.Max(X0 - here.X, here.X - X1));
        float y = MathF.Max(0, MathF.Max(Y0 - here.Y, here.Y - Y1));
        float z = MathF.Max(0, MathF.Max(Z0 - here.Z, here.Z - Z1));
        return x * x + y * y + z * z;
    }

    public bool Holds(Box b) => b.X0 >= X0 && b.X1 <= X1 && b.Y0 >= Y0 && b.Y1 <= Y1 && b.Z0 >= Z0 && b.Z1 <= Z1;
    public bool Touches(Box b) => b.X1 >= X0 && b.X0 <= X1 && b.Y1 >= Y0 && b.Y0 <= Y1 && b.Z1 >= Z0 && b.Z0 <= Z1;

    // 縦横のまん中で 4 つに分ける（四分木）
    public Box[] Quarters() =>
    [
        this with { X1 = MidX, Y1 = MidY }, this with { X0 = MidX, Y1 = MidY },
        this with { X1 = MidX, Y0 = MidY }, this with { X0 = MidX, Y0 = MidY },
    ];

    // 高さのまん中でも分けて、8 つにする（八分木）
    public Box[] Eighths() => [.. (this with { Z1 = MidZ }).Quarters(), .. (this with { Z0 = MidZ }).Quarters()];

    // ものを全部囲む、いちばん小さい箱
    public static Box Around(IEnumerable<Box> things) => things.Aggregate((a, b) => new(
        MathF.Min(a.X0, b.X0), MathF.Min(a.Y0, b.Y0), MathF.Max(a.X1, b.X1), MathF.Max(a.Y1, b.Y1),
        MathF.Min(a.Z0, b.Z0), MathF.Max(a.Z1, b.Z1)));

    // 四方に余白を付ける
    public Box Wider(float margin) => new(X0 - margin, Y0 - margin, X1 + margin, Y1 + margin, Z0, Z1);
}
