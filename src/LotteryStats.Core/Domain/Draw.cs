namespace LotteryStats.Core.Domain;

/// <summary>
/// A single historical draw ("concurso"): the contest number, its date, and the numbers drawn.
/// </summary>
public sealed record Draw(int Concurso, DateOnly Date, int[] Numbers)
{
    /// <summary>Numbers drawn, always sorted ascending.</summary>
    public int[] Numbers { get; } = Numbers.OrderBy(n => n).ToArray();
}
