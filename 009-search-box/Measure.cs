using System.Diagnostics;
using System.Globalization;

static class Measure
{
    static readonly string[] Names = [.. Demo.Shops.Select(s => s.Name)];
    static readonly string[] Texts = [.. Demo.Shops.Select(s => s.Text)];
    static int[] Ids(string[] texts, Func<string, bool> hit) => [.. Enumerable.Range(0, texts.Length).Where(i => hit(texts[i]))];

    // 2 文字ずつの索引を、端から見た答えと突き合わせる。打つ言葉は、本物の一部と、くじで混ぜた字
    public static void Check()
    {
        var dice = new Random(1);
        int wrong = 0, asked = 0, empty = 0;
        foreach (string[] texts in new[] { Names, Texts, [.. Names.Select(Search.Fold)] })
        {
            var pairs = new Pairs(texts);
            for (int n = 0; n < 700; n++)
            {
                string from = texts[dice.Next(texts.Length)];
                int length = dice.Next(1, Math.Min(7, from.Length + 1)), at = dice.Next(from.Length - length + 1);
                char[] typed = from.Substring(at, length).ToCharArray();
                if (n % 3 == 0) typed[dice.Next(length)] = texts[dice.Next(texts.Length)][0];   // 3 回に 1 回は、1 字を替える
                string q = new(typed);
                var found = pairs.Find(q);
                if (!found.SequenceEqual(Ids(texts, t => t.Contains(q, StringComparison.Ordinal)))) wrong++;
                asked++;
                if (found.Count == 0) empty++;
            }
        }
        Console.WriteLine($"索引と、端から見た答え: {asked:N0} 回（うち 0 件 {empty:N0} 回）。食い違い: {wrong}");

        // そろえてから部分一致した答えを、標準の「かなの種類・幅・大文字小文字を区別しない」比べ方と突き合わせる
        var info = CultureInfo.InvariantCulture.CompareInfo;
        const CompareOptions Loose = CompareOptions.IgnoreKanaType | CompareOptions.IgnoreWidth | CompareOptions.IgnoreCase;
        int looseWrong = 0;
        string[] forms = ["さくら", "サクラ", "ｻｸﾗ", "ｺｰﾋｰ", "こーひー", "カフェ", "ﾌﾞｯｸｶﾌｪ", "ベーカリー", "ﾍﾞｰｶﾘｰ", "コモレビ", "珈琲", "１２", "ﾓﾘﾉ", "しろくま喫茶"];
        foreach (string q in forms)
        {
            string f = Search.Fold(q);
            if (!Ids(Names, t => Search.Fold(t).Contains(f, StringComparison.Ordinal)).SequenceEqual(Ids(Names, t => info.IndexOf(t, q, Loose) >= 0))) { looseWrong++; Console.WriteLine($"  違う: {q}"); }
        }
        Console.WriteLine($"そろえた部分一致と、標準のゆるい比べ方: 言葉 {forms.Length} 個 × 10 万件。食い違い: {looseWrong}");
        int unstable = Names.Concat(Texts).Count(t => Search.Fold(Search.Fold(t)) != Search.Fold(t));
        Console.WriteLine($"もう一度そろえると変わる文: {unstable}");
    }

    // 名前と説明から、1 つの言葉を探す時間
    public static void TimeFind()
    {
        var folded = Names.Select(Search.Fold).ToArray();
        Print("名前をそろえておく（10 万件。先に 1 回）", 21, () => Names.Select(Search.Fold).ToArray().Length);
        foreach (string q in new[] { "珈琲", "京都", "さくら珈琲", "無い言葉" })
        {
            Print($"名前「{q}」部分一致", 201, () => Count(Names, q));
            Print($"名前「{q}」そろえた名前から、直したあとの検索で", 201, () => folded.Count(Search.ByName(q)));
        }
        foreach (string q in new[] { "静か", "手作りのケーキ", "無い言葉" }) Print($"説明「{q}」部分一致", 201, () => Count(Texts, q));
    }

