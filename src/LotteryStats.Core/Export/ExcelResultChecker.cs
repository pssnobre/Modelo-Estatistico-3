using ClosedXML.Excel;
using LotteryStats.Core.Checking;
using LotteryStats.Core.Domain;

namespace LotteryStats.Core.Export;

/// <summary>
/// Method 13: reads games from a spreadsheet exported by <see cref="GameExcelExporter"/> and
/// checks them against a drawn result, reusing <see cref="ResultChecker"/>. Optionally appends
/// a "Conferencia" sheet with per-game hit counts to the same file.
/// </summary>
public static class ExcelResultChecker
{
    public const string ReportSheetName = "Conferencia";

    public static CheckReport CheckFromFile(string gamesFilePath, Draw result, bool writeReportSheet = true)
    {
        var games = GameExcelReader.Read(gamesFilePath);
        var report = ResultChecker.Check(result, games);

        if (writeReportSheet)
            AppendReportSheet(gamesFilePath, report);

        return report;
    }

    private static void AppendReportSheet(string filePath, CheckReport report)
    {
        using var workbook = new XLWorkbook(filePath);

        if (workbook.Worksheets.TryGetWorksheet(ReportSheetName, out var existing))
            existing.Delete();

        var sheet = workbook.Worksheets.Add(ReportSheetName);
        sheet.Cell(1, 1).Value = "Jogo";
        sheet.Cell(1, 2).Value = "Acertos";
        sheet.Cell(1, 3).Value = "Dezenas Acertadas";

        for (var i = 0; i < report.Games.Count; i++)
        {
            var game = report.Games[i];
            sheet.Cell(i + 2, 1).Value = string.Join("-", game.Game);
            sheet.Cell(i + 2, 2).Value = game.HitCount;
            sheet.Cell(i + 2, 3).Value = string.Join("-", game.Hits);
        }

        sheet.Columns().AdjustToContents();
        workbook.Save();
    }
}
