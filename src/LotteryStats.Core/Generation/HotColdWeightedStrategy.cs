using LotteryStats.Core.Analysis;

namespace LotteryStats.Core.Generation;

public enum WeightBias { Hot, Cold }

/// <summary>
/// Method 10 suggestion: instead of sampling every number with equal probability, gives extra
/// weight to numbers that are "hot" (or "cold", depending on <see cref="Bias"/>) in the history
/// window, then falls back to the same bounded retry/scoring loop as
/// <see cref="ConstraintBalancedStrategy"/> for the remaining criteria (parity, sum, etc.).
/// </summary>
public sealed class HotColdWeightedStrategy(WeightBias bias, double strength = 3.0) : IGameGenerationStrategy
{
    public string Name => bias == WeightBias.Hot ? "Ponderado por quentes" : "Ponderado por frias";

    public GenerationResult Generate(GenerationContext context)
    {
        var game = context.Game;
        var parameters = context.Parameters;

        var biasedSet = bias == WeightBias.Hot
            ? FrequencyAnalyzer.GetHot(context.HistoryWindow, game, parameters.HotColdWindowSize, parameters.HotColdTopN)
                .Select(f => f.Number).ToHashSet()
            : FrequencyAnalyzer.GetCold(context.HistoryWindow, game, parameters.HotColdWindowSize, parameters.HotColdTopN)
                .Select(f => f.Number).ToHashSet();

        var weights = Enumerable.Range(1, game.TotalNumbers)
            .ToDictionary(n => n, n => biasedSet.Contains(n) ? strength : 1.0);

        int[]? bestCandidate = null;
        var bestScore = double.MaxValue;
        var maxAttempts = Math.Max(1, parameters.MaxAttempts);

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            var candidate = WeightedSampling.SampleWithoutReplacement(weights, game.DrawSize, context.Rng);
            var evaluation = GameCriteriaScorer.Evaluate(candidate, context);

            if (evaluation.Score < bestScore)
            {
                bestScore = evaluation.Score;
                bestCandidate = candidate;
            }

            if (evaluation.SatisfiesAll)
                return new GenerationResult(candidate, Success: true, AttemptsUsed: attempt);
        }

        return new GenerationResult(bestCandidate!, Success: false, AttemptsUsed: maxAttempts);
    }
}
