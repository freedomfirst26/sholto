namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>See <see cref="IDeckStemBands"/>. Stems are indexed as on the bus: 0 = drums, 1 = vocals,
/// 2 = instrumental.</summary>
public sealed class DeckStemBands(double downLevel) : IDeckStemBands
{
    private const int Stems = 3;
    private const int Drums = 0;
    private const int Vocals = 1;
    private const int Instrumental = 2;

    private readonly double _downLevel = downLevel;
    private readonly bool[] _muted = new bool[Stems];
    private readonly double[] _level = [1.0, 1.0, 1.0];

    public bool LowDown => Down(Drums);
    public bool MidDown => Down(Instrumental);
    public bool HighDown => Down(Vocals);

    public string? Tip
    {
        get
        {
            var lines = new List<string>(Stems);
            if (LowDown) lines.Add("Bass band: drums stem down");
            if (MidDown) lines.Add("Mid band: instrumental stem down");
            if (HighDown) lines.Add("High band: vocals stem down");
            return lines.Count == 0 ? null : string.Join(Environment.NewLine, lines);
        }
    }

    public bool SetMuted(int stem, bool muted)
    {
        if (stem is < 0 or >= Stems) return false;
        var before = Down(stem);
        _muted[stem] = muted;
        return Down(stem) != before;
    }

    public bool SetLevel(int stem, double level)
    {
        if (stem is < 0 or >= Stems) return false;
        var before = Down(stem);
        _level[stem] = level;
        return Down(stem) != before;
    }

    private bool Down(int stem) => _muted[stem] || _level[stem] <= _downLevel;
}
