// 「点」が場所ではない例。箱を積む場所が 3 つ。1 手で、どれかの山のいちばん上の箱を、別の山の上へ移す。
// 1 つの点は、3 つの山の積み方の全部。左が下。例: "DBAC||" は、1 つ目の山に下から D・B・A・C
static class Boxes
{
    public static IEnumerable<string> Next(string piles)
    {
        string[] pile = piles.Split('|');
        for (int a = 0; a < pile.Length; a++)
            for (int b = 0; b < pile.Length; b++)
            {
                if (a == b || pile[a] == "") continue;
                string[] moved = [.. pile];
                (moved[a], moved[b]) = (pile[a][..^1], pile[b] + pile[a][^1]);
                yield return string.Join('|', moved);
            }
    }

    // 地図の幅優先と同じ形。1 手はどれも同じ重さなので、これで手数がいちばん少ない
    public static (string[] Path, int Looked) Fewest(string start, string goal)
    {
        var from = new Dictionary<string, string> { [start] = "" };
        var open = new Queue<string>([start]);
        int looked = 0;
        while (open.TryDequeue(out string? here))
        {
            looked++;
            if (here == goal) break;
            foreach (string next in Next(here))
                if (from.TryAdd(next, here)) open.Enqueue(next);
        }
        var path = new List<string>();
        for (string at = goal; at != ""; at = from[at]) path.Add(at);
        path.Reverse();
        return ([.. path], looked);
    }
}
