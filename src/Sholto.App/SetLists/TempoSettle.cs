using Microsoft.Extensions.Options;
using Sholto.App.Decks;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ITempoSettle"/>
/// <remarks>Not written yet: it does nothing.</remarks>
public sealed class TempoSettle(IDecks decks, IOptions<SetListOptions> options) : ITempoSettle
{
    private readonly IDecks _decks = decks;
    private readonly SetListOptions _options = options.Value;

    public void Begin(int deck) { }

    public void OnFrame() { }

    public void Cancel() { }
}
