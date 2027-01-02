using System.Text;

// 探し方。どれも「打った字」と「1 つの文」を渡すと、当たりかどうかを返す
static class Search
{
    // 部分一致。字の並びが、そのまま入っているか
    public static bool Part(string text, string typed) => text.Contains(typed, StringComparison.Ordinal);

    // 空白と記号で区切り、区切ったもの（単語のつもり）が丸ごと同じかを見る。
    // SQLite の全文検索（FTS5）の、はじめの設定の区切り方をまねたもの。本物と同じ結果になることは README を参照
    public static bool Words(string text, string typed)
    {
        string[] words = Cut(text), find = Cut(typed);
        for (int i = 0; find.Length > 0 && i + find.Length <= words.Length; i++)
            if (words.AsSpan(i, find.Length).SequenceEqual(find)) return true;
        return false;
    }

    public static string[] Cut(string text)
    {
        var words = new List<string>();
        int from = 0;
        for (int i = 0; i <= text.Length; i++)
        {
            if (i < text.Length && char.IsLetterOrDigit(text[i])) continue;
            if (i > from) words.Add(text[from..i].ToLowerInvariant());
            from = i + 1;
        }
        return [.. words];
    }

    // 3 文字ずつの全文検索（FTS5 の trigram）と同じ結果になる形。3 文字より短い言葉は、いつも 0 件
    public static bool Threes(string text, string typed) =>
        typed.Length >= 3 && text.Contains(typed, StringComparison.OrdinalIgnoreCase);

    // 全角と半角、大文字と小文字、ひらがなとカタカナを、同じ形にそろえる
    public static string Fold(string text)
    {
        char[] c = text.Normalize(NormalizationForm.FormKC).ToUpperInvariant().ToCharArray();
        for (int i = 0; i < c.Length; i++)
            if (c[i] is >= 'ァ' and <= 'ヶ') c[i] = (char)(c[i] - 'ァ' + 'ぁ');
        return new string(c);
    }

    // 言いかえの表。字をそろえても同じにならない言葉。そろえたあとの形で書く
    static readonly string[][] Same = [["珈琲", "こーひー"], ["喫茶", "きっさ"]];

    // 例外の表。(打った言葉, その言葉がたまたま入っている、別の言葉)。空白で分けた 1 語が、ぴったり同じときに効く
    static readonly (string Typed, string Other)[] Except = [("京都", "東京都")];

    // 言いかえた言葉も入れて、探す言葉を並べる
    public static string[] Ways(string typed)
    {
        foreach (string[] group in Same)
            foreach (string word in group)
                if (typed.Contains(word, StringComparison.Ordinal)) return [.. group.Select(w => typed.Replace(word, w))];
        return [typed];
    }

    // 直したあとの、名前の検索。打った字から、「そろえておいた名前」が当たりかどうかを見る関数を作る。
    // 空白で分けた 1 語ずつに、言いかえと例外の表を使い、全部の語が入っている名前を当たりにする
    public static Func<string, bool> ByName(string typed)
    {
        var words = Split(Fold(typed)).Select(w => (Ways: Ways(w), Others: Except.Where(e => e.Typed == w).Select(e => e.Other).ToArray())).ToArray();
        return folded =>
        {
            foreach (var (ways, others) in words)
            {
                string name = folded;
                foreach (string other in others) name = name.Replace(other, " ");
                if (!HasAny(name, ways)) return false;
            }
            return true;
        };
    }

    static bool HasAny(string name, string[] ways)
    {
        foreach (string way in ways) if (name.Contains(way, StringComparison.Ordinal)) return true;
        return false;
    }

    // 空白で分ける。前後の空白と、続いた空白は捨てる
    public static string[] Split(string typed) => typed.Split(' ', StringSplitOptions.RemoveEmptyEntries);

    // 空白で分けて打たれた言葉が、全部入っているか
    public static bool All(string folded, string typed) => Split(typed).All(w => folded.Contains(w, StringComparison.Ordinal));
}

// 2 文字ずつの索引。「2 文字 → それが入っている文の番号」を、先に作っておく
sealed class Pairs
{
    readonly string[] texts;
    readonly Dictionary<(char, char), List<int>> where = [];

    public Pairs(string[] texts)
    {
        this.texts = texts;
        for (int at = 0; at < texts.Length; at++)
            for (int i = 0; i + 1 < texts[at].Length; i++)
            {
                var key = (texts[at][i], texts[at][i + 1]);
                if (!where.TryGetValue(key, out var list)) where[key] = list = [];
                if (list.Count == 0 || list[^1] != at) list.Add(at);
            }
    }

    // いちばん少ない 2 文字の一覧だけを開いて、本当に入っているかを確かめる
    public List<int> Find(string typed)
    {
        List<int>? few = null;
        for (int i = 0; i + 1 < typed.Length; i++)
        {
            if (!where.TryGetValue((typed[i], typed[i + 1]), out var list)) return [];
            if (few is null || list.Count < few.Count) few = list;
        }
        Looked = few?.Count ?? texts.Length;
        var from = few ?? Enumerable.Range(0, texts.Length);        // 1 文字のときは、端から見る
        return [.. from.Where(at => texts[at].Contains(typed, StringComparison.Ordinal))];
    }

    public int Looked { get; private set; }     // 前の Find で、字を比べた文の数
    public int Kinds => where.Count;
    public long Entries => where.Values.Sum(l => (long)l.Count);
    public int CountOf(char a, char b) => where.TryGetValue((a, b), out var list) ? list.Count : 0;
}
