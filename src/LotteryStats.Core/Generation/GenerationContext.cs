using LotteryStats.Core.Domain;

namespace LotteryStats.Core.Generation;

/// <summary>
/// Everything a generation strategy needs: the game rules, the history window it may look at
/// (already cut off at the point being generated for, e.g. by a backtest), parameters and a
/// shared random source.
/// </summary>
public sealed record GenerationContext(
    LotteryGameDefinition Game,
    DrawHistory HistoryWindow,
    GenerationParameters Parameters,
    Random Rng);

public sealed record GenerationResult(int[] Numbers, bool Success, int AttemptsUsed);

public interface IGameGenerationStrategy
{
    string Name { get; }
    GenerationResult Generate(GenerationContext context);
}
