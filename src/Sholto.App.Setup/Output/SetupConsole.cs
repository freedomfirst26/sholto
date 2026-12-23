namespace Sholto.App.Setup.Output;

/// <summary>The real <see cref="ISetupConsole"/>: writes indented, glyph-marked lines to <c>output</c> and reads
/// answers from <c>input</c>. Whether a person is there to answer (<c>canAsk</c>: a terminal, no <c>CI</c>, no
/// <c>--yes</c>) is decided by the composition root.</summary>
public sealed class SetupConsole(TextWriter output, TextReader input, bool canAsk) : ISetupConsole
{
    private const string OkGlyph = "✓";
    private const string InfoGlyph = "·";
    private const string WarnGlyph = "✗";

    private readonly TextWriter _output = output;
    private readonly TextReader _input = input;
    private readonly bool _canAsk = canAsk;

    public bool CanAsk => _canAsk;

    public void Heading(string text)
    {
        _output.WriteLine();
        _output.WriteLine(text);
        _output.Flush();
    }

    public void Ok(string text) => Line(OkGlyph, text);

    public void Info(string text) => Line(InfoGlyph, text);

    public void Warn(string text) => Line(WarnGlyph, text);

    public bool Confirm(string question)
    {
        if (!_canAsk) return false;

        _output.Write("  " + question + " [y/N] ");
        _output.Flush();
        var answer = _input.ReadLine()?.Trim();
        return string.Equals(answer, "y", StringComparison.OrdinalIgnoreCase)
            || string.Equals(answer, "yes", StringComparison.OrdinalIgnoreCase);
    }

    private void Line(string glyph, string text)
    {
        _output.WriteLine("  " + glyph + " " + text);
        _output.Flush();
    }
}
