namespace Sholto.App.Analysis.Analyzers.Segments;

/// <inheritdoc cref="IPhraseStyleFactory"/>
public sealed class PhraseStyleFactory(PhraseStyleOptions options) : IPhraseStyleFactory
{
    private readonly PhraseStyleOptions _options = options;

    public PhraseStyle Create(string genre)
    {
        string g = Normalise(genre ?? "");
        if (g.Length == 0) return PhraseStyle.Unknown;
        return _options.DanceGenres.Any(d => Normalise(d) is { Length: > 0 } tag && g.Contains(tag, StringComparison.Ordinal))
            ? PhraseStyle.Dance : PhraseStyle.Song;
    }

    /// <summary>Lower-case letters and digits only.</summary>
    private string Normalise(string text) => new(text.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
}
