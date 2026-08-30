namespace LotteryStats.Core.Generation;

/// <summary>
/// Method 7: generates uniformly-random candidates and keeps the first one that satisfies all
/// configured criteria (<see cref="GameCriteriaScorer"/>). Bounded by
/// <see cref="GenerationParameters.MaxAttempts"/> so it can never loop forever: if no candidate
/// satisfies every criterion within the budget, the best (lowest-score) candidate seen is
/// returned with <see cref="GenerationResult.Success"/> = false.
/// </summary>
public sealed class ConstraintBalancedStrategy : IGameGenerationStrategy
{
    public string Name => "Equilibrado (critérios + tentativas limitadas)";

    public GenerationResult Generate(GenerationContext context)
    {
        int[]? bestCandidate = null;
        var bestScore = double.MaxValue;
        var maxAttempts = Math.Max(1, context.Parameters.MaxAttempts);

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            var candidate = RandomGameGenerator.Generate(context.Game, context.Rng);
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
