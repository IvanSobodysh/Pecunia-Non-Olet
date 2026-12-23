namespace Pecunia.Core
{
    public sealed class SeededRng
    {
        readonly System.Random random;

        public SeededRng(int seed)
        {
            random = new System.Random(seed);
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            return random.Next(minInclusive, maxExclusive);
        }

        public int NextIndex(int count)
        {
            return random.Next(count);
        }

        public float NextFloat()
        {
            return (float)random.NextDouble();
        }
    }
}
