namespace Sholto.Architecture.Tests;

/// <summary>Every colour comes from the theme, so a theme can change all of them, also while Sholto runs.</summary>
public sealed class ColoursComeFromTheThemeTests
{
    // Entries are "File: what is written". The Theming ones read theme JSON (Color.Parse) or show Magenta for a colour a
    // theme file lacks; the Faceplate ones are fallbacks for a missing theme key.
    private readonly ShrinkingBaseline _baseline = new(
        "Colours come from the theme: no hex, no Color.Parse, no named colour (Transparent is fine), no {StaticResource Sholto...} and no $parent[...] path to the theme.",
        "in XAML use {DynamicResource Sholto...}; in a control take the colour from its Palette property, with WithAlpha for a see-through one. "
        + "A new colour is a new optional key: add its default to Themes/defaults.json and describe it in the comment of SholtoThemeFactory.",
        "ControlChip.cs: Brushes.DimGray",
        "ControlChip.cs: Brushes.White",
        "ControlChip.cs: Colors.Black",
        "ControlChip.cs: Colors.White",
        "DeckView.axaml: $parent[Window].DataContext.Theme.PlayedFadeGradient",
        "FaceplateHeadlineFactory.cs: Brushes.White",
        "FaceplatePanelPartsFactory.cs: Brushes.Orange",
        "FaceplateRowVisualFactory.cs: Brushes.DimGray",
        "FaceplateRowVisualFactory.cs: Brushes.Gray",
        "FaceplateRowVisualFactory.cs: Brushes.Orange",
        "FaceplateRowVisualFactory.cs: Brushes.White",
        "FaceplateStepBadgeFactory.cs: Brushes.Black",
        "SholtoThemeFactory.cs: Color.Parse(",
        "SholtoThemeFactory.cs: Colors.Magenta",
        "ThemeBrushesFactory.cs: Brushes.White",
        "ThemeDefaultColoursFactory.cs: Color.Parse(",
        "WaveformPaletteFactory.cs: Colors.Magenta",
        "WaveformPresetCatalogueFactory.cs: Color.Parse(");

    private readonly SourceFiles _sources = new();
    private readonly ColourLiteralScanner _scanner = new();

    [Fact]
    public void No_colour_is_written_into_the_code_or_the_XAML()
    {
        var problem = _baseline.Problem(Found());

        Assert.True(problem is null, problem);
    }

    [Theory]
    [InlineData("var c = Color.Parse(\"#112233\");")]
    [InlineData("Background = Brushes.Orange,")]
    [InlineData("var c = Color.FromRgb(0x10, 32, 0xFF);")]
    [InlineData("var c = Color.FromUInt32(0xFF102030);")]
    [InlineData("const string Accent = \"#80FF8800\";")]
    public void A_planted_colour_in_code_is_found(string code) => Assert.NotEmpty(_scanner.CodeHits(code));

    [Theory]
    [InlineData("Color.FromArgb(0x59, c.R, c.G, c.B);")]
    [InlineData("Background = Brushes.Transparent,")]
    [InlineData("// was Brushes.Orange, \"#112233\"")]
    [InlineData("_cueBrushes.Retone(w); var tag = \"#1 song\";")]
    public void A_colour_taken_from_the_theme_is_not(string code) => Assert.Empty(_scanner.CodeHits(code));

    [Theory]
    [InlineData("<Border Background=\"#112233\"/>")]
    [InlineData("<Color x:Key=\"Accent\">#FF8800</Color>")]
    [InlineData("<Border Background=\"{StaticResource SholtoAccent}\"/>")]
    [InlineData("<Border Background=\"{Binding $parent[Window].DataContext.Theme.Accent}\"/>")]
    public void A_planted_colour_in_XAML_is_found(string xaml) => Assert.NotEmpty(_scanner.XamlHits(xaml));

    [Theory]
    [InlineData("<Border Background=\"{DynamicResource SholtoAccent}\" Tag=\"Colour #1\"/>")]
    [InlineData("<Path Data=\"{StaticResource TransitionPencilIcon}\"/>")]
    [InlineData("<Path Fill=\"{Binding $parent[Button].Foreground}\"/>")]
    public void A_theme_resource_in_XAML_is_not(string xaml) => Assert.Empty(_scanner.XamlHits(xaml));

    private List<(string Key, string Where)> Found()
    {
        var root = _sources.RepoRoot();
        // The drawing of the real controller is not theme data.
        var hardware = Path.Combine(root, "src", "Sholto.Interface.Faceplate.Devices") + Path.DirectorySeparatorChar;
        var files = Directory.EnumerateFiles(Path.Combine(root, "src"), "*.*", SearchOption.AllDirectories)
            .Where(path => path.EndsWith(".cs", StringComparison.Ordinal) || path.EndsWith(".axaml", StringComparison.Ordinal))
            .Where(path => !path.StartsWith(hardware, StringComparison.Ordinal))
            .Where(path => !path.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"));

        return files
            .SelectMany(path => (path.EndsWith(".cs", StringComparison.Ordinal)
                    ? _scanner.CodeHits(File.ReadAllText(path))
                    : _scanner.XamlHits(File.ReadAllText(path)))
                .Select(hit => ($"{Path.GetFileName(path)}: {hit.Text}", $"{Path.GetRelativePath(root, path)}:{hit.Line}")))
            .ToList();
    }
}
