using System.Diagnostics;

static class Measure
{
    static readonly List<Shop> Shops = Town.Shops();
    static long sink;     // 答えを使わないと、計算ごと消されることがあるので、ここに足す

    // 端から全部見た答えと、突き合わせる
    public static void Check()
    {
        int wrong = 0, asked = 0;
        void Same(bool ok) { asked++; if (!ok) wrong++; }

        // ない店の番号。いちばん小さい番号より前、いちばん大きい番号より後、番号と番号の間
        var real = Shops.Select(s => s.Id).ToHashSet();
        int gap = Enumerable.Range(1_300_000, 100).First(id => !real.Contains(id));
        Review[] reviews = Extras.Reviews(Shops, 2_000), none = [new(1, 1), new(999_999, 1), new(int.MaxValue, 1), new(gap, 1)];
        Review[] all = [.. reviews, .. none];
        List<ShopTotal>[] totals = [Extras.Totals(Shops), Extras.Totals(Shops), Extras.Totals(Shops)];
        int[] missing = [Finders.TallyByList(totals[0], all), Finders.TallyByDictionary(totals[1], all), Finders.TallyBySorted(totals[2], all)];
        foreach (int way in new[] { 1, 2 })
        {
            Same(missing[way] == missing[0] && missing[0] == none.Length);
            for (int i = 0; i < Shops.Count; i++) Same((totals[way][i].Count, totals[way][i].Stars) == (totals[0][i].Count, totals[0][i].Stars));
        }
        Console.WriteLine($"口コミ {all.Length:N0} 件の集計（うち {none.Length} 件は、ない店）を 3 つの方法で: {asked:N0} 回比べた。食い違い {wrong}");

        // くじで作った小さい配列。空、全部同じ値、同じ値が多いもの、ばらばらのもの
        var random = new Random(3);
        asked = 0;
        for (int trial = 0; trial < 3_000; trial++)
        {
            int[] values = [.. Enumerable.Range(0, random.Next(0, 40)).Select(_ => random.Next(random.Next(1, 60))).Order()];
            for (int x = -2; x <= 62; x++)
            {
                int first = 0;
                while (first < values.Length && values[first] < x) first++;
                Same(Finders.First(values, x) == first);
                int high = x + random.Next(0, 10);
                Same(Finders.CountBetween(values, x, high) == values.Count(v => v >= x && v <= high));
                if (values.Length == 0) Same(Finders.Nearest(values, x) == -1);
                else Same(Math.Abs(values[Finders.Nearest(values, x)] - x) == values.Min(v => Math.Abs(v - x)));
            }
        }
        Console.WriteLine($"並べた配列（くじで作った 3,000 個の配列）: {asked:N0} 回比べた。食い違い {wrong}");

        asked = 0;
        int[] budgets = [.. Shops.Select(s => s.Budget).Order()];
        var byId = Shops.ToDictionary(s => s.Id);
        var pairs = new SortedSet<(int, int)>(Shops.Select(s => (s.Budget, s.Id)));
        foreach (Shop s in Shops.Take(200))
        {
            int truth = Finders.CountByList(Shops, s.Budget - 100, s.Budget + 100);
            Same(Finders.CountBetween(budgets, s.Budget - 100, s.Budget + 100) == truth);
            Same(Finders.CountByDictionary(byId, s.Budget - 100, s.Budget + 100) == truth);
            Same(pairs.GetViewBetween((s.Budget - 100, 0), (s.Budget + 100, int.MaxValue)).Count == truth);
        }
        // 1 件足すごとに、並べた List と SortedSet に同じことを聞く
        List<int> keys = [.. budgets];
        foreach (Shop s in Shops.Take(200))
        {
            keys.Insert(Finders.First(keys, s.Budget), s.Budget);
            pairs.Add((s.Budget, s.Id + 10_000_000));
            Same(Finders.First(keys, s.Budget + 101) - Finders.First(keys, s.Budget - 100) == pairs.GetViewBetween((s.Budget - 100, 0), (s.Budget + 100, int.MaxValue)).Count);
            Same(keys[Finders.First(keys, s.Budget + 506) - 1] == pairs.GetViewBetween((0, 0), (s.Budget + 505, int.MaxValue)).Max.Item1);
        }
        List<int> favorites = Extras.Favorites(Shops, 300);
        var marks = favorites.ToHashSet();
        foreach (Shop s in Shops) Same(favorites.Contains(s.Id) == marks.Contains(s.Id));
        Console.WriteLine($"予算の近い店の件数 200 店、足しながら聞く 200 回、お気に入り 10 万店: {asked:N0} 回比べた。食い違い {wrong}");
    }

