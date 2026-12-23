using Sholto.Data.Decks;

namespace Sholto.Interface.Controller.PlayLights;

/// <summary>What <see cref="PlayLightChase"/> knows about one deck: its loop, playhead and grid, what the lights
/// would show without the chase, and what they show now.</summary>
public sealed class DeckChaseState
{
    public bool Ending { get; set; }
    public bool LoopActive { get; set; }
    public bool LoopEditing { get; set; }
    public double Seconds { get; set; }
    public IReadOnlyList<DeckSection> Sections { get; set; } = [];
    public double FirstDownbeatSec { get; set; }
    public double BarPeriodSec { get; set; }
    public int BeatsPerBar { get; set; }
    public bool BaseSync { get; set; }
    public bool BaseIn { get; set; }
    public bool BaseOut { get; set; }
    public bool ShownSync { get; set; }
    public bool ShownIn { get; set; }
    public bool ShownOut { get; set; }
}
