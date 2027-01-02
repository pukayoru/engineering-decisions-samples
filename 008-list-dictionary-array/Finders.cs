// 探し方。動画の画面に出すのは、First と CountBetween と、Tally の中心の行
public static class Finders
{
    // 小さい順に並べた配列で、x 以上の値が、はじめて出る所。どれも x より小さければ、配列の長さが返る
    public static int First(int[] sorted, int x)
    {
        int low = 0, high = sorted.Length;       // 答えは、low から high のどこか
        while (low < high)
        {
            int mid = low + (high - low) / 2;    // まん中を見る
            if (sorted[mid] < x) low = mid + 1;  // まん中と、その前は、全部 x より小さい。捨てる
            else high = mid;                     // まん中より後ろに、「はじめて」はない。捨てる
        }
        return low;
    }

    // 同じことを、あとから足せる List でする
    public static int First(List<int> sorted, int x)
    {
        int low = 0, high = sorted.Count;
        while (low < high)
        {
            int mid = low + (high - low) / 2;
            if (sorted[mid] < x) low = mid + 1;
            else high = mid;
        }
        return low;
    }

    // low 円から high 円までの件数。始まりと、終わりの次の、2 か所を探す。予算は整数なので、終わりは high + 1 から
    public static int CountBetween(int[] sorted, int low, int high) => First(sorted, high + 1) - First(sorted, low);

    // いちばん近い値の場所。x 以上のはじめの所と、その 1 つ前だけを比べる。配列が空なら、答えがないので -1
    public static int Nearest(int[] sorted, int x)
    {
        if (sorted.Length == 0) return -1;
        int at = First(sorted, x);
        if (at == 0) return 0;                       // 前がない
        if (at == sorted.Length) return at - 1;      // 後ろがない
        if (x - sorted[at - 1] <= sorted[at] - x) return at - 1;
        return at;
    }

    // First と同じことをして、見た場所を順に返す
    public static List<int> FirstSteps(int[] sorted, int x)
    {
        var seen = new List<int>();
        int low = 0, high = sorted.Length;
        while (low < high)
        {
            int mid = low + (high - low) / 2;
            seen.Add(mid);
            if (sorted[mid] < x) low = mid + 1;
            else high = mid;
        }
        return seen;
    }

    // 口コミを、店ごとに集計する。集計の一覧（List）を、口コミ 1 件ごとに端から見る。返すのは、店が見つからなかった口コミの数
    public static int TallyByList(List<ShopTotal> totals, Review[] reviews)
    {
        int missing = 0;
        foreach (Review r in reviews)
        {
            ShopTotal? total = totals.Find(t => t.Id == r.ShopId);
            if (total is null) missing++;
            else total.Add(r.Stars);
        }
        return missing;
    }

    // 同じことを、はじめに 1 回だけ、店の番号から取り出せる Dictionary を作ってする
    public static int TallyByDictionary(List<ShopTotal> totals, Review[] reviews)
    {
        var byId = totals.ToDictionary(t => t.Id);
        int missing = 0;
        foreach (Review r in reviews)
        {
            if (byId.TryGetValue(r.ShopId, out ShopTotal? total)) total.Add(r.Stars);
            else missing++;
        }
        return missing;
    }

    // 同じことを、店の番号の小さい順に並べた配列でする
    public static int TallyBySorted(List<ShopTotal> totals, Review[] reviews)
    {
        ShopTotal[] byId = [.. totals.OrderBy(t => t.Id)];
        int[] ids = [.. byId.Select(t => t.Id)];
        int missing = 0;
        foreach (Review r in reviews)
        {
            int at = First(ids, r.ShopId);
            if (at < ids.Length && ids[at] == r.ShopId) byId[at].Add(r.Stars);
            else missing++;
        }
        return missing;
    }

    public static int CountByList(List<Shop> shops, int low, int high)
    {
        int count = 0;
        foreach (Shop s in shops) if (s.Budget >= low && s.Budget <= high) count++;
        return count;
    }

    public static int CountByDictionary(Dictionary<int, Shop> byId, int low, int high)
    {
        int count = 0;
        foreach (Shop s in byId.Values) if (s.Budget >= low && s.Budget <= high) count++;
        return count;
    }
}