    // 口コミ 10 万件を、店ごとに集計する。3 つに共通の、集計の一覧を用意する時間は入れない
    public static void TimeJoin()
    {
        Review[] reviews = Extras.Reviews(Shops);
        List<ShopTotal> totals = Extras.Totals(Shops);
        void Clear() { foreach (ShopTotal t in totals) t.Clear(); }
        long Used() { long sum = 0; for (int i = 0; i < totals.Count; i += 1_000) sum += totals[i].Stars; return sum; }
        Console.WriteLine($"店 {Shops.Count:N0} 件、口コミ {reviews.Length:N0} 件");

        // 端から見る全部は 1 回が長いので、5 回か、合わせて 40 秒を超えるまで
        var scans = new List<double>();
        while (scans.Count < 5 && scans.Sum() < 40_000)
            scans.Add(Median(1, () => Finders.TallyByList(totals, reviews) + Used(), Clear, warmUp: false));
        scans.Sort();
        Console.WriteLine($"  {scans[scans.Count / 2],10:N2} ミリ秒  List を端から（Find）（{scans.Count} 回の中央値。{scans[0]:N0}〜{scans[^1]:N0}）");
        Line("Dictionary。作る時間も入れる", 101, () => Finders.TallyByDictionary(totals, reviews) + Used(), Clear);
        Line("並べた配列。並べる時間も入れる", 51, () => Finders.TallyBySorted(totals, reviews) + Used(), Clear);
        var byId = totals.ToDictionary(t => t.Id);
        int[] ids = [.. totals.Select(t => t.Id).Order()];
        Line("  うち、Dictionary を作る", 101, () => totals.ToDictionary(t => t.Id).Count);
        Line("  うち、Dictionary から取り出して足す", 101, () => { foreach (Review r in reviews) byId[r.ShopId].Add(r.Stars); return Used(); }, Clear);
        Line("  うち、並べた配列で探す", 51, () => { long sum = 0; foreach (Review r in reviews) sum += Finders.First(ids, r.ShopId); return sum; });
    }

    // 端から見る書き方の違い
    public static void TimeScan()
    {
        Review[] part = Extras.Reviews(Shops)[..2_000];
        Console.WriteLine($"端から見る書き方の違い（口コミ {part.Length:N0} 件ぶんを測った。1 件あたり）");
        PerOne("shops.Find(...)", 21, part.Length, () => { long sum = 0; foreach (Review r in part) sum += Shops.Find(s => s.Id == r.ShopId)!.Budget; return sum; });
        PerOne("shops.First(...)", 21, part.Length, () => { long sum = 0; foreach (Review r in part) sum += Shops.First(s => s.Id == r.ShopId).Budget; return sum; });
        PerOne("foreach と if", 21, part.Length, () => { long sum = 0; foreach (Review r in part) foreach (Shop s in Shops) if (s.Id == r.ShopId) { sum += s.Budget; break; } return sum; });
    }