    // 2 文字ずつの索引を作る時間と、引く時間
    public static void TimeIndex()
    {
        Print("名前の索引を作る", 21, () => new Pairs(Names).Kinds);
        Print("説明の索引を作る", 11, () => new Pairs(Texts).Kinds);
        var names = new Pairs(Names);
        var texts = new Pairs(Texts);
        foreach (string q in new[] { "珈琲", "京都", "さくら珈琲12", "無い言葉" }) Print($"名前「{q}」索引", 501, () => names.Find(q).Count);
        foreach (string q in new[] { "静か", "手作りのケーキ", "抹茶" }) Print($"説明「{q}」索引", 201, () => texts.Find(q).Count);
    }

    // 件数と 1 件の長さを変える。長い説明は、店の説明をつないで作る。1 つだけのときは、店の説明そのもの
    public static void TimeSize()
    {
        foreach (var (count, joined) in new[] { (1_000, 1), (10_000, 1), (100_000, 1), (10_000, 10), (100_000, 10), (10_000, 100) })
        {
            var texts = Enumerable.Range(0, count).Select(i => string.Concat(Enumerable.Range(0, joined).Select(j => Texts[(i + j * 13) % Texts.Length]))).ToArray();
            Print($"{count,7:N0} 件 × 平均 {texts.Average(t => t.Length),5:N0} 字 = {texts.Sum(t => (long)t.Length) / 10_000.0,7:N0} 万字「無い言葉」", 51, () => Count(texts, "無い言葉"));
        }
    }

    // 比べ方の違い。同じ言葉を、指定なしの IndexOf と、指定ありで
    public static void TimeCompare()
    {
        Console.WriteLine($"文化 {CultureInfo.CurrentCulture.Name}");
        var info = CultureInfo.CurrentCulture.CompareInfo;
        var ascii = Texts.Select(t => new string([.. t.Select(c => (char)('a' + c % 26))])).ToArray();
#pragma warning disable CA1310 // 比べ方を指定しないときの時間を測るため
        foreach (var (what, texts, q) in new[] { ("名前", Names, "珈琲"), ("説明", Texts, "読書"), ("英字だけの、同じ長さの文", ascii, "qzxj") })
        {
            Print($"{what}「{q}」Contains（指定なし）", 51, () => texts.Count(t => t.Contains(q)));
            Print($"{what}「{q}」IndexOf（Ordinal）", 51, () => texts.Count(t => t.IndexOf(q, StringComparison.Ordinal) >= 0));
            Print($"{what}「{q}」IndexOf（指定なし）", 11, () => texts.Count(t => t.IndexOf(q) >= 0));
            Print($"{what}「{q}」かなと幅を区別しない", 11, () => texts.Count(t => info.IndexOf(t, q, CompareOptions.IgnoreKanaType | CompareOptions.IgnoreWidth) >= 0));
        }
#pragma warning restore CA1310
    }

    static int Count(string[] texts, string typed)
    {
        int count = 0;
        foreach (string t in texts) if (t.Contains(typed, StringComparison.Ordinal)) count++;
        return count;
    }

    // rounds 回動かした中央値。はじめの 3 回は捨てる。答えの数も出す
    static void Print(string name, int rounds, Func<int> run)
    {
        var ms = new double[rounds];
        int answer = 0;
        for (int i = -3; i < rounds; i++)
        {
            long from = Stopwatch.GetTimestamp();
            answer = run();
            if (i >= 0) ms[i] = Stopwatch.GetElapsedTime(from).TotalMilliseconds;
        }
        Array.Sort(ms);
        double middle = ms[rounds / 2];
        string time = middle >= 0.1 ? $"{middle,7:N2} ミリ秒　　" : $"{middle * 1000,7:N1} マイクロ秒";
        Console.WriteLine($"  中央値 {time}（{rounds} 回）  {answer,7:N0} 件  {name}");
    }
}
