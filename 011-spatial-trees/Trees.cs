// 木の 1 つの箱。中には、もっと小さい箱（Kids）か、もの（Items。一覧の何番目か）が入っている
public class Node(Box box)
{
    public Box Box = box;
    public List<Node> Kids = [];
    public List<int> Items = [];

    public IEnumerable<Node> All() => Kids.SelectMany(k => k.All()).Prepend(this);
    public int Depth => 1 + (Kids.Count == 0 ? 0 : Kids.Max(k => k.Depth));
}

// 5 つの木の作り方。違いが見えるように、いちばん単純に書いた（時間とメモリーは、道具の木よりかかる）。max は、1 つの箱に入れてよい数。これより多ければ、また分ける
public static class Trees
{
    const float Smallest = 0.02f;       // これより小さい箱は分けない。同じ場所にいくつもあると、いくら分けても減らず、止まらなくなる

    // 四分木（parts が Quarters）と八分木（parts が Eighths）。点を入れるとき。いちばん外の広さ（box）は、先に決めて渡す
    public static Node Quad(Box[] things, int[] ids, Box box, int max, Func<Box, Box[]> parts)
    {
        var node = new Node(box);
        if (ids.Length <= max || box.Longest < Smallest) { node.Items = [.. ids]; return node; }
        foreach (var group in ids.GroupBy(i => parts(box).First(p => p.Holds(things[i]))))     // ★ 場所のまん中で分ける
            node.Kids.Add(Quad(things, [.. group], group.Key, max, parts));
        return node;
    }

    // k-d 木。点を入れるとき
    public static Node Kd(Box[] things, int[] ids, Box box, int max)
    {
        var node = new Node(box);
        if (ids.Length <= max || Box.Around(ids.Select(i => things[i])).Longest < Smallest) { node.Items = [.. ids]; return node; }
        var (sorted, wide) = InOrder(things, ids);
        int half = ids.Length / 2;
        Box middle = things[sorted[half]];                                                      // ★ 中身のまん中で分ける
        node.Kids.Add(Kd(things, sorted[..half], wide ? box with { X1 = middle.X0 } : box with { Y1 = middle.Y0 }, max));
        node.Kids.Add(Kd(things, sorted[half..], wide ? box with { X0 = middle.X0 } : box with { Y0 = middle.Y0 }, max));
        return node;
    }

    // BVH。ものを半分ずつのまとまりにして、まとまりをぴったりの箱で囲む
    public static Node Bvh(Box[] things, int[] ids, int max)
    {
        var node = new Node(Box.Around(ids.Select(i => things[i])));
        if (ids.Length <= max) { node.Items = [.. ids]; return node; }
        var (sorted, _) = InOrder(things, ids);
        node.Kids.Add(Bvh(things, sorted[..(ids.Length / 2)], max));
        node.Kids.Add(Bvh(things, sorted[(ids.Length / 2)..], max));
        return node;
    }

    // R 木。近いものを max 個ずつ囲み、その箱を、また max 個ずつ囲む（まとめて作る方法の 1 つ）
    public static Node R(Box[] things, int[] ids, int max)
    {
        var boxes = Pack(ids, i => things[i], max).Select(g => new Node(Box.Around(g.Select(i => things[i]))) { Items = [.. g] }).ToList();
        while (boxes.Count > 1)
            boxes = [.. Pack(boxes, n => n.Box, max).Select(g => new Node(Box.Around(g.Select(n => n.Box))) { Kids = [.. g] })];
        return boxes[0];
    }

    // 縦に細長く切り分けてから、下から順に max 個ずつ取る
    static IEnumerable<T[]> Pack<T>(IReadOnlyCollection<T> all, Func<T, Box> box, int max)
    {
        int strips = (int)Math.Ceiling(Math.Sqrt(Math.Ceiling(all.Count / (double)max)));
        return all.OrderBy(t => box(t).MidX).Chunk(strips * max).SelectMany(strip => strip.OrderBy(t => box(t).MidY).Chunk(max));
    }

    // 散らばりの大きい向き（横か縦）に、小さい順に並べる
    static (int[] Sorted, bool Wide) InOrder(Box[] things, int[] ids)
    {
        Box centers = Box.Around(ids.Select(i => Box.At(things[i].MidX, things[i].MidY)));
        bool wide = centers.X1 - centers.X0 >= centers.Y1 - centers.Y0;
        return ([.. ids.OrderBy(i => wide ? things[i].MidX : things[i].MidY)], wide);
    }

