using LotteryStats.Core.Backtesting;
using LotteryStats.Core.Domain;
using LotteryStats.Core.Generation;

namespace LotteryStats.Core.Tests;

/// <summary>A stub strategy that records exactly which contests were visible in its history window.</summary>
file sealed class RecordingStrategy : IGameGenerationStrategy
{
    public List<int[]> SeenWindows { get; } = [];
    public string Name => "Recording";

    public GenerationResult Generate(GenerationContext context)
    {
        SeenWindows.Add(context.HistoryWindow.Draws.Select(d => d.Concurso).ToArray());
        var game = RandomGameGenerator.Generate(context.Game, context.Rng);
        return new GenerationResult(game, Success: true, AttemptsUsed: 1);
    }
}

public class BacktestRunnerTests
{
    private static DrawHistory BuildHistory(int count)
    {
        var rng = new Random(42);
        var draws = Enumerable.Range(1, count)
            .Select(i => new Draw(i, new DateOnly(2020, 1, 1).AddDays(i), RandomGameGenerator.Generate(LotteryGames.MegaSena, rng)));
        return new DrawHistory(draws);
    }

    [Fact]
    public void Run_NeverExposesTargetOrFutureContestsToTheStrategy()
    {
        var history = BuildHistory(40);
        var strategy = new RecordingStrategy();
        var parameters = new GenerationParameters { MaxAttempts = 1 };

        var report = BacktestRunner.Run(LotteryGames.MegaSena, history, strategy, parameters, windowSize: 10, new Random(1));

        Assert.Equal(30, report.Contests.Count);
        for (var i = 0; i < strategy.SeenWindows.Count; i++)
        {
            var testedConcurso = report.Contests[i].Concurso;
            Assert.All(strategy.SeenWindows[i], seenConcurso => Assert.True(seenConcurso < testedConcurso));
        }
    }

    [Fact]
    public void Run_OnlyTestsContestsWithAFullWindow()
    {
        var history = BuildHistory(40);
        var strategy = new RecordingStrategy();
        var parameters = new GenerationParameters { MaxAttempts = 1 };

        var report = BacktestRunner.Run(LotteryGames.MegaSena, history, strategy, parameters, windowSize: 15, new Random(1));

        Assert.Equal(25, report.Contests.Count);
        Assert.Equal(16, report.Contests.First().Concurso);
        Assert.Equal(40, report.Contests.Last().Concurso);
    }
}
