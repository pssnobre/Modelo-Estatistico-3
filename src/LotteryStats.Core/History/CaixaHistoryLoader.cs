using System.Globalization;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using LotteryStats.Core.Domain;

namespace LotteryStats.Core.History;

/// <summary>
/// Loads a <see cref="DrawHistory"/> from an official Caixa results spreadsheet (.xlsx),
/// as downloaded from loterias.caixa.gov.br for Mega-Sena or Lotofácil.
///
/// Reads with the DocumentFormat.OpenXml SDK directly (not ClosedXML): the real Caixa files
/// only set an explicit row index on the header row and leave it out on every data row, relying
/// on the OOXML-spec fallback of inferring a row's/cell's index from its position when the
/// index attribute is absent. ClosedXML 0.105.1 does not handle that mixed case correctly (it
/// loses the header row entirely), so this loader implements the positional fallback itself.
/// </summary>
public static class CaixaHistoryLoader
{
    public static DrawHistory Load(string path, LotteryGameDefinition game, SpreadsheetSchema schema)
    {
        using var document = SpreadsheetDocument.Open(path, isEditable: false);
        var workbookPart = document.WorkbookPart ?? throw new InvalidOperationException("Planilha sem conteúdo (WorkbookPart ausente).");
        var worksheetPart = workbookPart.WorksheetParts.First();
        var sheetData = worksheetPart.Worksheet.Elements<SheetData>().First();
        var sharedStrings = workbookPart.SharedStringTablePart?.SharedStringTable;

        var rows = sheetData.Elements<Row>().ToList();
        if (rows.Count == 0)
            throw new InvalidOperationException("Planilha vazia.");

        var headerToIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var (index, value) in ReadRowValues(rows[0], sharedStrings))
        {
            var header = value.Trim();
            if (!string.IsNullOrEmpty(header))
                headerToIndex[header] = index;
        }

        var concursoIndex = RequireColumn(headerToIndex, schema.ConcursoColumn);
        var dateIndex = RequireColumn(headerToIndex, schema.DateColumn);
        var ballIndexes = new int[schema.BallCount];
        for (var i = 0; i < schema.BallCount; i++)
            ballIndexes[i] = RequireColumn(headerToIndex, $"{schema.BallColumnPrefix}{i + 1}");

        var draws = new List<Draw>();
        for (var r = 1; r < rows.Count; r++)
        {
            var values = ReadRowValues(rows[r], sharedStrings).ToDictionary(t => t.Index, t => t.Value);

            if (!values.TryGetValue(concursoIndex, out var concursoText) || string.IsNullOrWhiteSpace(concursoText))
                continue;

            var concurso = (int)ParseNumber(concursoText);
            var date = ParseDate(values.GetValueOrDefault(dateIndex, ""));
            var numbers = ballIndexes.Select(i => (int)ParseNumber(values[i])).ToArray();

            draws.Add(new Draw(concurso, date, numbers));
        }

        return new DrawHistory(draws);
    }

    public static DrawHistory LoadMegaSena(string path) =>
        Load(path, LotteryGames.MegaSena, SpreadsheetSchema.MegaSena);

    public static DrawHistory LoadLotofacil(string path) =>
        Load(path, LotteryGames.Lotofacil, SpreadsheetSchema.Lotofacil);

    /// <summary>
    /// Yields (columnIndex, text) for every cell in the row. A cell's column index comes from
    /// its own CellReference when present, otherwise from the running count of cells seen so
    /// far in the row — the same rule the OOXML spec requires consumers to apply.
    /// </summary>
    private static IEnumerable<(int Index, string Value)> ReadRowValues(Row row, SharedStringTable? sharedStrings)
    {
        var nextImplicitIndex = 0;
        foreach (var cell in row.Elements<Cell>())
        {
            var index = cell.CellReference?.Value is { Length: > 0 } reference
                ? ColumnLetterToIndex(reference)
                : nextImplicitIndex;
            nextImplicitIndex = index + 1;

            yield return (index, ResolveCellValue(cell, sharedStrings));
        }
    }

    private static string ResolveCellValue(Cell cell, SharedStringTable? sharedStrings)
    {
        var raw = cell.CellValue?.Text ?? "";
        if (cell.DataType?.Value == CellValues.SharedString && sharedStrings is not null && int.TryParse(raw, out var sharedIndex))
            return sharedStrings.ElementAt(sharedIndex).InnerText;
        return raw;
    }

    private static int ColumnLetterToIndex(string cellReference)
    {
        var index = 0;
        foreach (var ch in cellReference)
        {
            if (!char.IsLetter(ch)) break;
            index = index * 26 + (char.ToUpperInvariant(ch) - 'A' + 1);
        }
        return index - 1;
    }

    private static int RequireColumn(Dictionary<string, int> headerToIndex, string header)
    {
        if (headerToIndex.TryGetValue(header, out var index))
            return index;

        throw new InvalidOperationException(
            $"Coluna '{header}' não encontrada na planilha. Colunas disponíveis: {string.Join(", ", headerToIndex.Keys)}");
    }

    private static double ParseNumber(string text) =>
        double.Parse(text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture);

    /// <summary>
    /// Dates in the real Caixa files are stored as literal "dd/MM/yyyy" text, but a spreadsheet
    /// with an actual Excel date-formatted cell stores it as a numeric day-serial (OA date)
    /// instead; this handles both.
    /// </summary>
    private static DateOnly ParseDate(string text)
    {
        text = text.Trim();
        if (!text.Contains('/') && double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var serial))
            return DateOnly.FromDateTime(DateTime.FromOADate(serial));

        return DateOnly.FromDateTime(DateTime.Parse(text, CultureInfo.GetCultureInfo("pt-BR")));
    }
}