    // 全部の店に「予算の差が 100 円以内の店は何件か」を付ける。端から見る 2 つは、一部だけ測って、何倍かする
    public static void TimeNear()
    {
        int[] budgets = [.. Shops.Select(s => s.Budget).Order()];
        var byId = Shops.ToDictionary(s => s.Id);
        var pairs = new SortedSet<(int, int)>(Shops.Select(s => (s.Budget, s.Id)));
        Console.WriteLine($"1 店ぶん数える時間と、{Shops.Count:N0} 店ぶんに直した時間");
        foreach (int count in new[] { 500, 2_000 })
        {
            Part("List を端から", count, s => Finders.CountByList(Shops, s.Budget - 100, s.Budget + 100));
            Part("Dictionary（店の番号がキー）の全部を見る", count, s => Finders.CountByDictionary(byId, s.Budget - 100, s.Budget + 100));
        }
        Part("SortedSet の GetViewBetween と Count", 500, s => pairs.GetViewBetween((s.Budget - 100, 0), (s.Budget + 100, int.MaxValue)).Count);
        Console.WriteLine("全部の店で測った時間");
        Line("並べた配列。並べる時間も入れる", 51, () => { int[] made = [.. Shops.Select(s => s.Budget)]; Array.Sort(made); return Near(made); });
        Line("  うち、予算を取り出して並べる", 51, () => { int[] made = [.. Shops.Select(s => s.Budget)]; Array.Sort(made); return made[50]; });
        Line("  うち、2 か所を探す × 10 万", 51, () => Near(budgets));
        Line("店ごと並べる（OrderBy）", 31, () => Shops.OrderBy(s => s.Budget).ToArray().Length);

        static long Near(int[] sorted) { long sum = 0; foreach (Shop s in Shops) sum += Finders.CountBetween(sorted, s.Budget - 100, s.Budget + 100) - 1; return sum; }
        static void Part(string name, int count, Func<Shop, int> ask)
        {
            Shop[] some = [.. Shops.Take(count)];
            double ms = Median(9, () => { long sum = 0; foreach (Shop s in some) sum += ask(s); return sum; });
            Console.WriteLine($"  {ms / count * 1000,9:N1} マイクロ秒  × 10 万 = {ms / count * Shops.Count / 1000,6:N1} 秒  {name}（{count:N0} 店ぶんを測った）");
        }
    }

    // 何回探せば、作る手間の元が取れるか
    public static void TimeBreak()
    {
        Console.WriteLine("店の番号で 1 店を探す。件数ごとの、1 回の時間と、元が取れる回数");
        Console.WriteLine("      件数   端から 1 回   Dictionary を作る   取り出す 1 回   作る ÷（端から − 取り出す）");
        foreach (int count in new[] { 20, 100, 1_000, 10_000, 100_000 })
        {
            List<Shop> some = Shops[..count];
            int[] ask = [.. Extras.Reviews(some, Math.Max(200, Math.Min(20_000, 20_000_000 / count))).Select(r => r.ShopId)];
            var byId = some.ToDictionary(s => s.Id);
            int builds = Math.Max(1, 200_000 / count);
            double scan = Median(21, () => { long sum = 0; foreach (int id in ask) sum += some.Find(s => s.Id == id)!.Budget; return sum; }) / ask.Length * 1e6;
            double look = Median(21, () => { long sum = 0; foreach (int id in ask) sum += byId[id].Budget; return sum; }) / ask.Length * 1e6;
            double make = Median(21, () => { long sum = 0; for (int i = 0; i < builds; i++) sum += some.ToDictionary(s => s.Id).Count; return sum; }) / builds * 1e6;
            Console.WriteLine($"  {count,8:N0} {scan,10:N0} ns {make,14:N0} ns {look,14:N1} ns   {make / (scan - look),6:N1} 回");
        }

        Console.WriteLine("10 万件で、くり返す回数ごとの合計（ミリ秒）");
        Console.WriteLine("     回数   端から   Dictionary（作る時間も）");
        Review[] reviews = Extras.Reviews(Shops);
        foreach (int times in new[] { 1, 3, 10, 30, 100, 1_000, 10_000 })
        {
            Review[] some = reviews[..times];
            double scan = Median(times > 1_000 ? 9 : 21, () => { long sum = 0; foreach (Review r in some) sum += Shops.Find(s => s.Id == r.ShopId)!.Budget; return sum; });
            double make = Median(51, () => { var byId = Shops.ToDictionary(s => s.Id); long sum = 0; foreach (Review r in some) sum += byId[r.ShopId].Budget; return sum; });
            Console.WriteLine($"  {times,7:N0} {scan,8:N2} {make,8:N2}");
        }

        Console.WriteLine("予算の幅で数える。10 万件で、くり返す回数ごとの合計（ミリ秒）");
        Console.WriteLine("     回数   端から   並べた配列（店ごと並べる時間も）");
        foreach (int times in new[] { 1, 10, 30, 100, 300, 1_000 })
        {
            double scan = Median(11, () => { long sum = 0; for (int i = 0; i < times; i++) sum += Finders.CountByList(Shops, Shops[i].Budget - 100, Shops[i].Budget + 100); return sum; });
            double make = Median(21, () =>
            {
                Shop[] made = [.. Shops.OrderBy(s => s.Budget)];
                int[] budgets = [.. made.Select(s => s.Budget)];
                long sum = 0;
                for (int i = 0; i < times; i++) sum += Finders.CountBetween(budgets, Shops[i].Budget - 100, Shops[i].Budget + 100);
                return sum;
            });
            Console.WriteLine($"  {times,7:N0} {scan,8:N2} {make,8:N2}");
        }
    }

