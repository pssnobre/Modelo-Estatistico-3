using LotteryStats.Core.Domain;

namespace LotteryStats.Core.Tests;

public class DrawHistoryWindowTests
{
    private static DrawHistory BuildHistory(int count)
    {
        var draws = Enumerable.Range(1, count)
            .Select(i => new Draw(i, new DateOnly(2020, 1, 1).AddDays(i), [i % 60 + 1]));
        return new DrawHistory(draws);
    }

    [Fact]
    public void GetWindow_NeverIncludesTargetOrFutureContests()
    {
        var history = BuildHistory(50);

        for (var targetIndex = 0; targetIndex <= history.Count; targetIndex++)
        {
            var window = history.GetWindow(targetIndex, windowSize: 10);

            foreach (var draw in window.Draws)
                Assert.True(draw.Concurso <= targetIndex, $"window for target index {targetIndex} leaked concurso {draw.Concurso}");
        }
    }

    [Fact]
    public void GetWindow_ReturnsExactlyWindowSizeWhenEnoughHistoryExists()
    {
        var history = BuildHistory(50);

        var window = history.GetWindow(targetIndex: 30, windowSize: 10);

        Assert.Equal(10, window.Count);
        Assert.Equal(21, window.Draws.First().Concurso);
        Assert.Equal(30, window.Draws.Last().Concurso);
    }

    [Fact]
    public void GetWindow_ReturnsWhateverIsAvailableWhenHistoryIsShorterThanWindow()
    {
        var history = BuildHistory(5);

        var window = history.GetWindow(targetIndex: 3, windowSize: 10);

        Assert.Equal(3, window.Count);
        Assert.Equal(1, window.Draws.First().Concurso);
        Assert.Equal(3, window.Draws.Last().Concurso);
    }

    [Fact]
    public void GetWindow_AtStartOfHistoryIsEmpty()
    {
        var history = BuildHistory(50);

        var window = history.GetWindow(targetIndex: 0, windowSize: 10);

        Assert.Equal(0, window.Count);
    }
}
