namespace Sholto.App.Analysis.Music;

/// <summary>Default <see cref="IMusicStyleFactory"/>: looks for the <see cref="MusicStyleOptions.DanceGenres"/> tags
/// in the genre, compared on lower-case letters and digits only.</summary>
public sealed class MusicStyleFactory(MusicStyleOptions options) : IMusicStyleFactory
{
    private readonly MusicStyleOptions _options = options;

    public MusicStyle Create(string genre)
    {
        string g = Normalise(genre ?? "");
        if (g.Length == 0) return MusicStyle.Unknown;
        return _options.DanceGenres.Any(d => Normalise(d) is { Length: > 0 } tag && g.Contains(tag, StringComparison.Ordinal))
            ? MusicStyle.Dance
            : MusicStyle.Song;
    }

    private string Normalise(string text) => new(text.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
}
