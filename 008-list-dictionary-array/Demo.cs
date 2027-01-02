using System.Text.Json;

static class Demo
{
    static readonly List<Shop> Shops = Town.Shops();

    // 1 回探すのに、何件見るか。口コミ 10 万件の番号で数える
    public static void Looks()
    {
        Review[] reviews = Extras.Reviews(Shops);
        var place = Shops.Select((s, i) => (s.Id, i)).ToDictionary(p => p.Id, p => p.i + 1);
        long[] list = [.. reviews.Select(r => (long)place[r.ShopId])];
        int[] ids = [.. Shops.Select(s => s.Id).Order()];
        long[] sorted = [.. reviews.Select(r => (long)Finders.FirstSteps(ids, r.ShopId).Count)];
        var (depth, slots) = ChainDepth(Shops.Select(s => s.Id));
        long[] dictionary = [.. reviews.Select(r => (long)depth[r.ShopId])];
        Console.WriteLine($"店 {Shops.Count:N0} 件、口コミ {reviews.Length:N0} 件。店の番号で 1 店を見つけるまでに見た店の数");
        Show("List を端から", list);
        Show("並べた配列", sorted);
        Show($"Dictionary（棚 {slots:N0} 個）", dictionary);
        Console.WriteLine($"  Dictionary で、1 件目で見つかった口コミ {100.0 * dictionary.Count(d => d == 1) / dictionary.Length:F1}%");

        static void Show(string name, long[] looks) =>
            Console.WriteLine($"  平均 {looks.Average(),10:N2}  最多 {looks.Max(),7:N0}  合計 {looks.Sum(),13:N0}  {name}");
    }

    // .NET の Dictionary と同じ決まり（店の番号を、棚の数で割った余り。同じ棚なら、あとから入れたものが前）で、何件目に見つかるかを数える
    static (Dictionary<int, int> Depth, int Slots) ChainDepth(IEnumerable<int> ids)
    {
        int[] all = [.. ids];
        int slots = new Dictionary<int, int>(all.Length).EnsureCapacity(0);
        var last = new int[slots];
        var depth = new Dictionary<int, int>();
        foreach (int id in all.Reverse()) depth[id] = ++last[id % slots];
        return (depth, slots);
    }

    // 予算をキーにすると、店が消える
    public static void Lost()
    {
        Console.WriteLine("■ ToDictionary(s => s.Budget)");
        try { Shops.ToDictionary(s => s.Budget); Console.WriteLine("  止まらなかった"); }
        catch (ArgumentException e) { Console.WriteLine($"  {e.GetType().Name}: {e.Message}"); }
        var seen = new HashSet<int>();
        int stop = Shops.FindIndex(s => !seen.Add(s.Budget));
        Console.WriteLine($"  止まったのは {stop + 1} 件目の {Shops[stop].Name}。同じ {Shops[stop].Budget:N0} 円は {Shops.FindIndex(s => s.Budget == Shops[stop].Budget) + 1} 件目の {Shops.Find(s => s.Budget == Shops[stop].Budget)!.Name}");

        var byBudget = new Dictionary<int, Shop>();
        foreach (Shop s in Shops) byBudget[s.Budget] = s;
        Console.WriteLine("■ byBudget[s.Budget] = s");
        Console.WriteLine($"  例外は出ない。残った店 {byBudget.Count:N0} 件 / {Shops.Count:N0} 件（消えた {Shops.Count - byBudget.Count:N0} 件、{100.0 * (Shops.Count - byBudget.Count) / Shops.Count:F1}%）");
        Console.WriteLine($"  800〜1,000 円の店: 残った {byBudget.Values.Count(s => s.Budget is >= 800 and <= 1000)} 件 / 本当は {Finders.CountByList(Shops, 800, 1000):N0} 件");
        Console.WriteLine($"  800 円で取り出すと {byBudget[800].Name}（1 件）/ 本当は {Shops.Count(s => s.Budget == 800):N0} 件。さくら珈琲（800 円）は {(byBudget.Values.Any(s => s.Name == "さくら珈琲") ? "残っている" : "消えた")}");
        Console.WriteLine($"  はじめの 6 件のうち、残った店: {Shops.Take(6).Count(s => byBudget.ContainsValue(s))} 件");

        var groups = Shops.GroupBy(s => s.Budget).ToDictionary(g => g.Key, g => g.ToList());
        int kept = groups.Values.Sum(g => g.Count), byTens = Enumerable.Range(80, 21).Sum(t => groups.GetValueOrDefault(t * 10)?.Count ?? 0);
        Console.WriteLine("■ 予算ごとに、店の一覧を持つ（Dictionary<int, List<Shop>>）");
        Console.WriteLine($"  残った店 {kept:N0} 件、キー {groups.Count} 個。800〜1,000 円は、10 円きざみで 21 回取り出して {byTens:N0} 件。1 円きざみなら 201 回");
        Console.WriteLine($"  LINQ の ToLookup でも同じ。800 円は {Shops.ToLookup(s => s.Budget)[800].Count():N0} 件");

        var plain = new SortedSet<int>(Shops.Select(s => s.Budget));
        var pairs = new SortedSet<(int Budget, int Id)>(Shops.Select(s => (s.Budget, s.Id)));
        Console.WriteLine("■ SortedSet");
        Console.WriteLine($"  予算だけを入れる {plain.Count:N0} 件（ここでも消える）。(予算, 番号) の組を入れる {pairs.Count:N0} 件、800〜1,000 円は {pairs.GetViewBetween((800, 0), (1000, int.MaxValue)).Count:N0} 件");
    }

