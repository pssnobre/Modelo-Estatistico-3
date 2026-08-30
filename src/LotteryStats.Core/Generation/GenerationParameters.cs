using LotteryStats.Core.Domain;

namespace LotteryStats.Core.Generation;

/// <summary>An inclusive [Min, Max] range constraint. Ranges are always optional (null = unconstrained).</summary>
public readonly record struct IntRange(int Min, int Max)
{
    public bool Contains(int value) => value >= Min && value <= Max;

    /// <summary>Distance from value to the nearest bound of the range (0 if inside).</summary>
    public int DistanceTo(int value) => value < Min ? Min - value : value > Max ? value - Max : 0;
}

/// <summary>
/// Soft/hard criteria used by balanced-game strategies (method 7) to shape a "jogo simples":
/// parity, high/low split, sum, consecutive runs, repeats from the previous draw, hot/cold
/// inclusion and grid (row/column) dispersion on the betting slip.
///
/// Every range is optional; a null range means "no constraint on that criterion".
/// </summary>
public sealed record GenerationParameters
{
    public IntRange? SumRange { get; init; }
    public IntRange? EvenCountRange { get; init; }
    public IntRange? LowCountRange { get; init; }
    public int? MaxConsecutiveRun { get; init; }
    public IntRange? RepeatedFromPreviousRange { get; init; }

    /// <summary>How many of the most recent draws in the supplied history window define "hot"/"cold".</summary>
    public int HotColdWindowSize { get; init; } = 10;

    /// <summary>How many of the most/least frequent numbers in that window count as "hot"/"cold".</summary>
    public int HotColdTopN { get; init; } = 10;

    public IntRange? HotNumbersRange { get; init; }
    public IntRange? ColdNumbersRange { get; init; }

    public int? MaxPerGridRow { get; init; }
    public int? MaxPerGridColumn { get; init; }

    /// <summary>Hard cap on generation attempts so strategies never loop indefinitely.</summary>
    public int MaxAttempts { get; init; } = 2000;

    /// <summary>
    /// Reasonable, non-authoritative defaults centered on what "typical" draws look like
    /// (roughly balanced parity and high/low split, sum near the statistical middle,
    /// short consecutive runs, a handful of hot numbers). Intended as a sensible starting
    /// point to tune, not a claim about what wins.
    /// </summary>
    public static GenerationParameters Default(LotteryGameDefinition game)
    {
        var half = game.DrawSize / 2;
        var totalSum = game.TotalNumbers * (game.TotalNumbers + 1) / 2;
        var averageSum = (double)totalSum / game.TotalNumbers * game.DrawSize;
        var sumSpread = (int)(averageSum * 0.20);

        return new GenerationParameters
        {
            SumRange = new IntRange((int)(averageSum - sumSpread), (int)(averageSum + sumSpread)),
            EvenCountRange = new IntRange(Math.Max(0, half - 2), Math.Min(game.DrawSize, half + 2)),
            LowCountRange = new IntRange(Math.Max(0, half - 2), Math.Min(game.DrawSize, half + 2)),
            MaxConsecutiveRun = 3,
            RepeatedFromPreviousRange = new IntRange(0, Math.Max(1, game.DrawSize / 3)),
            HotColdWindowSize = 10,
            HotColdTopN = Math.Max(1, game.TotalNumbers / 4),
            HotNumbersRange = new IntRange(0, game.DrawSize),
            ColdNumbersRange = new IntRange(0, game.DrawSize),
            MaxPerGridRow = null,
            MaxPerGridColumn = null,
            MaxAttempts = 2000,
        };
    }
}
