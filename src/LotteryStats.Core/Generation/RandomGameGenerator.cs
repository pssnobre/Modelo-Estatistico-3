using LotteryStats.Core.Domain;

namespace LotteryStats.Core.Generation;

/// <summary>
/// Method 1: a plain uniformly-random "jogo simples" (no statistical criteria applied).
/// </summary>
public static class RandomGameGenerator
{
    public static int[] Generate(LotteryGameDefinition game, Random rng)
    {
        // Partial Fisher-Yates over 1..TotalNumbers, taking the first DrawSize entries.
        var pool = Enumerable.Range(1, game.TotalNumbers).ToArray();
        for (var i = 0; i < game.DrawSize; i++)
        {
            var j = rng.Next(i, pool.Length);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }

        var numbers = pool[..game.DrawSize];
        Array.Sort(numbers);
        return numbers;
    }
}
