using System.Text.RegularExpressions;

namespace Sholto.Architecture.Tests;

/// <summary>Finds colours written into the code or the XAML instead of taken from the theme.</summary>
public sealed partial class ColourLiteralScanner
{
    private readonly CodeLines _lines = new();

    // "#RGB" to "#AARRGGBB" in quotes; Color.Parse and Brush.Parse; Color.FromRgb/FromArgb/FromUInt32 given only numbers;
    // and named colours. Transparent is allowed: it is the absence of a colour.
    [GeneratedRegex("""
        "\#[0-9A-Fa-f]{3,8}"
        | \b(?:Color|Brush|SolidColorBrush)\.Parse\(
        | \bColor\.From(?:Rgb|Argb|UInt32)\(\s*(?:0x[0-9A-Fa-f]+|\d+)(?:\s*,\s*(?:0x[0-9A-Fa-f]+|\d+))*\s*\)
        | \b(?:Colors|Brushes)\.(?!Transparent\b)[A-Z]\w+
        """, RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex InCode();

    // A hex value in an attribute or as an element's content, or the theme reached with StaticResource (which keeps the old
    // theme's colour when the theme changes) or through $parent (which goes stale under Fluent's hover and menu states).
    [GeneratedRegex("""["'>]\s*\#[0-9A-Fa-f]{3,8}\s*["'<]|\{StaticResource\s+Sholto\w+|\$parent\[\w+\]\.DataContext\.Theme\.\w+""")]
    private static partial Regex InXaml();

    /// <summary>The colour literals in one C# file's text.</summary>
    public IReadOnlyList<(int Line, string Text)> CodeHits(string text) =>
        _lines.Of(text)
            .SelectMany(line => InCode().Matches(line.Text).Select(match => (line.Number, match.Value)))
            .ToList();

    /// <summary>The colour literals in one .axaml file's text.</summary>
    public IReadOnlyList<(int Line, string Text)> XamlHits(string text) =>
        text.Split('\n')
            .SelectMany((line, index) => InXaml().Matches(line).Select(match => (index + 1, match.Value.Trim('"', '\'', '>', '<', ' '))))
            .ToList();
}
