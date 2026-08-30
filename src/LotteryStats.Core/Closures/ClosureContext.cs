using LotteryStats.Core.Domain;
using LotteryStats.Core.Generation;

namespace LotteryStats.Core.Closures;

/// <summary>
/// Method 11 input: how many simple games to produce, an optional cap on how many numbers any
/// two games in the group may share, and an optional per-game balanced-generation strategy
/// (falls back to plain weighted-random when omitted).
/// </summary>
public sealed record ClosureContext(
    LotteryGameDefinition Game,
    DrawHistory HistoryWindow,
    Random Rng,
    int GroupSize,
    int? MaxPairwiseOverlap = null,
    IGameGenerationStrategy? PerGameStrategy = null,
    GenerationParameters? PerGameParameters = null,
    int MaxAttemptsPerGame = 500);

/// <summary>
/// Produces a group ("fechamento") of simple games meant to cover the number universe better
/// than independent random games would. Implementations here are heuristic diversification —
/// none of them provide a mathematically guaranteed minimum hit count.
/// </summary>
public interface IClosureStrategy
{
    IReadOnlyList<int[]> Generate(ClosureContext context);
}
