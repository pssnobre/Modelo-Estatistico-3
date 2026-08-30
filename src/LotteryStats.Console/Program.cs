using LotteryStats.Console;
using LotteryStats.Core.Analysis;
using LotteryStats.Core.Backtesting;
using LotteryStats.Core.Checking;
using LotteryStats.Core.Closures;
using LotteryStats.Core.Domain;
using LotteryStats.Core.Export;
using LotteryStats.Core.Generation;
using LotteryStats.Core.History;

System.Console.OutputEncoding = System.Text.Encoding.UTF8;
var state = new AppState();

try
{
    while (true)
    {
        PrintMenu(state);
        var choice = ConsoleIO.ReadInt("Escolha", 0, 12);
        System.Console.WriteLine();

        try
        {
            switch (choice)
            {
                case 0: return;
                case 1: SelectGame(state); break;
                case 2: LoadHistory(state); break;
                case 3: GenerateRandomGame(state); break;
                case 4: CheckManualGames(state); break;
                case 5: ShowHot(state); break;
                case 6: ShowCold(state); break;
                case 7: GenerateBalancedGame(state); break;
                case 8: RunBacktest(state); break;
                case 9: RunBacktestSeries(state); break;
                case 10: GenerateClosure(state); break;
                case 11: ExportWorkspace(state); break;
                case 12: CheckFromExcel(state); break;
            }
        }
        catch (Exception ex)
        {
            System.Console.WriteLine($"Erro: {ex.Message}");
        }

        System.Console.WriteLine();
        System.Console.WriteLine("Pressione ENTER para continuar...");
        System.Console.ReadLine();
    }
}
catch (EndOfStreamException)
{
    // Standard input closed (e.g. piped/redirected input ran out) — exit quietly instead of looping or crashing.
}

void PrintMenu(AppState s)
{
    if (!System.Console.IsOutputRedirected)
        System.Console.Clear();
    System.Console.WriteLine("=== Sistema de Loteria (Mega-Sena / Lotofácil) ===");
    System.Console.WriteLine($"Jogo atual: {s.CurrentGame.Name}  |  Histórico carregado: {(s.CurrentHistory is null ? "não" : $"{s.CurrentHistory.Count} concursos")}  |  Workspace: {s.Workspace.Count} jogo(s)");
    System.Console.WriteLine();
    System.Console.WriteLine(" 1. Selecionar jogo (Mega-Sena / Lotofácil)");
    System.Console.WriteLine(" 2. Carregar histórico da planilha");
    System.Console.WriteLine(" 3. Gerar jogo simples aleatório");
    System.Console.WriteLine(" 4. Conferir resultado (jogos informados manualmente)");
    System.Console.WriteLine(" 5. Ver dezenas quentes");
    System.Console.WriteLine(" 6. Ver dezenas frias");
    System.Console.WriteLine(" 7. Gerar jogo equilibrado");
    System.Console.WriteLine(" 8. Rodar backtest");
    System.Console.WriteLine(" 9. Rodar sequência de backtests");
    System.Console.WriteLine("10. Gerar fechamento (grupo de jogos)");
    System.Console.WriteLine("11. Exportar jogos do workspace para Excel");
    System.Console.WriteLine("12. Conferir resultado a partir de um Excel exportado");
    System.Console.WriteLine(" 0. Sair");
    System.Console.WriteLine();
}

void SelectGame(AppState s)
{
    System.Console.WriteLine("1. Mega-Sena");
    System.Console.WriteLine("2. Lotofácil");
    var choice = ConsoleIO.ReadInt("Jogo", 1, 2);
    s.CurrentGame = choice == 1 ? LotteryGames.MegaSena : LotteryGames.Lotofacil;
    System.Console.WriteLine($"Jogo atual: {s.CurrentGame.Name}");
}

void LoadHistory(AppState s)
{
    var defaultPath = s.DefaultSpreadsheetPath;
    var path = ConsoleIO.ReadLineWithDefault("Caminho da planilha", defaultPath);
    var schema = s.CurrentGame == LotteryGames.MegaSena ? SpreadsheetSchema.MegaSena : SpreadsheetSchema.Lotofacil;

    var history = CaixaHistoryLoader.Load(path, s.CurrentGame, schema);
    s.Histories[s.CurrentGame] = history;
    System.Console.WriteLine($"Histórico carregado: {history.Count} concursos ({s.CurrentGame.Name}). Concursos {history[0].Concurso}..{history[^1].Concurso}.");
}

