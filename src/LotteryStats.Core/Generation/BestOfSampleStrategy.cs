namespace LotteryStats.Core.Generation;

/// <summary>
/// Method 10 suggestion: instead of stopping at the first candidate that satisfies every
/// criterion, always draws <see cref="GenerationParameters.MaxAttempts"/> uniformly-random
/// candidates and returns whichever scores best overall. More robust than plain retry when
/// criteria are tight (it never "gets lucky and stops early" on a marginal candidate), at the
/// cost of always spending the full attempt budget.
/// </summary>
public sealed class BestOfSampleStrategy : IGameGenerationStrategy
{
    public string Name => "Melhor de N amostras";

    public GenerationResult Generate(GenerationContext context)
    {
        var attempts = Math.Max(1, context.Parameters.MaxAttempts);

        int[]? bestCandidate = null;
        var bestScore = double.MaxValue;
        var bestSatisfiesAll = false;

        for (var attempt = 1; attempt <= attempts; attempt++)
        {
            var candidate = RandomGameGenerator.Generate(context.Game, context.Rng);
            var evaluation = GameCriteriaScorer.Evaluate(candidate, context);

            if (evaluation.Score < bestScore)
            {
                bestScore = evaluation.Score;
                bestCandidate = candidate;
                bestSatisfiesAll = evaluation.SatisfiesAll;
            }
        }

        return new GenerationResult(bestCandidate!, bestSatisfiesAll, attempts);
    }
}
