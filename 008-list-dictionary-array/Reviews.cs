// 口コミ、お気に入り、ジャンル。どれも架空で、くじの種を固定している
public record Review(int ShopId, int Stars);

public record Genre(int Id, string Name);

// 店ごとの、口コミの集計
public class ShopTotal(Shop shop)
{
    public int Id { get; } = shop.Id;
    public Shop Shop { get; } = shop;
    public int Count { get; private set; }
    public int Stars { get; private set; }
    public double Average => Count == 0 ? 0 : (double)Stars / Count;

    public void Add(int stars) { Count++; Stars += stars; }
    public void Clear() { Count = 0; Stars = 0; }
}

public static class Extras
{
    // 口コミ。どの店への口コミかと、点数（1〜5）は、くじで決める
    public static Review[] Reviews(List<Shop> shops, int count = 100_000)
    {
        var random = new Random(8);
        return [.. Enumerable.Range(0, count).Select(_ => new Review(shops[random.Next(shops.Count)].Id, 1 + random.Next(5)))];
    }

    public static List<ShopTotal> Totals(List<Shop> shops) => [.. shops.Select(s => new ShopTotal(s))];

    // お気に入りに入れた店の番号。重なりはない
    public static List<int> Favorites(List<Shop> shops, int count)
    {
        int[] ids = [.. shops.Select(s => s.Id)];
        new Random(9).Shuffle(ids);
        return [.. ids.Take(count)];
    }

    public static readonly List<Genre> Genres =
    [
        .. new[] { "珈琲", "喫茶", "食堂", "パン", "ケーキ", "和菓子", "カレー", "そば", "うどん", "すし",
                   "ラーメン", "定食", "洋食", "中華", "焼き鳥", "お好み焼き", "ピザ", "サンド", "ジュース", "アイス" }
           .Select((name, i) => new Genre(i * 7 + 3, name))
    ];
}
