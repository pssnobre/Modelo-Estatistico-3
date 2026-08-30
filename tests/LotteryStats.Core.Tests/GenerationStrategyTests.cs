using LotteryStats.Core.Domain;
using LotteryStats.Core.Generation;

namespace LotteryStats.Core.Tests;

public class GenerationStrategyTests
{
    public static IEnumerable<object[]> Strategies()
    {
        yield return [new ConstraintBalancedStrategy()];
        yield return [new BestOfSampleStrategy()];
        yield return [new HotColdWeightedStrategy(WeightBias.Hot)];
        yield return [new HotColdWeightedStrategy(WeightBias.Cold)];
        yield return [new DueNumberStrategy()];
    }

    [Theory]
    [MemberData(nameof(Strategies))]
    public void Generate_NeverExceedsMaxAttemptsAndAlwaysReturnsAValidGame(IGameGenerationStrategy strategy)
    {
        var history = new DrawHistory(Enumerable.Range(1, 20)
            .Select(i => new Draw(i, new DateOnly(2024, 1, 1).AddDays(i), RandomGameGenerator.Generate(LotteryGames.MegaSena, new Random(i)))));

        // Deliberately impossible criteria (sum range that no 6-number game from 1..60 can hit),
        // forcing every strategy to exhaust its attempt budget instead of finding a "success".
        var parameters = new GenerationParameters
        {
            SumRange = new IntRange(1, 6),
            MaxAttempts = 50,
        };

        var context = new GenerationContext(LotteryGames.MegaSena, history, parameters, new Random(7));
        var result = strategy.Generate(context);

        Assert.False(result.Success);
        Assert.True(result.AttemptsUsed <= 50);
        Assert.Equal(6, result.Numbers.Length);
        Assert.Equal(6, result.Numbers.Distinct().Count());
        Assert.All(result.Numbers, n => Assert.InRange(n, 1, 60));
    }

    [Theory]
    [MemberData(nameof(Strategies))]
    public void Generate_SucceedsQuicklyWhenCriteriaAreUnconstrained(IGameGenerationStrategy strategy)
    {
        var history = new DrawHistory(Enumerable.Range(1, 20)
            .Select(i => new Draw(i, new DateOnly(2024, 1, 1).AddDays(i), RandomGameGenerator.Generate(LotteryGames.MegaSena, new Random(i)))));

        var parameters = new GenerationParameters { MaxAttempts = 2000 };
        var context = new GenerationContext(LotteryGames.MegaSena, history, parameters, new Random(7));

        var result = strategy.Generate(context);

        Assert.True(result.Success);
    }
}
