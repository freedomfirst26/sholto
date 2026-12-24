namespace Sholto.App.Transitions;

/// <inheritdoc cref="IPlannedJoins"/>
public sealed class PlannedJoins : IPlannedJoins
{
    private PlannedJoin? _next;

    public PlannedJoin? Into(int deck) => _next is { } join && join.ToDeck == deck ? join : null;

    public void Offer(PlannedJoin? join) => _next = join;
}
