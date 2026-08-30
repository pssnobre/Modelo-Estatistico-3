namespace LotteryStats.Core.Generation;

/// <summary>
/// Weighted sampling without replacement using the Efraimidis-Spirakis algorithm: each item
/// gets a key U^(1/weight) for U ~ Uniform(0,1); taking the top-`count` keys yields a sample
/// without replacement whose inclusion probabilities are proportional to the weights.
/// </summary>
internal static class WeightedSampling
{
    public static int[] SampleWithoutReplacement(IReadOnlyDictionary<int, double> weights, int count, Random rng)
    {
        return weights
            .Select(kv => (Number: kv.Key, Key: Math.Pow(rng.NextDouble(), 1.0 / Math.Max(kv.Value, 1e-9))))
            .OrderByDescending(x => x.Key)
            .Take(count)
            .Select(x => x.Number)
            .OrderBy(n => n)
            .ToArray();
    }
}
