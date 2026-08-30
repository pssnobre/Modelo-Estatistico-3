using LotteryStats.Core.Domain;
using LotteryStats.Core.Generation;

namespace LotteryStats.Core.Backtesting;

public sealed record BacktestSeriesReport(IReadOnlyList<BacktestReport> Runs)
{
    /// <summary>Total number of individual games evaluated across every run in the series.</summary>
    public int TotalGamesEvaluated => Runs.Sum(r => r.TotalGamesEvaluated);

    public double MeanAverageHits => Runs.Count == 0 ? 0 : Runs.Average(r => r.AverageHits);

    public double StdDevAverageHits
    {
        get
        {
            if (Runs.Count == 0) return 0;
            var mean = MeanAverageHits;
            var variance = Runs.Average(r => Math.Pow(r.AverageHits - mean, 2));
            return Math.Sqrt(variance);
        }
    }

    public double MeanGenerationSuccessRate => Runs.Count == 0 ? 0 : Runs.Average(r => r.GenerationSuccessRate);
}

/// <summary>
/// Method 9: repeats a backtest several times (each run uses its own <see cref="Random"/> seed,
/// since generation is stochastic) and summarizes how the strategy performs on average and how
/// much run-to-run variance there is.
/// </summary>
public static class BacktestSeriesRunner
{
    public static BacktestSeriesReport RunMany(
        LotteryGameDefinition game,
        DrawHistory fullHistory,
        IGameGenerationStrategy strategy,
        GenerationParameters parameters,
        int windowSize,
        int repetitions,
        int? baseSeed = null,
        int gamesPerContest = 1,
        int? testCount = null)
    {
        var runs = new List<BacktestReport>();

        for (var run = 0; run < repetitions; run++)
        {
            var rng = baseSeed is { } seed ? new Random(seed + run) : new Random();
            var report = BacktestRunner.Run(game, fullHistory, strategy, parameters, windowSize, rng, gamesPerContest, testCount);
            runs.Add(report);
        }

        return new BacktestSeriesReport(runs);
    }
}
