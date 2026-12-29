namespace Sholto.Architecture.Tests;

/// <summary>A source file's lines with <c>//</c> and <c>///</c> comments removed, so a rule is not tripped by prose about it.
/// A <c>//</c> inside a string (a URL) is kept. Block comments are not handled: the code base does not use them.</summary>
public sealed class CodeLines
{
    /// <summary>Every line of <paramref name="text"/> that still holds something, with its 1-based number.</summary>
    public IEnumerable<(int Number, string Text)> Of(string text)
    {
        var lines = text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = WithoutComment(lines[i]).TrimEnd();
            if (line.Trim().Length > 0) yield return (i + 1, line);
        }
    }

    private string WithoutComment(string line)
    {
        var inString = false;
        for (var i = 0; i < line.Length; i++)
        {
            if (line[i] == '\\' && inString) i++;
            else if (line[i] == '"' && !IsCharLiteral(line, i)) inString = !inString;
            else if (!inString && line[i] == '/' && i + 1 < line.Length && line[i + 1] == '/') return line[..i];
        }
        return line;
    }

    // '"' is a character, not the start of a string.
    private bool IsCharLiteral(string line, int i) => i > 0 && i + 1 < line.Length && line[i - 1] == '\'' && line[i + 1] == '\'';
}