    // 集計のボタンを押したときの結果。口コミを店に割り当てて、数と平均点を出す。予算の近い店の数も、ここで計算しておく
    public static void Total()
    {
        Review[] reviews = Extras.Reviews(Shops);
        List<ShopTotal> totals = Extras.Totals(Shops);
        int missing = Finders.TallyByDictionary(totals, reviews);
        int[] budgets = [.. Shops.Select(s => s.Budget).Order()];
        Console.WriteLine($"口コミ {reviews.Length:N0} 件を、店 {totals.Count:N0} 件に割り当てた。集計した口コミ {totals.Sum(t => t.Count):N0} 件、店が見つからなかった口コミ {missing} 件、口コミのない店 {totals.Count(t => t.Count == 0):N0} 件");
        foreach (ShopTotal t in totals.Take(6))
            Console.WriteLine($"  {t.Shop.Name}（{t.Shop.Budget:N0} 円）  口コミ {t.Count} 件  平均 {(t.Count == 0 ? "なし" : t.Average.ToString("F1"))}  予算の差が 100 円以内の店 {Finders.CountBetween(budgets, t.Shop.Budget - 100, t.Shop.Budget + 100) - 1:N0} 件");
        ShopTotal most = totals.MaxBy(t => t.Count)!;
        Console.WriteLine($"  口コミがいちばん多い店: {most.Shop.Name}  {most.Count} 件  平均 {most.Average:F1}");
    }

    // 並べた配列で、幅と、いちばん近い値
    public static void Range()
    {
        Shop[] byBudget = [.. Shops.OrderBy(s => s.Budget)];
        int[] budgets = [.. byBudget.Select(s => s.Budget)];
        int from = Finders.First(budgets, 800), to = Finders.First(budgets, 1001);
        Console.WriteLine($"800〜1,000 円: {from:N0} 番目から {to - 1:N0} 番目まで、{to - from:N0} 件（0 番目から数える）。端から数えると {Finders.CountByList(Shops, 800, 1000):N0} 件");
        Console.WriteLine($"  境目の値: {budgets[from - 1]} | {budgets[from]} … {budgets[to - 1]} | {budgets[to]}");
        foreach (int x in new[] { 800, 1001 })
        {
            List<int> steps = Finders.FirstSteps(budgets, x);
            Console.WriteLine($"  {x:N0} 円以上のはじめ: {steps.Count} 回見た。残りの件数と、まん中の値");
            int low = 0, high = budgets.Length;
            var line = new List<string>();
            foreach (int mid in steps)
            {
                line.Add($"{high - low:N0}件:{budgets[mid]:N0}円");
                if (budgets[mid] < x) low = mid + 1; else high = mid;
            }
            Console.WriteLine("    " + string.Join(" → ", line));
        }
        foreach (int x in new[] { 805, 9985, 20_000 })
            Console.WriteLine($"  {x:N0} 円にいちばん近い予算: {budgets[Finders.Nearest(budgets, x)]:N0} 円");
        foreach (Shop s in Shops.Take(6))
            Console.WriteLine($"  {s.Name}（{s.Budget:N0} 円）と、予算の差が 100 円以内の店: {Finders.CountBetween(budgets, s.Budget - 100, s.Budget + 100) - 1:N0} 件");
    }

    // Array.BinarySearch は、同じ値が並ぶと、どれを返すか決まっていない
    public static void Duplicates()
    {
        int[] budgets = [.. Shops.Select(s => s.Budget).Order()];
        foreach (int x in new[] { 650, 800, 1000 })
        {
            int first = Finders.First(budgets, x), end = Finders.First(budgets, x + 1), found = Array.BinarySearch(budgets, x);
            Console.WriteLine($"{x:N0} 円: 並んでいるのは {first:N0}〜{end - 1:N0} 番目の {end - first} 件。Array.BinarySearch が返したのは {found:N0} 番目（はじめから {found - first} 件ずれた）");
        }
        int[] kinds = [.. budgets.Distinct()];
        int same = kinds.Count(x => budgets.Count(b => b == x) > 1), notFirst = kinds.Count(x => Array.BinarySearch(budgets, x) != Finders.First(budgets, x));
        Console.WriteLine($"予算の種類 {kinds.Length} 個のうち、店が 2 件以上あるもの {same} 個。はじめの 1 件でない所を返したもの {notFirst} 個");
        int wrong = Array.BinarySearch(budgets, 1000) - Array.BinarySearch(budgets, 800) + 1;
        Console.WriteLine($"800〜1,000 円を、返った 2 か所の間で数えると {wrong:N0} 件。本当は {Finders.CountBetween(budgets, 800, 1000):N0} 件");
        int none = Array.BinarySearch(budgets, 805);
        Console.WriteLine($"805 円（ない値）: {none:N0} が返る。~ を付けると {~none:N0}。First(805) は {Finders.First(budgets, 805):N0}");
        Console.WriteLine($"20,000 円（どれよりも大きい値）: ~ を付けると {~Array.BinarySearch(budgets, 20_000):N0}。配列の長さ {budgets.Length:N0} と同じで、そこに店はない");
    }