    // 件数 × くり返す回数が同じなら、端から見る時間も、だいたい同じか
    public static void TimeProduct()
    {
        Console.WriteLine("       件数 × くり返す回数            端から   Dictionary（作る時間も）");
        foreach (var (count, times) in new[] { (20, 50_000), (1_000, 1_000), (100_000, 10), (20, 5_000_000), (1_000, 100_000), (10_000, 10_000), (100_000, 1_000) })
        {
            List<Shop> some = Shops[..count];
            int[] ask = [.. Extras.Reviews(some, times).Select(r => r.ShopId)];
            double scan = Median(11, () => { long sum = 0; foreach (int id in ask) sum += some.Find(s => s.Id == id)!.Budget; return sum; });
            double make = Median(11, () => { var byId = some.ToDictionary(s => s.Id); long sum = 0; foreach (int id in ask) sum += byId[id].Budget; return sum; });
            Console.WriteLine($"  {count,9:N0} × {times,9:N0} = {(long)count * times,11:N0} {scan,9:N1} ミリ秒 {make,9:N2} ミリ秒");
        }
    }

    // くり返しの中で、毎回作ると
    public static void TimeRebuild()
    {
        Review[] some = Extras.Reviews(Shops)[..200];
        double inside = Median(21, () => { long sum = 0; foreach (Review r in some) sum += Shops.ToDictionary(s => s.Id)[r.ShopId].Budget; return sum; }) / some.Length;
        double scan = Median(21, () => { long sum = 0; foreach (Review r in some) sum += Shops.Find(s => s.Id == r.ShopId)!.Budget; return sum; }) / some.Length;
        Console.WriteLine($"口コミ 1 件ごとに Dictionary を作り直す: 1 件 {inside:N2} ミリ秒 × 10 万 = {inside * 100:N0} 秒（200 件ぶんを測った）");
        Console.WriteLine($"端から見る: 1 件 {scan:N3} ミリ秒 × 10 万 = {scan * 100:N1} 秒（200 件ぶんを測った）");
    }

