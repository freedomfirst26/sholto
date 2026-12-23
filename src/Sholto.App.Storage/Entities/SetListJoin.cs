using Sholto.Data.SetLists;

namespace Sholto.App.Storage.Entities;

/// <summary>The planned join between two places of a set. The pair is the key: a join whose two songs are not neighbours
/// now is kept, and counts again when they meet. Bars are 0-based from the first downbeat; the seconds and BPM are what
/// the bars meant when saved.</summary>
internal sealed class SetListJoin
{
    public Guid FromEntryId { get; set; }
    public Guid ToEntryId { get; set; }
    public int FromBar { get; set; }
    public int ToBar { get; set; }
    public int LengthBars { get; set; }
    public JoinStyle Style { get; set; }
    public double FromSec { get; set; }
    public double ToSec { get; set; }
    public double FromBpm { get; set; }
    public double ToBpm { get; set; }
    public string Note { get; set; } = "";

    public SetListEntry FromEntry { get; set; } = null!;
    public SetListEntry ToEntry { get; set; } = null!;
}