    // 作ったあとで変えると、見つからなくなる
    public static void Stale()
    {
        int[] budgets = [.. Shops.Select(s => s.Budget).Order()];
        int low = 3000, high = 4000, before = Finders.CountBetween(budgets, low, high), mid = budgets.Length / 2, old = budgets[mid];
        budgets[mid] = 9990;
        Console.WriteLine($"並べた配列: {low:N0}〜{high:N0} 円は {before:N0} 件。まん中の 1 件（{old:N0} 円）を、並べ直さずに 9,990 円に変えると {Finders.CountBetween(budgets, low, high):N0} 件");

        var spot = new Spot { X = 3, Y = 5 };
        var names = new Dictionary<Spot, string> { [spot] = "さくら珈琲" };
        bool first = names.ContainsKey(spot);
        spot.X = 4;
        Console.WriteLine($"Dictionary: 入れた直後 {first}。キーの中身を変えたあと {names.ContainsKey(spot)}。中の件数は {names.Count}");
        var codes = new Dictionary<string, int> { ["ab-100"] = 1 };
        Console.WriteLine($"文字のキー: ab-100 を入れて、ab-100 は {codes.ContainsKey("ab-100")}、AB-100 は {codes.ContainsKey("AB-100")}、終わりに空白があると {codes.ContainsKey("ab-100 ")}");
        Console.WriteLine($"=> で書いた Dictionary: 2 回呼ぶと、同じものか {ReferenceEquals(Rebuilt, Rebuilt)}");
    }

    record Spot { public int X { get; set; } public int Y { get; set; } }

    static Dictionary<int, Shop> Rebuilt => Shops.Take(10).ToDictionary(s => s.Id);

    // 作るのに要るメモリー
    public static void Memory()
    {
        Console.WriteLine($"店 {Shops.Count:N0} 件。店の中身（名前や説明）は入れない、入れ物だけの大きさ");
        Report("List（店を指すだけの写し）", () => new List<Shop>(Shops));
        Report("Dictionary（店の番号 → 店）", () => Shops.ToDictionary(s => s.Id));
        Report("HashSet（店の番号だけ）", () => { var set = new HashSet<int>(Shops.Count); foreach (Shop s in Shops) set.Add(s.Id); return set; });
        Report("SortedSet（予算と番号の組）", () => new SortedSet<(int, int)>(Shops.Select(s => (s.Budget, s.Id))));
        int[] budgets = [.. Shops.Select(s => s.Budget)];
        Report("並べた配列（店と予算の 2 本）", () => (Shops.ToArray(), (int[])budgets.Clone()));
        GC.KeepAlive(budgets);      // 測っている途中で片づけられると、その分だけ小さく出る

        static void Report(string name, Func<object> make)
        {
            long before = GC.GetTotalMemory(true);
            object made = make();
            long after = GC.GetTotalMemory(true);
            GC.KeepAlive(made);
            Console.WriteLine($"  {(after - before) / 1e6,6:F1} MB  {name}");
        }
    }

    // 動画の絵に使うデータ
    public static void Pictures()
    {
        Shop[] few = [.. Shops.Take(12)];
        int slots = new Dictionary<int, Shop>(few.Length).EnsureCapacity(0);     // 12 件のときの、本物の Dictionary の棚の数
        Shop[] sorted = [.. few.OrderBy(s => s.Budget)];
        int[] budgets = [.. sorted.Select(s => s.Budget)], all = [.. Shops.Select(s => s.Budget).Order()];
        var data = new
        {
            はじめの12店 = few.Select(s => $"{s.Id} {s.Name} {s.Budget} 円"),
            棚の数 = slots,
            棚 = few.Select(s => $"{s.Id} % {slots} = {s.Id % slots}  {s.Name}"),
            予算の順 = sorted.Select(s => $"{s.Budget} 円 {s.Name}"),
            見た場所_800以上 = Finders.FirstSteps(budgets, 800),
            見た場所_1001以上 = Finders.FirstSteps(budgets, 1001),
            はじめ_800 = Finders.First(budgets, 800),
            はじめ_1001 = Finders.First(budgets, 1001),
            予算500円ごとの件数 = Enumerable.Range(0, 20).Select(i => Finders.CountBetween(all, i * 500, i * 500 + 499))
        };
        Console.WriteLine(JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
    }
}
