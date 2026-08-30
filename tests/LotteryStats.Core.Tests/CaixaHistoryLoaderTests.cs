using ClosedXML.Excel;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using LotteryStats.Core.Domain;
using LotteryStats.Core.History;

namespace LotteryStats.Core.Tests;

public class CaixaHistoryLoaderTests
{
    private static string WriteFixture(string[] headers, object[][] rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Sheet1");

        for (var col = 0; col < headers.Length; col++)
            sheet.Cell(1, col + 1).Value = headers[col];

        for (var row = 0; row < rows.Length; row++)
        for (var col = 0; col < rows[row].Length; col++)
            sheet.Cell(row + 2, col + 1).Value = XLCellValue.FromObject(rows[row][col]);

        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.xlsx");
        workbook.SaveAs(path);
        return path;
    }

    [Fact]
    public void Load_ParsesMegaSenaSchemaByHeaderName()
    {
        var path = WriteFixture(
            headers: ["Concurso", "Bola1", "Bola2", "Bola3", "Bola4", "Bola5", "Bola6", "Data do Sorteio", "Observação"],
            rows:
            [
                [1, 4, 8, 15, 16, 23, 42, new DateTime(1996, 3, 11), ""],
                [2, 1, 2, 3, 4, 5, 6, new DateTime(1996, 3, 18), ""],
            ]);

        try
        {
            var history = CaixaHistoryLoader.Load(path, LotteryGames.MegaSena, SpreadsheetSchema.MegaSena);

            Assert.Equal(2, history.Count);
            Assert.Equal(1, history[0].Concurso);
            Assert.Equal([4, 8, 15, 16, 23, 42], history[0].Numbers);
            Assert.Equal(new DateOnly(1996, 3, 11), history[0].Date);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Load_ParsesLotofacilSchemaByHeaderName()
    {
        var headers = new[] { "Concurso", "Data Sorteio" }
            .Concat(Enumerable.Range(1, 15).Select(i => $"Bola{i}"))
            .ToArray();

        var row = new object[] { 100, new DateTime(2024, 5, 1) }
            .Concat(Enumerable.Range(1, 15).Cast<object>())
            .ToArray();

        var path = WriteFixture(headers, [row]);

        try
        {
            var history = CaixaHistoryLoader.Load(path, LotteryGames.Lotofacil, SpreadsheetSchema.Lotofacil);

            Assert.Equal(1, history.Count);
            Assert.Equal(100, history[0].Concurso);
            Assert.Equal(15, history[0].Numbers.Length);
            Assert.Equal(Enumerable.Range(1, 15), history[0].Numbers);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Load_ColumnOrderDoesNotMatterBecauseHeadersAreMatchedByName()
    {
        // Ball columns intentionally out of order, plus an unrelated extra column first.
        var path = WriteFixture(
            headers: ["Observação", "Bola3", "Bola1", "Bola2", "Bola6", "Bola5", "Bola4", "Concurso", "Data do Sorteio"],
            rows: [["", 15, 4, 8, 42, 23, 16, 1, new DateTime(1996, 3, 11)]]);

        try
        {
            var history = CaixaHistoryLoader.Load(path, LotteryGames.MegaSena, SpreadsheetSchema.MegaSena);

            Assert.Equal([4, 8, 15, 16, 23, 42], history[0].Numbers);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>
    /// Regression test for the real Caixa file layout: only the header row carries an explicit
    /// row index; every data row (and every cell within it) omits its index/reference entirely
    /// and relies on the OOXML positional-inference rule. ClosedXML 0.105.1 loses the header row
    /// in this exact layout, which is why the loader talks to DocumentFormat.OpenXml directly.
    /// </summary>
    [Fact]
    public void Load_HandlesRowsAndCellsWithNoExplicitIndexLikeTheRealCaixaFiles()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.xlsx");
        using (var document = SpreadsheetDocument.Create(path, SpreadsheetDocumentType.Workbook))
        {
            var workbookPart = document.AddWorkbookPart();
            workbookPart.Workbook = new Workbook();
            var worksheetPart = workbookPart.AddNewPart<WorksheetPart>();

            var headerRow = new Row { RowIndex = 1 };
            headerRow.Append(
                TextCell("Concurso"), TextCell("Bola1"), TextCell("Bola2"), TextCell("Bola3"),
                TextCell("Bola4"), TextCell("Bola5"), TextCell("Bola6"), TextCell("Data do Sorteio"));

            var dataRow = new Row(); // deliberately no RowIndex
            dataRow.Append(
                TextCell("1"), TextCell("4"), TextCell("8"), TextCell("15"),
                TextCell("16"), TextCell("23"), TextCell("42"), TextCell("11/03/1996"));

            var sheetData = new SheetData();
            sheetData.Append(headerRow, dataRow);
            worksheetPart.Worksheet = new Worksheet(sheetData);

            var sheets = workbookPart.Workbook.AppendChild(new Sheets());
            sheets.Append(new Sheet
            {
                Id = workbookPart.GetIdOfPart(worksheetPart),
                SheetId = 1,
                Name = "Sheet1",
            });
        }

        try
        {
            var history = CaixaHistoryLoader.Load(path, LotteryGames.MegaSena, SpreadsheetSchema.MegaSena);

            Assert.Equal(1, history.Count);
            Assert.Equal(1, history[0].Concurso);
            Assert.Equal([4, 8, 15, 16, 23, 42], history[0].Numbers);
            Assert.Equal(new DateOnly(1996, 3, 11), history[0].Date);
        }
        finally
        {
            File.Delete(path);
        }

        static Cell TextCell(string text) => new(new CellValue(text)) { DataType = CellValues.String };
    }
}
