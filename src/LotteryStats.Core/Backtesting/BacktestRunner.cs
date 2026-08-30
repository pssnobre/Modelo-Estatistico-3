using LotteryStats.Core.Checking;
using LotteryStats.Core.Domain;
using LotteryStats.Core.Generation;

namespace LotteryStats.Core.Backtesting;

/// <summary>
/// Method 8: replays a balanced-generation strategy across history, one contest at a time,
/// using only draws strictly before the contest being tested.
/// </summary>
public static class BacktestRunner
{
    /// <summary>
    /// Runs the backtest over every contest that has a full window of <paramref name="windowSize"/>
    /// prior draws available (contests before that are skipped, since there isn't enough history
    /// yet to generate from). For each testable contest, the window is <c>fullHistory[i-windowSize..i-1]</c>
    /// — it never includes the tested contest or anything after it, so results cannot leak future data.
    /// </summary>
    /// <param name="testCount">
    /// If set, only the most recent <paramref name="testCount"/> testable contests are run
    /// (still in chronological order, still with a correctly slid window each) instead of the
    /// entire history — useful to keep a quick backtest quick.
    /// </param>
    public static BacktestReport Run(
        LotteryGameDefinition game,
        DrawHistory fullHistory,
        IGameGenerationStrategy strategy,
        GenerationParameters parameters,
        int windowSize,
        Random rng,
        int gamesPerContest = 1,
        int? testCount = null)
    {
        var results = new List<BacktestContestResult>();
        var firstTestIndex = testCount is { } n ? Math.Max(windowSize, fullHistory.Count - n) : windowSize;

        for (var i = firstTestIndex; i < fullHistory.Count; i++)
        {
            var window = fullHistory.GetWindow(i, windowSize);
            var targetDraw = fullHistory[i];

            var generatedGames = new List<int[]>();
            var allSucceeded = true;

            for (var g = 0; g < gamesPerContest; g++)
            {
                var context = new GenerationContext(game, window, parameters, rng);
                var generation = strategy.Generate(context);
                generatedGames.Add(generation.Numbers);
                allSucceeded &= generation.Success;
            }

            var checkReport = ResultChecker.Check(targetDraw, generatedGames);
            results.Add(new BacktestContestResult(targetDraw.Concurso, checkReport.Games, allSucceeded));
        }

        return new BacktestReport(results);
    }
}
