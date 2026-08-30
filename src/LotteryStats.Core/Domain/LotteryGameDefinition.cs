namespace LotteryStats.Core.Domain;

/// <summary>
/// Describes the fixed rules of a lottery game for "jogo simples" (minimum bet size).
/// </summary>
/// <param name="Name">Display name, e.g. "Mega-Sena".</param>
/// <param name="TotalNumbers">Highest number in the game's universe (60 for Mega-Sena, 25 for Lotofácil).</param>
/// <param name="DrawSize">How many numbers are drawn / bet in a "jogo simples" (6 for Mega-Sena, 15 for Lotofácil).</param>
/// <param name="GridColumns">Approximate columns of the physical betting slip, used only as a diversity heuristic.</param>
/// <param name="GridRows">Approximate rows of the physical betting slip, used only as a diversity heuristic.</param>
public sealed record LotteryGameDefinition(
    string Name,
    int TotalNumbers,
    int DrawSize,
    int GridColumns,
    int GridRows,
    int[] PrizeTiers)
{
    /// <summary>
    /// Maps a number to (row, column) on an approximate grid layout of the betting slip.
    /// This is a modeling heuristic for spreading picks across the slip, not a certified
    /// reproduction of Caixa's official volante layout.
    /// </summary>
    public (int Row, int Column) GridPosition(int number)
    {
        var zeroBased = number - 1;
        var row = zeroBased / GridColumns;
        var column = zeroBased % GridColumns;
        return (row, column);
    }
}

public static class LotteryGames
{
    public static readonly LotteryGameDefinition MegaSena =
        new("Mega-Sena", TotalNumbers: 60, DrawSize: 6, GridColumns: 6, GridRows: 10, PrizeTiers: [4, 5, 6]);

    public static readonly LotteryGameDefinition Lotofacil =
        new("Lotofácil", TotalNumbers: 25, DrawSize: 15, GridColumns: 5, GridRows: 5, PrizeTiers: [11, 12, 13, 14, 15]);
}
