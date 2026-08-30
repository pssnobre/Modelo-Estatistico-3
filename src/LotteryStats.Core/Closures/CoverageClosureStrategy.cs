using LotteryStats.Core.Generation;

namespace LotteryStats.Core.Closures;

/// <summary>
/// Method 11 (heuristic MVP, per the "heurístico agora, garantia combinatória depois" decision):
/// builds a group of simple games by (1) favoring numbers that have appeared less often so far
/// within the group, so coverage of the number universe spreads out, and (2) bounded retries
/// (<see cref="ClosureContext.MaxAttemptsPerGame"/>) to keep pairwise overlap between any two
/// games at or below <see cref="ClosureContext.MaxPairwiseOverlap"/> when one is set. Like the
/// balanced-generation strategies, this never loops unboundedly: if the overlap target can't be
/// met within the attempt budget, the best candidate found is kept anyway.
///
/// This provides diversification, not a mathematical guarantee of minimum hits.
/// </summary>
public sealed class CoverageClosureStrategy : IClosureStrategy
{
    public IReadOnlyList<int[]> Generate(ClosureContext context)
    {
        var game = context.Game;
        var usage = Enumerable.Range(1, game.TotalNumbers).ToDictionary(n => n, _ => 0);
        var accepted = new List<int[]>();

        for (var slot = 0; slot < context.GroupSize; slot++)
        {
            int[]? best = null;
            var bestOverlap = int.MaxValue;

            for (var attempt = 0; attempt < Math.Max(1, context.MaxAttemptsPerGame); attempt++)
            {
                var candidate = GenerateCandidate(context, usage);
                var maxOverlap = accepted.Count == 0
                    ? 0
                    : accepted.Max(g => g.Intersect(candidate).Count());

                if (maxOverlap < bestOverlap)
                {
                    bestOverlap = maxOverlap;
                    best = candidate;
                }

                var withinLimit = context.MaxPairwiseOverlap is not { } limit || maxOverlap <= limit;
                if (withinLimit) break;
            }

            accepted.Add(best!);
            foreach (var number in best!) usage[number]++;
        }

        return accepted;
    }

    private static int[] GenerateCandidate(ClosureContext context, Dictionary<int, int> usage)
    {
        if (context.PerGameStrategy is { } strategy)
        {
            var parameters = context.PerGameParameters ?? GenerationParameters.Default(context.Game);
            var genContext = new GenerationContext(context.Game, context.HistoryWindow, parameters, context.Rng);
            return strategy.Generate(genContext).Numbers;
        }

        // No per-game strategy supplied: favor numbers used less so far in this group.
        var weights = usage.ToDictionary(kv => kv.Key, kv => 1.0 / (kv.Value + 1));
        return WeightedSampling.SampleWithoutReplacement(weights, context.Game.DrawSize, context.Rng);
    }
}
