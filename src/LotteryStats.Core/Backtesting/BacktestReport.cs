using LotteryStats.Core.Checking;

namespace LotteryStats.Core.Backtesting;

public sealed record BacktestContestResult(int Concurso, IReadOnlyList<GameCheckResult> Games, bool GenerationSucceeded);

public sealed record BacktestReport(IReadOnlyList<BacktestContestResult> Contests)
{
    /// <summary>Total number of individual games evaluated across every tested contest.</summary>
    public int TotalGamesEvaluated => Contests.Sum(c => c.Games.Count);

    public double AverageHits => Contests.Count == 0
        ? 0
        : Contests.SelectMany(c => c.Games).DefaultIfEmpty().Average(g => g?.HitCount ?? 0);

    public double GenerationSuccessRate => Contests.Count == 0
        ? 0
        : (double)Contests.Count(c => c.GenerationSucceeded) / Contests.Count;

    /// <summary>Number of individual games grouped by hit count, descending by hit count.</summary>
    public IReadOnlyList<(int HitCount, int GameCount)> HitDistribution =>
        Contests
            .SelectMany(c => c.Games)
            .GroupBy(g => g.HitCount)
            .OrderByDescending(g => g.Key)
            .Select(g => (HitCount: g.Key, GameCount: g.Count()))
            .ToList();
}