    // 少ないとき
    public static void TimeSmall()
    {
        Console.WriteLine("店の番号で 1 つ探す時間（ナノ秒）");
        Console.WriteLine("    件数   List（Find）  List（foreach）  Dictionary  並べた配列");
        foreach (int count in new[] { 4, 8, 20, 50, 100, 1_000 })
        {
            List<Shop> some = Shops[..count];
            int[] ask = [.. Extras.Reviews(some, 20_000).Select(r => r.ShopId)], ids = [.. some.Select(s => s.Id).Order()];
            var byId = some.ToDictionary(s => s.Id);
            double find = One(() => { long sum = 0; foreach (int id in ask) sum += some.Find(s => s.Id == id)!.Budget; return sum; });
            double loop = One(() => { long sum = 0; foreach (int id in ask) foreach (Shop s in some) if (s.Id == id) { sum += s.Budget; break; } return sum; });
            double look = One(() => { long sum = 0; foreach (int id in ask) sum += byId[id].Budget; return sum; });
            double half = One(() => { long sum = 0; foreach (int id in ask) sum += Finders.First(ids, id); return sum; });
            Console.WriteLine($"  {count,6:N0} {find,10:N1} {loop,14:N1} {look,14:N1} {half,11:N1}");
            double One(Func<long> run) => Median(51, run) / ask.Length * 1e6;
        }
        Console.WriteLine($"10 万件の店に、ジャンル {Extras.Genres.Count} 個の名前を付ける");
        List<Genre> genres = Extras.Genres;
        int[] wanted = [.. Shops.Select((s, i) => genres[i % genres.Count].Id)];
        new Random(5).Shuffle(wanted);
        Line("List を端から（Find）", 101, () => { long sum = 0; foreach (int id in wanted) sum += genres.Find(g => g.Id == id)!.Name.Length; return sum; });
        Line("Dictionary。作る時間も入れる", 101, () => { var byGenre = genres.ToDictionary(g => g.Id); long sum = 0; foreach (int id in wanted) sum += byGenre[id].Name.Length; return sum; });
    }

    // あとから増えるとき
    public static void TimeAdd()
    {
        Shop[] byBudget = [.. Shops.OrderBy(s => s.Budget)];
        int[] budgets = [.. byBudget.Select(s => s.Budget)];
        Shop[] added = [.. Shops.Take(1_000)];
        var list = new List<Shop>(200_000);
        var keys = new List<int>(200_000);
        void Reset() { list.Clear(); list.AddRange(byBudget); keys.Clear(); keys.AddRange(budgets); }
        double one = Median(21, () =>
        {
            foreach (Shop s in added) { int at = keys.BinarySearch(s.Budget); if (at < 0) at = ~at; keys.Insert(at, s.Budget); list.Insert(at, s); }
            return list.Count;
        }, Reset) / added.Length;
        Console.WriteLine($"10 万件の並べた配列（店と予算の 2 本）に、1 件ずつ 1,000 件を足す: 1 件 {one * 1000:N1} マイクロ秒");
        double front = Median(21, () => { for (int i = 0; i < 1_000; i++) { keys.Insert(0, 300); list.Insert(0, added[0]); } return list.Count; }, Reset) / 1_000;
        Console.WriteLine($"  いちばん前に足し続けると（全部をずらす）: 1 件 {front * 1000:N1} マイクロ秒");
        double sort = Median(21, () => Shops.OrderBy(s => s.Budget).ToArray().Length);
        Console.WriteLine($"  1 件足すたびに、全部を並べ直すと: 1 件 {sort * 1000:N0} マイクロ秒");
        var set = new SortedSet<(int, int)>(Shops.Select(s => (s.Budget, s.Id)));
        double tree = Median(21, () => { foreach (Shop s in added) set.Add((s.Budget, s.Id + 10_000_000)); return set.Count; },
            () => { foreach (Shop s in added) set.Remove((s.Budget, s.Id + 10_000_000)); }) / added.Length;
        Console.WriteLine($"  SortedSet に足すと: 1 件 {tree * 1000:N2} マイクロ秒");
        var byId = new Dictionary<int, Shop>(Shops.ToDictionary(s => s.Id));
        double hash = Median(21, () => { foreach (Shop s in added) byId[s.Id + 10_000_000] = s; return byId.Count; },
            () => { foreach (Shop s in added) byId.Remove(s.Id + 10_000_000); }) / added.Length;
        Console.WriteLine($"  Dictionary に足すと: 1 件 {hash * 1000:N3} マイクロ秒");

        // 1 件足すごとに、1 回聞く。1,000 回
        foreach (var (name, fromList, fromSet) in new (string, Func<int, long>, Func<int, long>)[]
        {
            ("差が 100 円以内の件数", b => Finders.First(keys, b + 101) - Finders.First(keys, b - 100), b => set.GetViewBetween((b - 100, 0), (b + 100, int.MaxValue)).Count),
            ("ある予算以下で、いちばん近い値", b => keys[Finders.First(keys, b + 506) - 1], b => set.GetViewBetween((0, 0), (b + 505, int.MaxValue)).Max.Item1)
        })
        {
            double byList = Median(21, () => { long sum = 0; foreach (Shop s in added) { int at = Finders.First(keys, s.Budget); keys.Insert(at, s.Budget); list.Insert(at, s); sum += fromList(s.Budget); } return sum; }, Reset) / added.Length;
            double bySet = Median(21, () => { long sum = 0; foreach (Shop s in added) { set.Add((s.Budget, s.Id + 10_000_000)); sum += fromSet(s.Budget); } return sum; },
                () => { foreach (Shop s in added) set.Remove((s.Budget, s.Id + 10_000_000)); }) / added.Length;
            Console.WriteLine($"  1 件足して 1 回聞く（{name}）: 並べた List {byList * 1000,6:N2}  SortedSet {bySet * 1000,6:N2} マイクロ秒");
        }

        Console.WriteLine("空から 1 件ずつ、並んだまま足していく（合計）");
        foreach (int count in new[] { 10_000, 100_000, 300_000 })
        {
            int[] values = [.. Town.Shops(count).Select(s => s.Budget)];
            double insert = Median(11, () => { var made = new List<int>(); foreach (int v in values) { int at = made.BinarySearch(v); made.Insert(at < 0 ? ~at : at, v); } return made[count / 2]; });
            double grow = Median(11, () => { var made = new SortedSet<(int, int)>(); for (int i = 0; i < count; i++) made.Add((values[i], i)); return made.Count; });
            double once = Median(11, () => { int[] made = [.. values]; Array.Sort(made); return made[count / 2]; });
            Console.WriteLine($"  {count,8:N0} 件  並べた List へ Insert {insert,8:N1} ms   SortedSet {grow,6:N1} ms   全部入れてから 1 回並べる {once,5:N1} ms");
        }
    }

