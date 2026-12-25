using System.Text.RegularExpressions;

namespace Sholto.Architecture.Tests;

/// <summary>Finds, in one file's text, the class whose only constructor does nothing but copy its parameters into members:
/// a primary constructor says the same without the copying. Known false negatives: nested classes, and constructors that
/// also call <c>base(...)</c>.</summary>
public sealed partial class AssignOnlyConstructorScanner
{
    private readonly CodeLines _lines = new();

    [GeneratedRegex(@"^(?<access>public|internal)?\s*(?:(?:sealed|abstract|partial)\s+)*class\s+(?<name>\w+)", RegexOptions.Multiline)]
    private static partial Regex ClassLine();

    [GeneratedRegex(@"^\s*(?:this\.)?\w+\s*=\s*(?<from>\w+)(?:\.Value)?\s*$")]
    private static partial Regex CopiesOne();

    /// <summary>The name of the class that should use a primary constructor, or null.</summary>
    public string? Offender(string text)
    {
        var code = string.Join("\n", _lines.Of(text).Select(line => line.Text));
        var type = ClassLine().Match(code);
        if (!type.Success) return null;
        var name = type.Groups["name"].Value;

        var constructors = Regex.Matches(code, $@"^    (?<access>public|internal|protected|private)\s+{name}\s*\((?<parameters>(?>[^()]|(?<open>\()|(?<-open>\)))*)\)(?<rest>\s*(?::|=>|\{{))",
            RegexOptions.Multiline);
        // A primary constructor has the class's own access, so an internal constructor on a public class has to stay.
        var access = type.Groups["access"].Value is { Length: > 0 } written ? written : "internal";
        if (constructors.Count != 1 || constructors[0].Groups["access"].Value != access) return null;

        var parameters = Regex.Matches(constructors[0].Groups["parameters"].Value, @"(\w+)\s*(?:=[^,]*)?(?:,|$)").Select(match => match.Groups[1].Value).ToHashSet();
        var body = Body(code, constructors[0]);
        return parameters.Count > 0 && body.Count > 0 && body.All(line => CopiesOne().Match(line) is { Success: true } copy && parameters.Contains(copy.Groups["from"].Value))
            ? name
            : null;
    }

    // The statements of the constructor; none when it calls base(...) or this(...).
    private List<string> Body(string code, Match constructor)
    {
        var start = constructor.Index + constructor.Length;
        var opening = constructor.Groups["rest"].Value.Trim();
        var end = opening switch
        {
            "{" => ClosingBrace(code, start),
            "=>" => code.IndexOf(';', start),
            _ => -1,
        };
        return end < 0 ? [] : code[start..end].Split(';').Where(statement => statement.Trim().Length > 0).ToList();
    }

    private int ClosingBrace(string code, int start)
    {
        var depth = 1;
        for (var i = start; i < code.Length; i++)
        {
            if (code[i] == '{') depth++;
            else if (code[i] == '}' && --depth == 0) return i;
        }
        return -1;
    }
}
