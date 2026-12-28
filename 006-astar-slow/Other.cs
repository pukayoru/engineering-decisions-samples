static class Other
{
    // つながっている所に、同じ番号を付ける。0 は、通れないマス
    public static int[] Regions(Floor floor)
    {
        var region = new int[floor.Count];
        var waiting = new Queue<int>();
        int number = 0;
        for (int first = 0; first < floor.Count; first++)
        {
            if (floor.MsPerCm[first] == 0 || region[first] != 0) continue;
            region[first] = ++number;
            waiting.Enqueue(first);
            while (waiting.TryDequeue(out int cell))
                for (int way = 0; way < 4; way++)
                    if (floor.Next(cell, way) is >= 0 and int next && region[next] == 0)
                    {
                        region[next] = number;
                        waiting.Enqueue(next);
                    }
        }
        return region;
    }

    // 行き先から 1 回だけ、全部の点へ広げる（ダイクストラ）。どこから出ても、数字が減るほうへたどれば着く
    public static int[] TimesToGoal(Floor floor, int goal)
    {
        var time = new int[floor.Count];
        Array.Fill(time, int.MaxValue);
        var queue = new PriorityQueue<int, int>();
        time[goal] = 0;
        queue.Enqueue(goal, 0);
        while (queue.TryDequeue(out int cell, out int soFar))
        {
            if (soFar > time[cell]) continue;
            for (int way = 0; way < 4; way++)
                if (floor.Next(cell, way) is >= 0 and int next && soFar + floor.Step(cell, next) is int arrive && arrive < time[next])
                {
                    time[next] = arrive;
                    queue.Enqueue(next, arrive);
                }
        }
        return time;
    }

    public static int[] Follow(Floor floor, int[] timeToGoal, int start)
    {
        var route = new List<int> { start };
        while (timeToGoal[route[^1]] > 0)
        {
            int here = route[^1];
            for (int way = 0; way < 4; way++)
                if (floor.Next(here, way) is >= 0 and int next && timeToGoal[next] + floor.Step(here, next) == timeToGoal[here])
                {
                    route.Add(next);
                    break;
                }
        }
        return [.. route];
    }

    // 答え合わせ用。候補も順番も使わず、数字が変わらなくなるまで、全部のマスを何度でも見直す
    public static int[] SweepUntilStill(Floor floor, int start)
    {
        var time = new int[floor.Count];
        Array.Fill(time, int.MaxValue);
        time[start] = 0;
        for (bool changed = true; changed;)
        {
            changed = false;
            for (int cell = 0; cell < floor.Count; cell++)
                for (int way = 0; way < 4; way++)
                    if (floor.MsPerCm[cell] > 0 && floor.Next(cell, way) is >= 0 and int next && time[next] != int.MaxValue
                        && time[next] + floor.Step(next, cell) < time[cell])
                    {
                        time[cell] = time[next] + floor.Step(next, cell);
                        changed = true;
                    }
        }
        return time;
    }

    // 調べ終えた印を持たない作り。orEqual が true だと、「前より早い」ではなく「前と同じか早い」で候補に入れてしまう。
    // goal が -1 なら、行ける所を全部調べる。times を渡すと、点ごとに何回調べたかを数える
    public static (int Milliseconds, long Looked) NoMarks(Floor floor, int start, int goal, bool orEqual, long giveUp = long.MaxValue, int[]? times = null)
    {
        var best = new int[floor.Count];
        Array.Fill(best, int.MaxValue);
        var open = new PriorityQueue<(int Cell, int Soonest), int>();
        best[start] = 0;
        open.Enqueue((start, 0), 0);
        long looked = 0;
        while (open.TryDequeue(out var now, out _))
        {
            if (now.Soonest > best[now.Cell]) continue;                 // もっと早い行き方が見つかった、古い候補
            if (++looked >= giveUp) return (-1, looked);
            if (times != null) times[now.Cell]++;
            if (now.Cell == goal) return (now.Soonest, looked);
            for (int way = 0; way < 4; way++)
            {
                int next = floor.Next(now.Cell, way);
                if (next < 0) continue;
                int arrive = now.Soonest + floor.Step(now.Cell, next);
                if (orEqual ? arrive <= best[next] : arrive < best[next])   // ★ この 1 文字
                {
                    best[next] = arrive;
                    open.Enqueue((next, arrive), arrive + (goal < 0 ? 0 : floor.Rest(next, goal)));
                }
            }
        }
        return (-1, looked);
    }

    // いちばん早い道が、何通りあるか。大きくなるので、おおよその数
    public static double EqualWays(Floor floor, int start, int goal)
    {
        int[] time = TimesToGoal(floor, goal);
        var ways = new double[floor.Count];
        ways[goal] = 1;
        foreach (int cell in Enumerable.Range(0, floor.Count).Where(c => time[c] is > 0 and < int.MaxValue).OrderBy(c => time[c]))
            for (int way = 0; way < 4; way++)
                if (floor.Next(cell, way) is >= 0 and int next && time[next] + floor.Step(cell, next) == time[cell])
                    ways[cell] += ways[next];
        return ways[start];
    }

    // くじで作る、小さい地図。通れないマスの割合を blocked で決める。進む時間も 3 通りからくじで選ぶ
    public static Floor RandomFloor(int seed, int columns, int rows, double blocked, bool sameSpeed = false)
    {
        var random = new Random(seed);
        var cells = new byte[columns * rows];
        for (int i = 0; i < cells.Length; i++)
            cells[i] = random.NextDouble() < blocked ? (byte)0 : sameSpeed ? (byte)5 : (byte)(random.Next(3) switch { 0 => 5, 1 => 10, _ => 30 });
        cells[0] = cells[^1] = 5;
        return new(columns, rows, 20, cells);
    }

    // 見積もりを重くすると、かえって多く調べる地図。0.2 m のマスで、60 m × 12 m。
    //   下の 4 行は、速く進める通路。その上は、ふつうの速さの広い作業場で、右は壁の行き止まり。
    //   作業場の出口は、左下だけ。行き先は、壁の向こう（右端）で、通路からしか行けない
    public static (Floor Floor, int Start, int Goal) DeadEndHall()
    {
        const int columns = 300, rows = 60, lane = 4, side = 5;
        var cells = new byte[columns * rows];
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < columns; x++)
            {
                bool right = x >= columns - side + 1, rightWall = x == columns - side;
                bool laneWall = y == lane && x >= 4 && !right;
                cells[y * columns + x] = y < lane || right ? (byte)5 : laneWall || rightWall ? (byte)0 : (byte)10;
            }
        return (new(columns, rows, 20, cells), 15 * columns + 2, 40 * columns + columns - 2);
    }

    public static int Cost(Floor floor, int[] route)
    {
        int sum = 0;
        for (int i = 1; i < route.Length; i++)
        {
            if (!Enumerable.Range(0, 4).Any(way => floor.Next(route[i - 1], way) == route[i])) return -1;
            sum += floor.Step(route[i - 1], route[i]);
        }
        return sum;
    }
}
