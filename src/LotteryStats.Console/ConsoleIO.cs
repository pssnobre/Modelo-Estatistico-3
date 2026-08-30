using LotteryStats.Core.Analysis;
using LotteryStats.Core.Backtesting;
using LotteryStats.Core.Checking;
using LotteryStats.Core.Domain;

namespace LotteryStats.Console;

/// <summary>Small console I/O helpers. No business logic here, only reading input and printing.</summary>
internal static class ConsoleIO
{
    public static int ReadInt(string prompt, int min, int max, int? defaultValue = null)
    {
        while (true)
        {
            System.Console.Write(defaultValue is { } d ? $"{prompt} [{d}]: " : $"{prompt}: ");
            var input = System.Console.ReadLine();

            if (input is null)
                throw new EndOfStreamException("Entrada padrão encerrada (EOF).");

            if (string.IsNullOrWhiteSpace(input) && defaultValue is { } fallback)
                return fallback;

            if (int.TryParse(input, out var value) && value >= min && value <= max)
                return value;

            System.Console.WriteLine($"  Valor inválido. Informe um número entre {min} e {max}.");
        }
    }

    public static string ReadLineWithDefault(string prompt, string defaultValue)
    {
        System.Console.Write($"{prompt} [{defaultValue}]: ");
        var input = System.Console.ReadLine();
        return string.IsNullOrWhiteSpace(input) ? defaultValue : input.Trim();
    }

    public static int[]? ReadNumbers(string prompt, LotteryGameDefinition game)
    {
        System.Console.Write($"{prompt} (separe por espaço ou vírgula, {game.DrawSize} dezenas de 1 a {game.TotalNumbers}): ");
        var input = System.Console.ReadLine();
        if (string.IsNullOrWhiteSpace(input)) return null;

        var parts = input.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries);
        var numbers = new List<int>();
        foreach (var part in parts)
        {
            if (!int.TryParse(part, out var n) || n < 1 || n > game.TotalNumbers)
            {
                System.Console.WriteLine($"  Número inválido: '{part}'. Cancelado.");
                return null;
            }
            numbers.Add(n);
        }

        if (numbers.Count != game.DrawSize)
        {
            System.Console.WriteLine($"  Esperado {game.DrawSize} dezenas, recebido {numbers.Count}. Cancelado.");
            return null;
        }

        return numbers.Distinct().OrderBy(n => n).ToArray();
    }

    public static void PrintGame(int[] numbers, string? label = null)
    {
        var prefix = label is null ? "" : $"{label}: ";
        System.Console.WriteLine($"  {prefix}{string.Join("-", numbers.Select(n => n.ToString("D2")))}");
    }

    public static void PrintFrequencies(IReadOnlyList<NumberFrequency> frequencies)
    {
        foreach (var f in frequencies)
            System.Console.WriteLine($"  Dezena {f.Number:D2} — {f.Occurrences} ocorrência(s)");
    }

    public static void PrintCheckReport(CheckReport report)
    {
        System.Console.WriteLine($"Resultado sorteado: {string.Join("-", report.Result.Numbers.Select(n => n.ToString("D2")))}");
        for (var i = 0; i < report.Games.Count; i++)
        {
            var g = report.Games[i];
            System.Console.WriteLine($"  Jogo {i + 1}: {string.Join("-", g.Game.Select(n => n.ToString("D2")))} -> {g.HitCount} acerto(s) ({string.Join(",", g.Hits)})");
        }

        System.Console.WriteLine("Resumo:");
        foreach (var (hitCount, gameCount) in report.HitDistribution)
            System.Console.WriteLine($"  {hitCount} acertos: {gameCount} jogo(s)");
        System.Console.WriteLine($"  Média de acertos: {report.AverageHits:F2}");
    }

    public static void PrintBacktestReport(BacktestReport report, bool detailedPerContest)
    {
        if (detailedPerContest)
        {
            foreach (var contest in report.Contests)
            {
                var hits = string.Join(", ", contest.Games.Select(g => g.HitCount));
                System.Console.WriteLine($"  Concurso {contest.Concurso}: acertos por jogo = [{hits}] (geração {(contest.GenerationSucceeded ? "ok" : "não atingiu critérios")})");
            }
        }

        System.Console.WriteLine($"Concursos testados: {report.Contests.Count}");
        System.Console.WriteLine($"Total de jogos avaliados: {report.TotalGamesEvaluated}");
        System.Console.WriteLine($"Média de acertos por jogo: {report.AverageHits:F2}");
        System.Console.WriteLine($"Taxa de sucesso da geração (critérios satisfeitos): {report.GenerationSuccessRate:P0}");
        System.Console.WriteLine("Distribuição de acertos:");
        foreach (var (hitCount, gameCount) in report.HitDistribution)
            System.Console.WriteLine($"  {hitCount} acertos: {gameCount} jogo(s)");
    }

    public static void PrintBacktestSeriesReport(BacktestSeriesReport report)
    {
        System.Console.WriteLine($"Execuções: {report.Runs.Count}");
        System.Console.WriteLine($"Total de jogos avaliados (todas as execuções): {report.TotalGamesEvaluated}");
        System.Console.WriteLine($"Média de acertos (entre execuções): {report.MeanAverageHits:F2} (desvio padrão {report.StdDevAverageHits:F2})");
        System.Console.WriteLine($"Taxa média de sucesso da geração: {report.MeanGenerationSuccessRate:P0}");
    }
}
