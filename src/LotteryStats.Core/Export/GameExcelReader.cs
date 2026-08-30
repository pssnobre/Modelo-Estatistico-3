using ClosedXML.Excel;

namespace LotteryStats.Core.Export;

/// <summary>Reads back games exported by <see cref="GameExcelExporter"/> (one row per game).</summary>
public static class GameExcelReader
{
    public static IReadOnlyList<int[]> Read(string filePath)
    {
        using var workbook = new XLWorkbook(filePath);
        var worksheet = workbook.Worksheet(GameExcelExporter.SheetName);

        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;
        var lastColumn = worksheet.Row(1).LastCellUsed()?.Address.ColumnNumber ?? 0;

        var games = new List<int[]>();
        for (var row = 2; row <= lastRow; row++)
        {
            if (worksheet.Cell(row, 1).IsEmpty())
                continue;

            var numbers = new List<int>();
            for (var col = 1; col <= lastColumn; col++)
            {
                var cell = worksheet.Cell(row, col);
                if (!cell.IsEmpty())
                    numbers.Add((int)cell.GetValue<double>());
            }

            games.Add(numbers.OrderBy(n => n).ToArray());
        }

        return games;
    }
}
