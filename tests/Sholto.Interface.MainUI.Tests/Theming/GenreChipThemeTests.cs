using Avalonia.Media;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Tests.Theming;

/// <summary>The genre chip follows the theme's accent pair unless the theme sets "tags.genreChipBg/Fg".</summary>
public sealed class GenreChipThemeTests
{
    private readonly TestThemes _themes = new();

    [Fact]
    public void Without_genre_keys_the_chip_uses_the_accent_pair()
    {
        var theme = _themes.Create();
        Assert.Equal(Color.Parse("#33FFC700"), theme.Tags.GenreChipBg);
        Assert.Equal(Color.Parse("#FFC700"), theme.Tags.GenreChipFg);
        Assert.Equal(Color.Parse("#FFFFFF"), theme.Tags.GenreChipText);
    }

    [Fact]
    public void Theme_genre_keys_win()
    {
        var theme = _themes.Create("\"tags\": { \"genreChipBg\": \"#102030\", \"genreChipFg\": \"#405060\", \"genreChipText\": \"#708090\" }");
        Assert.Equal(Color.Parse("#102030"), theme.Tags.GenreChipBg);
        Assert.Equal(Color.Parse("#405060"), theme.Tags.GenreChipFg);
        Assert.Equal(Color.Parse("#708090"), theme.Tags.GenreChipText);
    }
}
