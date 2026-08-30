using LotteryStats.Core.Analysis;
using LotteryStats.Core.Domain;

namespace LotteryStats.Core.Tests;

public class FrequencyAnalyzerTests
{
    private static DrawHistory BuildKnownHistory()
    {
        // Number 1 appears in every draw (hottest); number 60 never appears (coldest).
        var draws = new[]
        {
            new Draw(1, new DateOnly(2024, 1, 1), [1, 2, 3, 4, 5, 6]),
            new Draw(2, new DateOnly(2024, 1, 2), [1, 2, 3, 4, 5, 7]),
            new Draw(3, new DateOnly(2024, 1, 3), [1, 2, 3, 4, 5, 8]),
        };
        return new DrawHistory(draws);
    }

    [Fact]
    public void GetFrequencies_CountsOccurrencesIncludingZerosForAbsentNumbers()
    {
        var history = BuildKnownHistory();

        var frequencies = FrequencyAnalyzer.GetFrequencies(history, LotteryGames.MegaSena, windowSize: 3);

        Assert.Equal(3, frequencies[1]);
        Assert.Equal(0, frequencies[60]);
        Assert.Equal(60, frequencies.Count);
    }

    [Fact]
    public void GetHot_ReturnsMostFrequentFirst()
    {
        var history = BuildKnownHistory();

        var hot = FrequencyAnalyzer.GetHot(history, LotteryGames.MegaSena, windowSize: 3, topN: 5);

        Assert.Equal(1, hot[0].Number);
        Assert.Equal(3, hot[0].Occurrences);
    }

    [Fact]
    public void GetCold_ReturnsLeastFrequentFirstIncludingNeverDrawnNumbers()
    {
        var history = BuildKnownHistory();

        var cold = FrequencyAnalyzer.GetCold(history, LotteryGames.MegaSena, windowSize: 3, topN: 5);

        Assert.Equal(0, cold[0].Occurrences);
        Assert.DoesNotContain(cold, c => c.Number == 1);
    }
}
