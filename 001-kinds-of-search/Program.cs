// 同じ配達の地図で、3 つの頼みごとの答えを出す。速さではなく、答えの形の違いを見るためのコード。
// 1 マス = 100 m。角(かど)は (x, y)。x は東へ、y は北へ増える。
using System.Numerics;

Console.OutputEncoding = System.Text.Encoding.UTF8;

const int Width = 9, Height = 7;   // 角は 9 × 7 = 63
var houses = new Dictionary<char, (int X, int Y)>
{
    ['A'] = (4, 4), ['B'] = (2, 5), ['C'] = (0, 4), ['D'] = (1, 2), ['E'] = (3, 1),
    ['F'] = (5, 0), ['G'] = (6, 2), ['H'] = (8, 3), ['I'] = (8, 5), ['J'] = (6, 6),
};
var warehouses = new Dictionary<string, (int X, int Y)>
{
    ["西倉庫"] = (0, 0), ["中央倉庫"] = (4, 2), ["東倉庫"] = (7, 5),
};

// 通れない道。川は y = 3 と y = 4 の間を東西に流れ、橋は x = 1 と x = 7 の 2 本だけ。
var closed = new HashSet<((int, int), (int, int))>();
for (int x = 0; x < Width; x++)
    if (x is not (1 or 7)) Close((x, 3), (x, 4));
// 工事中の 3 か所。
Close((0, 0), (0, 1)); Close((1, 4), (2, 4)); Close((2, 5), (3, 5));

var start = warehouses["西倉庫"];

// --- 頼みごと 1: 西倉庫から A さんの家への行き方 ---
var (distFromWest, cameFrom, ways) = Walk(start);
Console.WriteLine("1. 西倉庫から A さんの家への行き方");
Console.WriteLine($"   答え: {string.Join(" → ", PathTo(houses['A']))}");
Console.WriteLine($"   長さ: {distFromWest[houses['A']] * 100} m。同じ長さの行き方は {ways[houses['A']]} 通り");

// --- 頼みごと 2: A さんの家に、いちばん近い倉庫 ---
var distFromA = Walk(houses['A']).Dist;
Console.WriteLine("\n2. A さんの家に、いちばん近い倉庫");
foreach (var (name, at) in warehouses)
    Console.WriteLine($"   {name}: 直線 {Straight(at, houses['A']) * 100:F0} m / 道のり {distFromA[at] * 100} m");
Console.WriteLine($"   答え(直線で測る): {warehouses.MinBy(w => Straight(w.Value, houses['A'])).Key}");
Console.WriteLine($"   答え(道のりで測る): {warehouses.MinBy(w => distFromA[w.Value]).Key}");

// --- 頼みごと 3: 西倉庫を出て 10 軒を回り、西倉庫に戻る順番 ---
var names = houses.Keys.ToArray();
var stops = names.Select(n => houses[n]).Prepend(start).ToArray();
var table = stops.Select(s => { var d = Walk(s).Dist; return stops.Select(t => d[t]).ToArray(); }).ToArray();
int best = int.MaxValue; long tried = 0; int bestCount = 0; int worst = 0; string bestOrder = "";
TryAll(new int[names.Length], 0, 0, 0, 0);
Console.WriteLine("\n3. 西倉庫を出て、10 軒を回り、西倉庫に戻る順番");
Console.WriteLine($"   試した順番: {tried:N0} 通り(逆回りも別に数える)");
Console.WriteLine($"   答え: 西倉庫 → {bestOrder} → 西倉庫");
Console.WriteLine($"   長さ: {best * 100:N0} m。同じ長さの順番は {bestCount} 通り。いちばん長い順番は {worst * 100:N0} m");
Console.WriteLine($"   道の方法だけで出るもの: 10 軒それぞれへの道のり = {string.Join(", ", names.Select(n => $"{n} {distFromWest[houses[n]] * 100}"))}");

// --- 言葉のわなの数 ---
Console.WriteLine("\n4. 言葉のわなの数");
Console.WriteLine($"   商品 100 個から 15 個を選ぶ: {Choose(100, 15):N0} 通り");
Console.WriteLine($"   15 パズルの、たどり着ける並び: {Factorial(16) / 2:N0} 通り");
Console.WriteLine($"   10 軒から何軒かを選んで、順に回る: {Enumerable.Range(0, 11).Aggregate(BigInteger.Zero, (s, k) => s + Factorial(10) / Factorial(10 - k)):N0} 通り");
Limited(20); Limited(26);
Pipes();
Console.WriteLine($"   版が 1,000 個のとき、半分ずつで境目を探す回数: 最大 {Math.Ceiling(Math.Log2(1000))} 回");

