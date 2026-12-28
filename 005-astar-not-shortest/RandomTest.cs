// 動画に出したテスト。小さい地図をくじで作り、A* の答えを、ものさしと比べる
static class RandomTest
{
    public static void Run()
    {
        foreach (int speed in new[] { 10, 5 })
            Console.WriteLine($"1 m に {speed / 10.0:F1} 秒で見積もる A*: {Compare(1000, speed)}");
    }

    static string Compare(int maps, int speed)
    {
        for (int seed = 1; seed <= maps; seed++)
        {
            var grid = Grid.Small(seed, 5, 10, 30);         // 速い所、ふつう、遅い所を、必ず混ぜる
            var roads = grid.Roads();
            var (start, goal) = grid.TwoOpenCells(seed);
            Answer right = Search.Ruler(roads, start, goal), got = Search.AStar(roads, start, goal, grid.Remaining(goal, speed));
            if (got.Time != right.Time) return $"種 {seed} で違う。A* は {got.Time / 1000.0} 秒、ものさしは {right.Time / 1000.0} 秒";
            if (got.Path != null && Search.Add(roads, got.Path) != got.Time) return $"種 {seed} で、道をたどり直した時間と合わない";
        }
        return $"{maps:N0} 枚とも同じ";
    }
}
