using System.Globalization;
using System.Text;

static class Demo
{
    public static readonly List<Shop> Shops = Town.Shops();

    static readonly (string Name, Func<string, string, bool> Hit)[] Four =
    [
        ("空白と記号で区切る", Search.Words),
        ("3 文字ずつ", Search.Threes),
        ("部分一致", Search.Part),
        ("そろえて部分一致", (text, typed) => Search.Part(Search.Fold(text), Search.Fold(typed))),
    ];

    // メモの 4 行を、4 つの探し方で打つ。4 行目だけは、説明の文を探す
    public static void Memo()
    {
        foreach (var (typed, field) in new[] { ("珈琲", 0), ("コーヒー", 0), ("さくら", 0), ("京都", 0), ("ｻｸﾗ", 0), ("静かに本が読める店", 1), ("静か", 1), ("読書", 1), ("ケーキ", 1) })
        {
            Console.WriteLine($"■「{typed}」を{(field == 0 ? "名前" : "説明")}から");
            foreach (var (name, hit) in Four) Show(name, s => hit(field == 0 ? s.Name : s.Text, typed));
        }
        Console.WriteLine("■ 絞り込みの札。「静か」と「読書」の 2 枚を選んで、両方が説明に入っている店");
        foreach (var (name, hit) in Four) Show(name, s => hit(s.Text, "静か") && hit(s.Text, "読書"));
        Console.WriteLine("■ 直したあとの名前の検索（そろえる、空白で分ける、言いかえと例外の表）");
        foreach (string typed in new[] { "珈琲", "京都", "京都 ", "京都 カフェ", "ｻｸﾗ", "さくら 珈琲", "静かに本が読める店" })
        {
            var hit = Search.ByName(typed);
            Show($"「{typed}」", s => hit(Search.Fold(s.Name)));
        }
    }

    static void Show(string name, Func<Shop, bool> hit)
    {
        var found = Shops.Where(hit).ToList();
        string first = string.Join("、", Shops.Take(6).Where(hit).Select(s => s.Name));
        Console.WriteLine($"  {found.Count,6:N0} 件  {name}{(first == "" ? "" : $"  はじめの 6 件では: {first}")}");
    }

    // 「単語」の区切られ方
    public static void Cut()
    {
        foreach (var s in Shops.Take(6)) Console.WriteLine($"  {string.Join(" / ", Search.Cut(s.Name)),-12}  {string.Join(" / ", Search.Cut(s.Text))}");
    }

    // 文字をそろえる処理が、何をして、何をしないか
    public static void Fold()
    {
        Console.WriteLine("元の字 → FormKC だけ → そろえた形");
        foreach (string s in new[] { "ｻｸﾗ", "サクラ", "さくら", "ｶﾞﾗｽ", "か\u3099らす", "ＣＡＦＥ　１２", "Café", "①", "㍿", "ヴィラ", "コーヒー", "ｺｰﾋｰ", "珈琲", "コ−ヒ−", "カフエ", "桜", "髙島", "高島" })
            Console.WriteLine($"  {s} → {s.Normalize(NormalizationForm.FormKC)} → {Search.Fold(s)}");
        Console.WriteLine("そろえると同じになるか");
        foreach (var (a, b) in new[] { ("ｻｸﾗ", "さくら"), ("ＣＡＦＥ", "cafe"), ("か\u3099らす", "ガラス"), ("珈琲", "コーヒー"), ("カフエ", "カフェ"), ("コ−ヒ−", "コーヒー"), ("桜", "さくら"), ("髙島", "高島"), ("Café", "cafe") })
            Console.WriteLine($"  {(Search.Fold(a) == Search.Fold(b) ? "同じ" : "違う")}  {a} と {b}");
        try { Console.WriteLine("  こわれた字（絵文字の半分）: " + "\ud83c".Normalize(NormalizationForm.FormKC).Length); }
        catch (ArgumentException e) { Console.WriteLine($"  こわれた字（絵文字の半分）を渡すと、{e.GetType().Name}"); }
    }

    // 比べ方を指定しないと、何が変わるか。言葉の決まり（文化）は、動かす PC の設定で決まるので、2 つに替えて試す
    public static void Compare()
    {
        var mine = CultureInfo.CurrentCulture;
        CultureInfo japan = CultureInfo.GetCultureInfo("ja-JP"), us = CultureInfo.GetCultureInfo("en-US");
        Console.WriteLine("当たりかどうか: Contains（指定なし） / IndexOf（指定なし。日本語の設定） / IndexOf（指定なし。英語の設定） / IndexOf（Ordinal）");
        foreach (var (what, text, typed) in new[]
        {
            ("さくら珈琲 を 珈琲 で", "さくら珈琲", "珈琲"), ("さくら珈琲 を サクラ で", "さくら珈琲", "サクラ"), ("さくら珈琲 を ｻｸﾗ で", "さくら珈琲", "ｻｸﾗ"),
            ("CAFE を cafe で", "CAFE", "cafe"), ("さくら珈琲 を コーヒー で", "さくら珈琲", "コーヒー"),
            ("がらす（か + 濁点の記号）を がらす で", "か\u3099らす", "がらす"), ("さくら（見えない字が中にある）を さくら で", "さく\u200bら", "さくら"), ("さくら珈琲 を 見えない字だけ で", "さくら珈琲", "\u200b")
        })
        {
            Console.WriteLine($"  {Mark(text.Contains(typed))} {Mark(In(japan, text, typed))} {Mark(In(us, text, typed))} {Mark(text.IndexOf(typed, StringComparison.Ordinal) >= 0)}  {what}");
        }
        foreach (string typed in new[] { "ｻｸﾗ", "サクラ" })
            Console.WriteLine($"10 万件の名前を「{typed}」で: Contains {Shops.Count(s => s.Name.Contains(typed)):N0}、日本語の設定の IndexOf {Shops.Count(s => In(japan, s.Name, typed)):N0}、英語の設定の IndexOf {Shops.Count(s => In(us, s.Name, typed)):N0}");
        CultureInfo.CurrentCulture = mine;
        Console.WriteLine($"何も打たないとき、部分一致で当たる店 {Shops.Count(s => Search.Part(s.Name, "")):N0} 件");

        static string Mark(bool hit) => hit ? "○" : "×";
        static bool In(CultureInfo culture, string text, string typed)
        {
            CultureInfo.CurrentCulture = culture;
#pragma warning disable CA1310 // 指定しないとどうなるかを、見せるため
            return text.IndexOf(typed) >= 0;
#pragma warning restore CA1310
        }
    }