// 1 歩の長さが全部同じなので、近い角から順に広げる(幅優先探索)。
(Dictionary<(int, int), int> Dist, Dictionary<(int, int), (int, int)> From, Dictionary<(int, int), long> Ways) Walk((int, int) from)
{
    var dist = new Dictionary<(int, int), int> { [from] = 0 };
    var prev = new Dictionary<(int, int), (int, int)>();
    var count = new Dictionary<(int, int), long> { [from] = 1 };
    var queue = new Queue<(int, int)>([from]);
    while (queue.TryDequeue(out var here))
        foreach (var next in Neighbors(here))
        {
            if (dist.TryAdd(next, dist[here] + 1)) { prev[next] = here; count[next] = 0; queue.Enqueue(next); }
            if (dist[next] == dist[here] + 1) count[next] += count[here];
        }
    return (dist, prev, count);
}

IEnumerable<(int, int)> Neighbors((int X, int Y) p)
{
    foreach (var q in new[] { (p.X + 1, p.Y), (p.X, p.Y + 1), (p.X - 1, p.Y), (p.X, p.Y - 1) })
        if (q.Item1 is >= 0 and < Width && q.Item2 is >= 0 and < Height && !closed.Contains((p, q)))
            yield return q;
}

List<(int, int)> PathTo((int, int) goal)
{
    var path = new List<(int, int)> { goal };
    while (cameFrom.TryGetValue(path[^1], out var before)) path.Add(before);
    path.Reverse();
    return path;
}

void TryAll(int[] order, int depth, int used, int last, int length)
{
    if (depth == order.Length)
    {
        tried++;
        length += table[last][0];
        worst = Math.Max(worst, length);
        if (length == best) bestCount++;
        if (length < best) { best = length; bestCount = 1; bestOrder = string.Join(" → ", order.Select(i => names[i - 1])); }
        return;
    }
    for (int i = 1; i <= order.Length; i++)
    {
        if ((used & (1 << i)) != 0) continue;
        order[depth] = i;
        TryAll(order, depth + 1, used | (1 << i), i, length + table[last][i]);
    }
}

// 決めた道のりの中で、いちばん多く回る。戻る分も入れる。
void Limited(int limit)
{
    int most = 0; string which = ""; int len = 0;
    void Go(string done, int used, int last, int length)
    {
        int total = length + table[last][0];
        if (total <= limit && (done.Length > most || (done.Length == most && total < len))) { most = done.Length; which = done; len = total; }
        for (int i = 1; i <= names.Length; i++)
            if ((used & (1 << i)) == 0 && length + table[last][i] + table[i][0] <= limit)
                Go(done + names[i - 1], used | (1 << i), i, length + table[last][i]);
    }
    Go("", 0, 0, 0);
    Console.WriteLine($"   {limit * 100:N0} m までで回れる最多: {most} 軒({string.Join(" → ", which.ToCharArray())}。{len * 100:N0} m)");
}

// 2 点の間 17 m を、在庫の管を継いでつなぐ。余りがいちばん少ない組み合わせ。
void Pipes()
{
    int[] stock = [9, 7, 6, 5, 4];   // m
    const int need = 17;
    var ok = Enumerable.Range(1, (1 << stock.Length) - 1)
        .Select(m => stock.Where((_, i) => (m >> i & 1) == 1).ToArray())
        .Where(s => s.Sum() >= need).OrderBy(s => s.Sum()).ThenBy(s => s.Length).ToList();
    int longestFirst = 0;
    foreach (int s in stock) if (longestFirst < need) longestFirst += s;
    Console.WriteLine($"   管 {stock.Length} 本({string.Join(", ", stock)} m)の使い方: {(1 << stock.Length) - 1} 通り。{need} m に、長い順に継ぐと {longestFirst} m(余り {longestFirst - need} m)");
    foreach (var s in ok.Take(4)) Console.WriteLine($"     {string.Join(" + ", s)} = {s.Sum()} m(余り {s.Sum() - need} m)");
}

double Straight((int X, int Y) a, (int X, int Y) b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
void Close((int, int) a, (int, int) b) { closed.Add((a, b)); closed.Add((b, a)); }
BigInteger Factorial(int n) => n < 2 ? 1 : n * Factorial(n - 1);
BigInteger Choose(int n, int k) => Factorial(n) / Factorial(k) / Factorial(n - k);
