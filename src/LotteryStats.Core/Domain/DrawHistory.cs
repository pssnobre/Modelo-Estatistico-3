namespace LotteryStats.Core.Domain;

/// <summary>
/// An immutable, chronologically ordered (ascending by Concurso) collection of draws.
/// </summary>
public sealed class DrawHistory
{
    private readonly List<Draw> _draws;

    public DrawHistory(IEnumerable<Draw> draws)
    {
        _draws = draws.OrderBy(d => d.Concurso).ToList();
    }

    public int Count => _draws.Count;

    public Draw this[int index] => _draws[index];

    public IReadOnlyList<Draw> Draws => _draws;

    /// <summary>
    /// Returns the <paramref name="windowSize"/> draws immediately preceding the draw at
    /// <paramref name="targetIndex"/> (exclusive of the target itself and of anything after it).
    /// This is the single point responsible for preventing look-ahead bias in backtests:
    /// it only ever returns draws with index strictly less than <paramref name="targetIndex"/>.
    /// </summary>
    /// <returns>
    /// A history slice as a new <see cref="DrawHistory"/>. If fewer than <paramref name="windowSize"/>
    /// prior draws exist, whatever is available (possibly empty) is returned.
    /// </returns>
    public DrawHistory GetWindow(int targetIndex, int windowSize)
    {
        if (targetIndex < 0 || targetIndex > _draws.Count)
            throw new ArgumentOutOfRangeException(nameof(targetIndex));
        if (windowSize < 0)
            throw new ArgumentOutOfRangeException(nameof(windowSize));

        var start = Math.Max(0, targetIndex - windowSize);
        var slice = _draws.GetRange(start, targetIndex - start);
        return new DrawHistory(slice);
    }

    /// <summary>Returns the most recent <paramref name="count"/> draws (all of them, if fewer exist).</summary>
    public DrawHistory Latest(int count) => GetWindow(_draws.Count, count);
}
