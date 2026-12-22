using Sholto.App.Analysis.Music;

namespace Sholto.App.Tests.Music;

/// <summary>How a track's free-text genre tag reads as a <see cref="MusicStyle"/>.</summary>
public sealed class MusicStyleFactoryTests
{
    private readonly MusicStyleFactory _styles = new(new MusicStyleOptions());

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
    public void DanceGenre_IsDance_HoweverItIsSpelled(string genre) => Assert.Equal(MusicStyle.Dance, _styles.Create(genre));

    [Theory]
    [InlineData("Pop")]
    [InlineData("Rock")]
    public void OtherGenre_IsSong(string genre) => Assert.Equal(MusicStyle.Song, _styles.Create(genre));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("--")]
    public void GenreWithNoLettersOrDigits_IsUnknown(string genre) => Assert.Equal(MusicStyle.Unknown, _styles.Create(genre));

    [Fact]
    public void TheDanceTags_ComeFromTheOptions()
    {
        var styles = new MusicStyleFactory(new MusicStyleOptions { DanceGenres = ["polka"] });

        Assert.Equal(MusicStyle.Dance, styles.Create("Speed Polka"));
        Assert.Equal(MusicStyle.Song, styles.Create("Techno"));
    }
}
