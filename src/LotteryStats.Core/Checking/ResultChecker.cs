using LotteryStats.Core.Domain;

namespace LotteryStats.Core.Checking;

public sealed record GameCheckResult(int[] Game, int[] Hits)
{
    public int HitCount => Hits.Length;
}

public sealed record CheckReport(Draw Result, IReadOnlyList<GameCheckResult> Games)
{
    /// <summary>Number of games grouped by hit count, descending by hit count.</summary>
    public IReadOnlyList<(int HitCount, int GameCount)> HitDistribution =>
        Games
            .GroupBy(g => g.HitCount)
            .OrderByDescending(g => g.Key)
            .Select(g => (HitCount: g.Key, GameCount: g.Count()))
            .ToList();

    public double AverageHits => Games.Count == 0 ? 0 : Games.Average(g => g.HitCount);
}

/// <summary>
/// Method 2: checks one or more games against a drawn result.
/// </summary>
public static class ResultChecker
{
    public static CheckReport Check(Draw result, IReadOnlyList<int[]> games)
    {
        var resultSet = result.Numbers.ToHashSet();

        var checkedGames = games
            .Select(game => new GameCheckResult(
                game,
                game.Where(resultSet.Contains).OrderBy(n => n).ToArray()))
            .ToList();

        return new CheckReport(result, checkedGames);
    }
}