void GenerateRandomGame(AppState s)
{
    var rng = new Random();
    var numbers = RandomGameGenerator.Generate(s.CurrentGame, rng);
    ConsoleIO.PrintGame(numbers);
    if (ConfirmAddToWorkspace()) s.Workspace.Add(numbers);
}

void CheckManualGames(AppState s)
{
    var resultNumbers = ConsoleIO.ReadNumbers("Dezenas sorteadas", s.CurrentGame);
    if (resultNumbers is null) { System.Console.WriteLine("Cancelado."); return; }

    var result = new Draw(0, DateOnly.FromDateTime(DateTime.Today), resultNumbers);
    var games = new List<int[]>();

    System.Console.WriteLine("Informe os jogos a conferir (linha em branco para terminar):");
    while (true)
    {
        var game = ConsoleIO.ReadNumbers($"Jogo {games.Count + 1}", s.CurrentGame);
        if (game is null) break;
        games.Add(game);
    }

    if (games.Count == 0) { System.Console.WriteLine("Nenhum jogo informado."); return; }

    var report = ResultChecker.Check(result, games);
    ConsoleIO.PrintCheckReport(report);
}

void ShowHot(AppState s)
{
    var history = RequireHistory(s);
    var window = ConsoleIO.ReadInt("Janela (últimos N concursos)", 1, history.Count, Math.Min(30, history.Count));
    var topN = ConsoleIO.ReadInt("Quantas dezenas mostrar", 1, s.CurrentGame.TotalNumbers, 10);
    var hot = FrequencyAnalyzer.GetHot(history, s.CurrentGame, window, topN);
    ConsoleIO.PrintFrequencies(hot);
}

void ShowCold(AppState s)
{
    var history = RequireHistory(s);
    var window = ConsoleIO.ReadInt("Janela (últimos N concursos)", 1, history.Count, Math.Min(30, history.Count));
    var topN = ConsoleIO.ReadInt("Quantas dezenas mostrar", 1, s.CurrentGame.TotalNumbers, 10);
    var cold = FrequencyAnalyzer.GetCold(history, s.CurrentGame, window, topN);
    ConsoleIO.PrintFrequencies(cold);
}

void GenerateBalancedGame(AppState s)
{
    var history = RequireHistory(s);
    var strategy = ChooseStrategy();
    var parameters = GenerationParameters.Default(s.CurrentGame);
    var context = new GenerationContext(s.CurrentGame, history, parameters, new Random());

    var result = strategy.Generate(context);
    ConsoleIO.PrintGame(result.Numbers, $"{strategy.Name} ({(result.Success ? "critérios atendidos" : "melhor tentativa, critérios não totalmente atendidos")}, {result.AttemptsUsed} tentativa(s))");
    if (ConfirmAddToWorkspace()) s.Workspace.Add(result.Numbers);
}

void RunBacktest(AppState s)
{
    var history = RequireHistory(s);
    var strategy = ChooseStrategy();
    var windowSize = ConsoleIO.ReadInt("Tamanho da janela (concursos anteriores)", 1, history.Count - 1, Math.Min(30, history.Count - 1));
    var maxTestable = history.Count - windowSize;
    var testCount = ConsoleIO.ReadInt("Quantos concursos recentes testar", 1, maxTestable, Math.Min(20, maxTestable));
    var gamesPerContest = ConsoleIO.ReadInt("Jogos gerados por concurso", 1, 10, 1);
    var parameters = GenerationParameters.Default(s.CurrentGame);

    var report = BacktestRunner.Run(s.CurrentGame, history, strategy, parameters, windowSize, new Random(), gamesPerContest, testCount);
    ConsoleIO.PrintBacktestReport(report, detailedPerContest: report.Contests.Count <= 40);
}

