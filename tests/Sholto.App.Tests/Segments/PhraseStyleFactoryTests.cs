using Sholto.App.Analysis.Analyzers.Segments;

namespace Sholto.App.Tests.Segments;

/// <summary>How a free-text genre tag reads as a <see cref="PhraseStyle"/>.</summary>
public sealed class PhraseStyleFactoryTests
{
    private readonly PhraseStyleFactory _factory = new(new PhraseStyleOptions());

    [Theory]
    [InlineData("Drum & Bass")]
    [InlineData("drum and bass")]
    [InlineData("Drum'n'Bass")]
    [InlineData("DnB")]
    [InlineData("Liquid Funk")]
    [InlineData("Jungle")]
    [InlineData("Tech House")]
    [InlineData("Techno")]
    [InlineData("Dubstep")]
    public void A_dance_genre_is_Dance(string genre) => Assert.Equal(PhraseStyle.Dance, _factory.Create(genre));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("--")]
    public void A_genre_with_no_letters_or_digits_is_Unknown(string genre) => Assert.Equal(PhraseStyle.Unknown, _factory.Create(genre));

    [Theory]
    [InlineData("Pop")]
    [InlineData("Rock")]
    public void Any_other_genre_is_Song(string genre) => Assert.Equal(PhraseStyle.Song, _factory.Create(genre));
}
