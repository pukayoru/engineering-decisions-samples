// 町のほかに使う地図と、動く人
public static class Maps
{
    public const float Notify = 50;        // 「近くにいる」と知らせる距離（m）
    public static Point[] ShopPlaces() => [.. Town.Shops().Select(s => new Point(s.X, s.Y))];
    public static Point[] People(int count, bool clustered = true) => Town.Points(count, clustered, seed: 3);
    // 店を探す人のいる所。clustered なら、駅のまわりに多い
    public static Point[] Askers(int count, bool clustered) => Town.Points(count, clustered, seed: 4);

    // 広い地図。店は町に集まり、町の大きさはふぞろい。Alone は、町の外にぽつんとある店の割合
    public record Wide(string Name, float SideKm = 1000, int Towns = 300, float SpreadKm = 1.5f, double Alone = 0.05, double Skew = 3, int Count = 100_000)
    {
        public float Side => SideKm * 1000;

        public Point[] Points() => Points(Count, seed: 6);

        public Point[] Points(int count, int seed)
        {
            var place = new Random(5);
            var towns = Enumerable.Range(0, Towns).Select(_ => (X: place.NextDouble() * Side, Y: place.NextDouble() * Side)).ToArray();
            var random = new Random(seed);
            var points = new Point[count];
            for (int i = 0; i < count; i++)
            {
                float x, y;
                do
                {
                    bool alone = random.NextDouble() < Alone;
                    var town = towns[(int)(Towns * Math.Pow(random.NextDouble(), Skew))];
                    x = (float)(alone ? random.NextDouble() * Side : town.X + Bell(random) * SpreadKm * 1000);
                    y = (float)(alone ? random.NextDouble() * Side : town.Y + Bell(random) * SpreadKm * 1000);
                } while (x < 0 || y < 0 || x >= Side || y >= Side);
                points[i] = new Point(x, y);
            }
            return points;
        }

        // 地図の全体から、かたよりなく選んだ場所
        public Point[] Anywhere(int count)
        {
            var random = new Random(8);
            return [.. Enumerable.Range(0, count).Select(_ => new Point(random.NextSingle() * Side, random.NextSingle() * Side))];
        }
    }

    static double Bell(Random random) =>
        Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());

    // 1 秒に 1.4 m 歩く人。1/60 秒ごとに、少しずつ動かす。町の端に来たら、向きを変える
    public sealed class Walkers
    {
        const double Step = 1.4 / 60;
        public readonly Point[] Now;
        readonly double[] angle;

        public Walkers(int count, bool clustered = true)
        {
            Now = People(count, clustered);
            var random = new Random(9);
            angle = [.. Now.Select(_ => random.NextDouble() * 2 * Math.PI)];
        }

        public void Move()
        {
            for (int i = 0; i < Now.Length; i++)
            {
                float x = (float)(Now[i].X + Math.Cos(angle[i]) * Step), y = (float)(Now[i].Y + Math.Sin(angle[i]) * Step);
                if (x < 0 || y < 0 || x >= Town.Size || y >= Town.Size) angle[i] += Math.PI / 2;
                else Now[i] = new Point(x, y);
            }
        }
    }
}