void RunBacktestSeries(AppState s)
{
    var history = RequireHistory(s);
    var strategy = ChooseStrategy();
    var windowSize = ConsoleIO.ReadInt("Tamanho da janela (concursos anteriores)", 1, history.Count - 1, Math.Min(30, history.Count - 1));
    var maxTestable = history.Count - windowSize;
    var testCount = ConsoleIO.ReadInt("Quantos concursos recentes testar por execução", 1, maxTestable, Math.Min(20, maxTestable));
    var repetitions = ConsoleIO.ReadInt("Quantas repetições", 1, 100, 10);
    var parameters = GenerationParameters.Default(s.CurrentGame);

    var report = BacktestSeriesRunner.RunMany(s.CurrentGame, history, strategy, parameters, windowSize, repetitions, testCount: testCount);
    ConsoleIO.PrintBacktestSeriesReport(report);
}

void GenerateClosure(AppState s)
{
    var history = s.CurrentHistory ?? new DrawHistory([]);
    var groupSize = ConsoleIO.ReadInt("Quantos jogos no fechamento", 2, 200, 10);
    var useBalancedPerGame = ConsoleIO.ReadInt("Aplicar critérios de jogo equilibrado em cada jogo? (1=sim, 0=não)", 0, 1, 1) == 1;
    IGameGenerationStrategy? perGameStrategy = useBalancedPerGame ? ChooseStrategy() : null;

    var closureContext = new ClosureContext(
        s.CurrentGame,
        history,
        new Random(),
        groupSize,
        MaxPairwiseOverlap: null,
        PerGameStrategy: perGameStrategy,
        PerGameParameters: useBalancedPerGame ? GenerationParameters.Default(s.CurrentGame) : null);

    var closure = new CoverageClosureStrategy().Generate(closureContext);
    System.Console.WriteLine($"Fechamento heurístico gerado ({closure.Count} jogos). Isto é diversificação, não garantia matemática de acertos mínimos.");
    for (var i = 0; i < closure.Count; i++)
        ConsoleIO.PrintGame(closure[i], $"Jogo {i + 1}");

    if (ConfirmAddToWorkspace()) s.Workspace.AddRange(closure);
}

void ExportWorkspace(AppState s)
{
    if (s.Workspace.Count == 0) { System.Console.WriteLine("Workspace vazio — gere ou adicione jogos primeiro (opções 3, 7 ou 10)."); return; }

    var defaultPath = Path.Combine(Directory.GetCurrentDirectory(), $"Jogos_{s.CurrentGame.Name}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
    var path = ConsoleIO.ReadLineWithDefault("Caminho de saída", defaultPath);
    GameExcelExporter.Export(s.Workspace, path, s.CurrentGame);
    System.Console.WriteLine($"Exportado {s.Workspace.Count} jogo(s) para: {path}");
}

void CheckFromExcel(AppState s)
{
    var path = ConsoleIO.ReadLineWithDefault("Caminho do Excel com os jogos", "");
    if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) { System.Console.WriteLine("Arquivo não encontrado."); return; }

    var resultNumbers = ConsoleIO.ReadNumbers("Dezenas sorteadas", s.CurrentGame);
    if (resultNumbers is null) { System.Console.WriteLine("Cancelado."); return; }

    var result = new Draw(0, DateOnly.FromDateTime(DateTime.Today), resultNumbers);
    var report = ExcelResultChecker.CheckFromFile(path, result);
    ConsoleIO.PrintCheckReport(report);
    System.Console.WriteLine($"Aba '{ExcelResultChecker.ReportSheetName}' escrita/atualizada no mesmo arquivo.");
}

DrawHistory RequireHistory(AppState s) =>
    s.CurrentHistory ?? throw new InvalidOperationException("Carregue o histórico primeiro (opção 2).");

IGameGenerationStrategy ChooseStrategy()
{
    var strategies = GameGenerationStrategyCatalog.All.Values.ToList();
    System.Console.WriteLine("Estratégias disponíveis:");
    for (var i = 0; i < strategies.Count; i++)
        System.Console.WriteLine($"  {i + 1}. {strategies[i].Name}");

    var choice = ConsoleIO.ReadInt("Estratégia", 1, strategies.Count, 1);
    return strategies[choice - 1];
}

bool ConfirmAddToWorkspace() =>
    ConsoleIO.ReadInt("Adicionar ao workspace para exportar depois? (1=sim, 0=não)", 0, 1, 1) == 1;
