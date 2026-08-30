namespace LotteryStats.Core.History;

/// <summary>
/// Describes which column headers to look for when reading an official Caixa results
/// spreadsheet. Reading by header name (rather than fixed column position) keeps the
/// loader robust if Caixa reorders or inserts columns.
/// </summary>
/// <param name="ConcursoColumn">Header of the contest-number column.</param>
/// <param name="DateColumn">Header of the draw-date column.</param>
/// <param name="BallColumnPrefix">Prefix shared by all ball columns, e.g. "Bola".</param>
/// <param name="BallCount">How many ball columns to read (BallColumnPrefix + 1..BallCount).</param>
public sealed record SpreadsheetSchema(
    string ConcursoColumn,
    string DateColumn,
    string BallColumnPrefix,
    int BallCount)
{
    public static readonly SpreadsheetSchema MegaSena = new(
        ConcursoColumn: "Concurso",
        DateColumn: "Data do Sorteio",
        BallColumnPrefix: "Bola",
        BallCount: 6);

    public static readonly SpreadsheetSchema Lotofacil = new(
        ConcursoColumn: "Concurso",
        DateColumn: "Data Sorteio",
        BallColumnPrefix: "Bola",
        BallCount: 15);
}