    // 頼む文に付けた表。そのまま、テストになる。札は、1 枚ずつ探して、全部に当たった店を出す
    static readonly (string Typed, string[] Tags, string Want, string Unwanted)[] Table =
    [
        ("珈琲", [], "さくら珈琲", "みなと食堂"),
        ("コーヒー", [], "さくら珈琲", "みなと食堂"),
        ("コーヒー", [], "サクラコーヒー", "みなと食堂"),
        ("京都", [], "京都の茶房", "東京都庁前カフェ"),
        ("京都 ", [], "京都の茶房", "東京都庁前カフェ"),
        ("東京", [], "東京都庁前カフェ", "京都の茶房"),
        ("ｻｸﾗ", [], "さくら珈琲", "みなと食堂"),
        ("さくら", [], "サクラコーヒー", "みなと食堂"),
        ("さくら 珈琲", [], "さくら珈琲", "みなと食堂"),
        ("", ["静か", "読書"], "こもれび文庫", "みなと食堂"),
    ];

    public static void Test()
    {
        (string Name, Func<string, string, bool> InName, Func<string, string, bool> InText)[] versions =
        [
            ("1 はじめの案。空白と記号で区切る", Search.Words, Search.Words),
            ("2 3 文字ずつに切る", Search.Threes, Search.Threes),
            ("3 部分一致", Search.Part, Search.Part),
            ("4 そろえて、空白で分けてから、部分一致", (n, q) => Search.All(Search.Fold(n), Search.Fold(q)), (t, q) => Search.All(Search.Fold(t), Search.Fold(q))),
            ("5 言いかえと例外の表も", (n, q) => Search.ByName(q)(Search.Fold(n)), (t, q) => Search.All(Search.Fold(t), Search.Fold(q))),
        ];
        foreach (var (name, inName, inText) in versions)
        {
            Console.WriteLine($"■ {name}");
            int good = 0;
            foreach (var (typed, tags, want, unwanted) in Table)
            {
                var found = Shops.Where(s => tags.Length > 0 ? tags.All(t => inText(s.Text, t)) : inName(s.Name, typed)).Select(s => s.Name).ToHashSet();
                bool lost = !found.Contains(want), extra = found.Contains(unwanted);
                if (!lost && !extra) good++;
                string why = (lost ? $"  「{want}」が出ない" : "") + (extra ? $"  「{unwanted}」が出る" : "");
                Console.WriteLine($"  {(lost || extra ? "×" : "○")} {(tags.Length > 0 ? $"札「{string.Join("」「", tags)}」" : $"名前「{typed}」")} {found.Count:N0} 件{why}");
            }
            Console.WriteLine($"  {good} / {Table.Length}");
        }
    }

    // 2 文字ずつの索引の中
    public static void Index()
    {
        var names = new Pairs([.. Shops.Select(s => s.Name)]);
        var texts = new Pairs([.. Shops.Select(s => s.Text)]);
        Console.WriteLine($"名前の索引: 2 文字の種類 {names.Kinds:N0}、番号ののべ {names.Entries:N0}");
        Console.WriteLine($"説明の索引: 2 文字の種類 {texts.Kinds:N0}、番号ののべ {texts.Entries:N0}");
        foreach (string typed in new[] { "珈琲", "京都", "さくら珈琲", "都庁前", "茶" })
        {
            var found = names.Find(typed);
            string pairs = string.Join("、", Enumerable.Range(0, typed.Length - 1).Select(i => $"{typed.Substring(i, 2)} {names.CountOf(typed[i], typed[i + 1]):N0}"));
            Console.WriteLine($"  「{typed}」 [{pairs}]  字を比べた店 {names.Looked:N0} → 当たり {found.Count:N0}");
        }
    }

    // SQLite で同じ一覧を試すための書き出し。番号、名前、説明をタブで区切る
    public static void Export()
    {
        foreach (var s in Shops) Console.Write($"{s.Id}\t{s.Name}\t{s.Text}\n");
    }

    public static readonly string[] Queries = ["珈琲", "コーヒー", "さくら", "サクラ", "ｻｸﾗ", "京都", "京都 ", "東京", "東京都", "東京都庁前カフェ", "さくら珈琲", "さくら 珈琲", "静か", "読書", "ケーキ", "静かに本が読める店", "一人の席が多く", "一人の席が多く、静かです。", "ゆっくり過ごせます", "駅から歩いて"];

    // 言葉ごとの、当たりの数と番号の合計。SQLite の結果と、行ごとに比べる
    public static void Lists()
    {
        foreach (string typed in Queries)
            foreach (bool inText in new[] { false, true })
                foreach (var (name, hit) in Four.Take(3))
                {
                    var found = Shops.Where(s => hit(inText ? s.Text : s.Name, typed)).ToList();
                    Console.Write($"{typed}\t{(inText ? "説明" : "名前")}\t{name}\t{found.Count}\t{found.Sum(s => (long)s.Id)}\n");
                }
    }
}
