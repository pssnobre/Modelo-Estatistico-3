using LotteryStats.Core.Analysis;
using LotteryStats.Core.Domain;

namespace LotteryStats.Core.Generation;

public sealed record CriteriaEvaluation(bool SatisfiesAll, double Score);

/// <summary>
/// Scores a candidate "jogo simples" against <see cref="GenerationParameters"/>: 0 means every
/// configured criterion is satisfied; otherwise the score is the (roughly normalized) total
/// distance to the nearest satisfied bound, summed across criteria. Shared by every balanced
/// generation strategy so "how good is this candidate" is defined in exactly one place.
/// </summary>
public static class GameCriteriaScorer
{
    public static CriteriaEvaluation Evaluate(int[] candidate, GenerationContext context)
    {
        var game = context.Game;
        var parameters = context.Parameters;
        var satisfiesAll = true;
        double score = 0;

        void Apply(IntRange? range, int value, double scale)
        {
            if (range is not { } r) return;
            var distance = r.DistanceTo(value);
            if (distance > 0) satisfiesAll = false;
            score += distance / scale;
        }

        var sum = candidate.Sum();
        Apply(parameters.SumRange, sum, scale: Math.Max(1, game.TotalNumbers));

        var evenCount = candidate.Count(n => n % 2 == 0);
        Apply(parameters.EvenCountRange, evenCount, scale: 1);

        var half = game.TotalNumbers / 2;
        var lowCount = candidate.Count(n => n <= half);
        Apply(parameters.LowCountRange, lowCount, scale: 1);

        if (parameters.MaxConsecutiveRun is { } maxRun)
        {
            var actualRun = LongestConsecutiveRun(candidate);
            var distance = Math.Max(0, actualRun - maxRun);
            if (distance > 0) satisfiesAll = false;
            score += distance;
        }

        if (parameters.RepeatedFromPreviousRange is { } repeatedRange && context.HistoryWindow.Count > 0)
        {
            var previous = context.HistoryWindow[^1].Numbers.ToHashSet();
            var repeated = candidate.Count(previous.Contains);
            var distance = repeatedRange.DistanceTo(repeated);
            if (distance > 0) satisfiesAll = false;
            score += distance;
        }

        if (context.HistoryWindow.Count > 0 && (parameters.HotNumbersRange is not null || parameters.ColdNumbersRange is not null))
        {
            var hot = FrequencyAnalyzer.GetHot(context.HistoryWindow, game, parameters.HotColdWindowSize, parameters.HotColdTopN)
                .Select(f => f.Number).ToHashSet();
            var cold = FrequencyAnalyzer.GetCold(context.HistoryWindow, game, parameters.HotColdWindowSize, parameters.HotColdTopN)
                .Select(f => f.Number).ToHashSet();

            if (parameters.HotNumbersRange is { } hotRange)
            {
                var hotCount = candidate.Count(hot.Contains);
                var distance = hotRange.DistanceTo(hotCount);
                if (distance > 0) satisfiesAll = false;
                score += distance;
            }

            if (parameters.ColdNumbersRange is { } coldRange)
            {
                var coldCount = candidate.Count(cold.Contains);
                var distance = coldRange.DistanceTo(coldCount);
                if (distance > 0) satisfiesAll = false;
                score += distance;
            }
        }

        if (parameters.MaxPerGridRow is { } maxPerRow)
        {
            var worst = candidate.Select(n => game.GridPosition(n).Row)
                .GroupBy(r => r).Select(g => g.Count()).DefaultIfEmpty(0).Max();
            var distance = Math.Max(0, worst - maxPerRow);
            if (distance > 0) satisfiesAll = false;
            score += distance;
        }

        if (parameters.MaxPerGridColumn is { } maxPerColumn)
        {
            var worst = candidate.Select(n => game.GridPosition(n).Column)
                .GroupBy(c => c).Select(g => g.Count()).DefaultIfEmpty(0).Max();
            var distance = Math.Max(0, worst - maxPerColumn);
            if (distance > 0) satisfiesAll = false;
            score += distance;
        }

        return new CriteriaEvaluation(satisfiesAll, score);
    }

    private static int LongestConsecutiveRun(int[] sortedOrUnsortedCandidate)
    {
        var sorted = sortedOrUnsortedCandidate.OrderBy(n => n).ToArray();
        var best = sorted.Length == 0 ? 0 : 1;
        var current = best;
        for (var i = 1; i < sorted.Length; i++)
        {
            current = sorted[i] == sorted[i - 1] + 1 ? current + 1 : 1;
            best = Math.Max(best, current);
        }
        return best;
    }
}
