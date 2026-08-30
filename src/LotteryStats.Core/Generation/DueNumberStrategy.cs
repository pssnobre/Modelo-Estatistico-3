namespace LotteryStats.Core.Generation;

/// <summary>
/// Method 10 suggestion ("atraso"): weights each number by how many draws have passed since it
/// last appeared in the full supplied history window (numbers absent from the whole window get
/// the maximum possible delay). Numbers "due" for longer get sampled more often, then falls back
/// to the same bounded retry/scoring loop as the other strategies.
/// </summary>
public sealed class DueNumberStrategy(double strength = 1.5) : IGameGenerationStrategy
{
    public string Name => "Ponderado por atraso";

    public GenerationResult Generate(GenerationContext context)
    {
        var game = context.Game;
        var history = context.HistoryWindow;

        var delays = new Dictionary<int, int>();
        for (var n = 1; n <= game.TotalNumbers; n++)
        {
            var delay = history.Count;
            for (var i = history.Count - 1; i >= 0; i--)
            {
                if (Array.IndexOf(history[i].Numbers, n) < 0) continue;
                delay = history.Count - 1 - i;
                break;
            }
            delays[n] = delay;
        }

        var weights = delays.ToDictionary(kv => kv.Key, kv => Math.Pow(kv.Value + 1, strength));

        int[]? bestCandidate = null;
        var bestScore = double.MaxValue;
        var maxAttempts = Math.Max(1, context.Parameters.MaxAttempts);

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
