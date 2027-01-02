using System.Diagnostics;

static class Clock
{
    static long sink;                      // 答えを使わないと、計算ごと消されることがある

    public static double Once(Func<long> work)
    {
        long from = Stopwatch.GetTimestamp();
        sink += work();
        return Stopwatch.GetElapsedTime(from).TotalMilliseconds;
    }

    // 中央値（ミリ秒）。はじめの 1 回は捨てる
    public static double Median(int runs, Func<long> work)
    {
        Once(work);
        return Enumerable.Range(0, runs).Select(_ => Once(work)).Order().ElementAt(runs / 2);
    }
}
