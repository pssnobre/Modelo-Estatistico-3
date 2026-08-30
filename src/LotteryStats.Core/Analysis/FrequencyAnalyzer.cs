using LotteryStats.Core.Domain;

namespace LotteryStats.Core.Analysis;

public sealed record NumberFrequency(int Number, int Occurrences);

/// <summary>
/// Methods 5 and 6: hot/cold numbers over a parameterizable window of past draws.
/// </summary>
public static class FrequencyAnalyzer
{
    /// <summary>
    /// Counts occurrences of every number 1..TotalNumbers within the last <paramref name="windowSize"/>
    /// draws of <paramref name="history"/> (numbers never drawn in the window are included with count 0).
    /// </summary>
    public static Dictionary<int, int> GetFrequencies(DrawHistory history, LotteryGameDefinition game, int windowSize)
    {
        var frequencies = Enumerable.Range(1, game.TotalNumbers).ToDictionary(n => n, _ => 0);

        var window = history.Latest(windowSize);
        for (var i = 0; i < window.Count; i++)
        {
            foreach (var number in window[i].Numbers)
                frequencies[number]++;
        }

        return frequencies;
    }

    /// <summary>Most-drawn numbers first.</summary>
    public static IReadOnlyList<NumberFrequency> GetHot(DrawHistory history, LotteryGameDefinition game, int windowSize, int topN)
    {
        var frequencies = GetFrequencies(history, game, windowSize);
        return frequencies
            .OrderByDescending(kv => kv.Value)
            .ThenBy(kv => kv.Key)
            .Take(topN)
            .Select(kv => new NumberFrequency(kv.Key, kv.Value))
            .ToList();
    }

    /// <summary>Least-drawn numbers first (numbers absent from the window come first, with count 0).</summary>
    public static IReadOnlyList<NumberFrequency> GetCold(DrawHistory history, LotteryGameDefinition game, int windowSize, int topN)
    {
        var frequencies = GetFrequencies(history, game, windowSize);
        return frequencies
            .OrderBy(kv => kv.Value)
            .ThenBy(kv => kv.Key)
            .Take(topN)
            .Select(kv => new NumberFrequency(kv.Key, kv.Value))
            .ToList();
    }
}
