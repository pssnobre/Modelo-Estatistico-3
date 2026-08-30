using LotteryStats.Core.Checking;
using LotteryStats.Core.Domain;

namespace LotteryStats.Core.Tests;

public class ResultCheckerTests
{
    [Fact]
    public void Check_CountsHitsCorrectlyPerGame()
    {
        var result = new Draw(1, new DateOnly(2024, 1, 1), [1, 2, 3, 4, 5, 6]);
        var games = new[]
        {
            new[] { 1, 2, 3, 10, 20, 30 },
            new[] { 1, 2, 3, 4, 5, 6 },
            new[] { 7, 8, 9, 10, 11, 12 },
        };

        var report = ResultChecker.Check(result, games);

        Assert.Equal(3, report.Games[0].HitCount);
        Assert.Equal([1, 2, 3], report.Games[0].Hits);
        Assert.Equal(6, report.Games[1].HitCount);
        Assert.Equal(0, report.Games[2].HitCount);
    }

    [Fact]
    public void HitDistribution_GroupsGamesByHitCountDescending()
    {
        var result = new Draw(1, new DateOnly(2024, 1, 1), [1, 2, 3, 4, 5, 6]);
        var games = new[]
        {
            new[] { 1, 2, 3, 4, 5, 6 },
            new[] { 1, 2, 3, 4, 5, 60 },
            new[] { 7, 8, 9, 10, 11, 12 },
        };

        var report = ResultChecker.Check(result, games);

        var distribution = report.HitDistribution.ToDictionary(d => d.HitCount, d => d.GameCount);
        Assert.Equal(1, distribution[6]);
        Assert.Equal(1, distribution[5]);
        Assert.Equal(1, distribution[0]);
    }
}
