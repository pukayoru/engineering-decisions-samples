// 探した順の記録。What は「開けた」「見た」「捨てた」。Thing は、見たものの番号（一覧の何番目か）。Meters は、そこまでの距離
public record Step(string What, Node Box, int Thing, double Meters, bool Best);

// いちばん近い 1 つを探す。どの木でも、同じコード
public class Search(Box[] things)
{
    public List<Step>? Log;                     // 絵と説明のための記録。ふだんは null
    public Spot Here;
    public int Found = -1;
    public float Best = float.MaxValue;         // いま見つけた中で、いちばん近い距離（の 2 乗）
    public int Opened, Compared, Looked;        // 開けた箱、距離を比べた箱、距離を測ったもの

    public Search Near(Node tree, Spot here)
    {
        (Here, Found, Best, Opened, Compared, Looked) = (here, -1, float.MaxValue, 0, 0, 0);
        Open(tree);
        return this;
    }

    // 動画の画面に出したもの。数を数える行と、記録する行は省いた
    void Open(Node box)
    {
        Opened++;
        Log?.Add(new("開けた", box, -1, Math.Sqrt(box.Box.From(Here)), false));
        foreach (int i in box.Items)
        {
            Looked++;
            float far = things[i].From(Here);
            Log?.Add(new("見た", box, i, Math.Sqrt(far), far < Best));
            if (far < Best) (Best, Found) = (far, i);
        }
        Compared += box.Kids.Count;
        foreach (Node kid in box.Kids.OrderBy(k => k.Box.From(Here)))   // 近い箱から
        {
            if (kid.Box.From(Here) < Best) Open(kid);                   // 見つけた店より遠い箱は、開けない
            else Log?.Add(new("捨てた", kid, -1, Math.Sqrt(kid.Box.From(Here)), false));
        }
    }

    // 範囲に入るものを全部。範囲と重ならない箱は、開けない
    public List<int> Inside(Node tree, Box area)
    {
        (Opened, Compared, Looked) = (0, 0, 0);
        var found = new List<int>();
        Visit(tree);
        return found;

        void Visit(Node box)
        {
            Opened++;
            Looked += box.Items.Count;
            found.AddRange(box.Items.Where(i => area.Touches(things[i])));
            Compared += box.Kids.Count;
            foreach (Node kid in box.Kids) if (area.Touches(kid.Box)) Visit(kid);
        }
    }
}

// 時間を測るための、同じ探し方。並べ替えで新しいメモリーを使わない
public class FastSearch(Box[] things)
{
    Spot here;
    int found;
    float best;

    public int Near(Node tree, Spot spot)
    {
        (here, found, best) = (spot, -1, float.MaxValue);
        Open(tree);
        return found;
    }

    void Open(Node box)
    {
        foreach (int i in box.Items)
        {
            float far = things[i].From(here);
            if (far < best) (best, found) = (far, i);
        }
        int count = box.Kids.Count;
        if (count == 0) return;
        Span<float> far2 = stackalloc float[count];
        Span<int> order = stackalloc int[count];
        for (int k = 0; k < count; k++)
        {
            float far = box.Kids[k].Box.From(here);
            int at = k;
            for (; at > 0 && far2[at - 1] > far; at--) (far2[at], order[at]) = (far2[at - 1], order[at - 1]);
            (far2[at], order[at]) = (far, k);
        }
        for (int k = 0; k < count && far2[k] < best; k++) Open(box.Kids[order[k]]);
    }
}