    // ---- 大きさのあるものを、線で分ける木に入れる 3 つの作り方 ----

    // 1. 線をまたぐものは、分ける前の箱に残す
    public static Node QuadKeep(Box[] things, int[] ids, Box box, int max)
    {
        var node = new Node(box);
        if (ids.Length <= max || box.Longest < Smallest) { node.Items = [.. ids]; return node; }
        foreach (var group in ids.GroupBy(i => box.Quarters().FirstOrDefault(p => p.Holds(things[i]))))
            if (group.Key == default) node.Items = [.. group];
            else node.Kids.Add(QuadKeep(things, [.. group], group.Key, max));
        return node;
    }

    // 2. かかっている箱の全部に入れる。同じものが、何か所にも入る
    public static Node QuadAll(Box[] things, int[] ids, Box box, int max)
    {
        var node = new Node(box);
        if (ids.Length <= max || box.Longest < 5) { node.Items = [.. ids]; return node; }
        foreach (Box part in box.Quarters())
        {
            int[] inside = [.. ids.Where(i => part.Touches(things[i]))];
            if (inside.Length > 0) node.Kids.Add(QuadAll(things, inside, part, max));
        }
        return node;
    }

    // 3. 箱の四方に、幅の半分の余白を付ける。中心のある箱に入れ、幅より長いものは、その上の箱に残す
    public static Node QuadLoose(Box[] things, int[] ids, Box box, int max)
    {
        float width = box.X1 - box.X0;
        var node = new Node(box.Wider(width / 2));
        if (ids.Length <= max || width < Smallest) { node.Items = [.. ids]; return node; }
        node.Items = [.. ids.Where(i => things[i].Longest > width / 2)];
        foreach (var group in ids.Where(i => things[i].Longest <= width / 2)
                     .GroupBy(i => box.Quarters().First(p => p.Holds(Box.At(things[i].MidX, things[i].MidY)))))
            node.Kids.Add(QuadLoose(things, [.. group], group.Key, max));
        return node;
    }

    // k-d 木でも、2 と同じように、かかっている側の全部に入れられる
    public static Node KdAll(Box[] things, int[] ids, Box box, int max)
    {
        var node = new Node(box) { Items = [.. ids] };
        if (ids.Length <= max) return node;
        var (sorted, wide) = InOrder(things, ids);
        Box middle = things[sorted[ids.Length / 2]];
        Box low = wide ? box with { X1 = middle.MidX } : box with { Y1 = middle.MidY };
        Box high = wide ? box with { X0 = middle.MidX } : box with { Y0 = middle.MidY };
        int[] lows = [.. ids.Where(i => low.Touches(things[i]))], highs = [.. ids.Where(i => high.Touches(things[i]))];
        if (lows.Length == ids.Length || highs.Length == ids.Length || lows.Length + highs.Length > ids.Length * 3 / 2) return node;   // 分けても、ほとんど減らない
        node.Items = [];
        node.Kids = [KdAll(things, lows, low, max), KdAll(things, highs, high, max)];
        return node;
    }

    // ---- あとから 1 つ足す（点）。線はそのままで、あふれた箱だけを分ける ----

    public static void AddToQuad(Node node, Box[] things, int i, int max)
    {
        while (node.Kids.Count > 0)
        {
            Box part = node.Box.Quarters().First(p => p.Holds(things[i]));
            Node? kid = node.Kids.Find(k => k.Box == part);
            if (kid == null) node.Kids.Add(kid = new Node(part));
            node = kid;
        }
        node.Items.Add(i);
        if (node.Items.Count > max) Replace(node, Quad(things, [.. node.Items], node.Box, max, b => b.Quarters()));
    }

    public static void AddToKd(Node node, Box[] things, int i, int max)
    {
        while (node.Kids.Count > 0) node = node.Kids[0].Box.Holds(things[i]) ? node.Kids[0] : node.Kids[1];
        node.Items.Add(i);
        if (node.Items.Count > max) Replace(node, Kd(things, [.. node.Items], node.Box, max));
    }

    static void Replace(Node node, Node made) => (node.Kids, node.Items) = (made.Kids, made.Items);

    // ものが動いたあと、まとまりはそのままで、箱の大きさだけを直す（BVH と R 木）
    public static Box Refit(Node node, Box[] things) =>
        node.Box = Box.Around([.. node.Kids.Select(k => Refit(k, things)), .. node.Items.Select(i => things[i])]);
}
