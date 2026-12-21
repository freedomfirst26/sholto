namespace Sholto.App.Analysis.Analyzers.Segments;

/// <summary>Reads a track's free-text genre tag as the <see cref="PhraseStyle"/> its sections are labelled in.</summary>
public interface IPhraseStyleFactory
{
    /// <summary><see cref="PhraseStyle.Dance"/> when the genre contains a dance tag (case and punctuation ignored),
    /// <see cref="PhraseStyle.Unknown"/> when it has no letters or digits, otherwise <see cref="PhraseStyle.Song"/>.</summary>
    PhraseStyle Create(string genre);
}