    // お気に入りに入っているか
    public static void TimeSet()
    {
        Console.WriteLine("10 万件の店に、お気に入りの印を付ける（ミリ秒。HashSet は、作る時間も入れる）");
        foreach (int count in new[] { 20, 300, 5_000 })
        {
            List<int> favorites = Extras.Favorites(Shops, count);
            double list = Median(11, () => { long sum = 0; foreach (Shop s in Shops) if (favorites.Contains(s.Id)) sum++; return sum; });
            double set = Median(51, () => { var marks = favorites.ToHashSet(); long sum = 0; foreach (Shop s in Shops) if (marks.Contains(s.Id)) sum++; return sum; });
            Console.WriteLine($"  お気に入り {count,5:N0} 件  List の Contains {list,7:N2}   HashSet {set,6:N2}");
        }
    }

    static void Line(string name, int times, Func<long> run, Action? before = null) => Console.WriteLine($"  {Median(times, run, before),10:N2} ミリ秒  {name}（{times} 回の中央値）");

    static void PerOne(string name, int times, int count, Func<long> run) => Console.WriteLine($"  {Median(times, run) / count,8:N4} ミリ秒  {name}（{times} 回の中央値）");

    // はじめの 1 回は捨てて、中央値を取る（warmUp が false なら捨てない）。before は、時間に入れない準備
    static double Median(int times, Func<long> run, Action? before = null, bool warmUp = true)
    {
        var ms = new double[times];
        for (int i = warmUp ? -1 : 0; i < times; i++)
        {
            before?.Invoke();
            long start = Stopwatch.GetTimestamp();
            sink += run();
            if (i >= 0) ms[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        }
        Array.Sort(ms);
        return ms[times / 2];
    }

    public static void Finish() { if (sink == long.MinValue) Console.WriteLine(sink); }
}
