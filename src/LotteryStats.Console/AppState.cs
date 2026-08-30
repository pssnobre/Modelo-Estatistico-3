using LotteryStats.Core.Domain;

namespace LotteryStats.Console;

/// <summary>Session state for the console app: selected game, loaded histories and a scratch workspace of generated games.</summary>
internal sealed class AppState
{
    public LotteryGameDefinition CurrentGame { get; set; } = LotteryGames.MegaSena;
    public Dictionary<LotteryGameDefinition, DrawHistory> Histories { get; } = new();
    public List<int[]> Workspace { get; } = [];

    public DrawHistory? CurrentHistory => Histories.GetValueOrDefault(CurrentGame);

    public string DefaultSpreadsheetPath => CurrentGame == LotteryGames.MegaSena
        ? FindDefaultPath("Mega-Sena.xlsx")
        : FindDefaultPath("Lotofácil.xlsx");

    private static string FindDefaultPath(string fileName)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, fileName);
            if (File.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }
        return fileName;
    }
}
