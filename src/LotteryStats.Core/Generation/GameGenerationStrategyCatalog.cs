namespace LotteryStats.Core.Generation;

/// <summary>
/// Registry of available balanced-generation strategies, keyed by name, so that callers
/// (including the backtest runner) can select which one to use by a simple key instead of
/// wiring up concrete types — swapping the strategy under test is then a one-line change.
/// </summary>
public static class GameGenerationStrategyCatalog
{
    public static IReadOnlyDictionary<string, IGameGenerationStrategy> All { get; } =
        new IGameGenerationStrategy[]
        {
            new ConstraintBalancedStrategy(),
            new BestOfSampleStrategy(),
            new HotColdWeightedStrategy(WeightBias.Hot),
            new HotColdWeightedStrategy(WeightBias.Cold),
            new DueNumberStrategy(),
        }.ToDictionary(s => s.Name);

    public static IGameGenerationStrategy Get(string name) =>
        All.TryGetValue(name, out var strategy)
            ? strategy
            : throw new KeyNotFoundException($"Estratégia '{name}' não encontrada. Disponíveis: {string.Join(", ", All.Keys)}");
}
