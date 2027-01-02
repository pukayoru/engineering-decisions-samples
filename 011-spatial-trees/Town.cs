// お店さがしの地図アプリの、架空の町と店。くじの種を固定しているので、いつ動かしても同じ一覧になる
public record Shop(int Id, string Name, string Text, int Budget, float X, float Y);

public readonly record struct Point(float X, float Y);

public static class Town
{
    public const float Size = 10_000;      // 町は 10 km 四方。単位は m
    public const int ShopCount = 100_000;
    const int Stations = 40;               // 駅の数
    const double Spread = 150;             // 駅のまわりの、集まりの広がり（m）
    const double NearStation = 0.8;        // 駅のまわりに集まる割合

    static readonly string[] First =
        ["さくら", "あおぞら", "ひだまり", "こもれび", "みなと", "三日月", "森の", "丘の上", "坂の下", "角の", "となりの", "しろくま", "すずめ", "こぐま", "みずいろ", "夕やけ"];
    static readonly string[] Kind =
        ["珈琲", "コーヒー", "カフェ", "喫茶", "茶房", "食堂", "ベーカリー", "ブックカフェ"];
    static readonly string[] About =
    [
        "窓が大きくて明るい店です。", "席の間が広く、ゆっくり過ごせます。", "朝は七時から開いています。", "焼きたてのパンが並びます。",
        "落ち着いて読書ができます。", "犬と一緒に入れます。", "友達とにぎやかに話せます。", "手作りのケーキが人気です。", "駅から歩いて三分です。",
        "大きな音で音楽が流れています。", "カレーと定食があります。", "持ち帰りもできます。", "一人の席が多く、静かです。", "夜は十時まで開いています。"
    ];

    // 動画の検索の例に出す店。一覧のはじめの 6 件
    static readonly (string Name, int Budget, string Text)[] Fixed =
    [
        ("さくら珈琲", 800, "窓が大きくて明るい店です。手作りのケーキが人気です。"),
        ("サクラコーヒー", 650, "朝は七時から開いています。持ち帰りもできます。"),
        ("東京都庁前カフェ", 1000, "駅から歩いて三分です。友達とにぎやかに話せます。"),
        ("京都の茶房", 900, "抹茶と和菓子があります。席の間が広く、ゆっくり過ごせます。"),
        ("こもれび文庫", 700, "落ち着いて読書ができます。一人の席が多く、静かです。"),
        ("みなと食堂", 950, "カレーと定食があります。大きな音で音楽が流れています。")
    ];

    public static List<Shop> Shops(int count = ShopCount)
    {
        var random = new Random(1);
        var places = Points(count, clustered: true, seed: 2);
        var ids = Enumerable.Range(0, count).Select(i => 1_000_000 + i * 7 + random.Next(7)).ToArray();
        random.Shuffle(ids);

        var shops = new List<Shop>(count);
        for (int i = 0; i < count; i++)
        {
            string name = i < Fixed.Length ? Fixed[i].Name : First[random.Next(First.Length)] + Kind[random.Next(Kind.Length)] + (i + 1);
            string text = i < Fixed.Length ? Fixed[i].Text : string.Concat(About.OrderBy(_ => random.Next()).Take(4));
            // 予算は 10 円きざみで 300〜9,990 円。安い店のほうが多い
            int budget = i < Fixed.Length ? Fixed[i].Budget : 300 + 10 * (int)(Math.Pow(random.NextDouble(), 3) * 970);
            shops.Add(new Shop(ids[i], name, text, budget, places[i].X, places[i].Y));
        }
        return shops;
    }

    // 点の置き方。clustered なら 8 割が駅のまわり、残りは町全体。駅の場所は、どの種でも同じ
    public static Point[] Points(int count, bool clustered, int seed)
    {
        var station = new Random(40);
        var stations = Enumerable.Range(0, Stations).Select(_ => (X: station.NextDouble() * Size, Y: station.NextDouble() * Size)).ToArray();
        var random = new Random(seed);
        var points = new Point[count];
        for (int i = 0; i < count; i++)
        {
            float x, y;
            do
            {
                bool near = clustered && random.NextDouble() < NearStation;
                var s = stations[random.Next(Stations)];
                x = (float)(near ? s.X + Bell(random) * Spread : random.NextDouble() * Size);
                y = (float)(near ? s.Y + Bell(random) * Spread : random.NextDouble() * Size);
            } while (x < 0 || y < 0 || x >= Size || y >= Size);
            points[i] = new Point(x, y);
        }
        return points;
    }

    // 平均 0、広がり 1 の、つりがね形のくじ
    static double Bell(Random random) =>
        Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());
}
