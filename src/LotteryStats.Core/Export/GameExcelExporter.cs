using ClosedXML.Excel;
using LotteryStats.Core.Domain;

namespace LotteryStats.Core.Export;

/// <summary>
/// Method 12: writes a list of simple games to an .xlsx file, one game per row
/// (columns Numero1..NumeroDrawSize).
/// </summary>
public static class GameExcelExporter
{
    public const string SheetName = "Jogos";

    public static void Export(IReadOnlyList<int[]> games, string filePath, LotteryGameDefinition game)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add(SheetName);

        for (var col = 0; col < game.DrawSize; col++)
            worksheet.Cell(1, col + 1).Value = $"Numero{col + 1}";

        for (var row = 0; row < games.Count; row++)
        {
            var numbers = games[row];
            for (var col = 0; col < numbers.Length; col++)
                worksheet.Cell(row + 2, col + 1).Value = numbers[col];
        }

        worksheet.Columns().AdjustToContents();
        workbook.SaveAs(filePath);
    }
}
