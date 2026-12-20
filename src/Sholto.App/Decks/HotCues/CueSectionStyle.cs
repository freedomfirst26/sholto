using Microsoft.Extensions.Options;
using Sholto.Data;

namespace Sholto.App.Decks.HotCues;

/// <summary>See <see cref="ICueSectionStyle"/>. The name is the section kind's word plus the ordinal of that kind
/// among the deck's sections, so the second drop is "DROP 2".</summary>
public sealed class CueSectionStyle(IOptions<HotCueOptions> options) : ICueSectionStyle
{
    /// <summary>Slack so a cue snapped exactly onto a section's first bar still counts as inside it.</summary>
    private const double EdgeToleranceSec = 0.001;

    private readonly HotCueOptions _options = options.Value;

    public CueSectionLook? Describe(IDeckSession deck, double sec)
    {
        var grid = deck.SectionGrid;
        var sections = deck.Sections;
        if (!_options.ColourBySection || grid.IsEmpty || sections.Count == 0) return null;
        for (int i = 0; i < sections.Count; i++)
        {
            var section = sections[i];
            if (sec + EdgeToleranceSec < grid.DownbeatAt(section.StartBar) || sec + EdgeToleranceSec >= grid.DownbeatAt(section.EndBar))
                continue;
            var kind = Enum.Parse<DeckSectionKind>(section.Kind.ToString());
            int ordinal = 1;
            for (int j = 0; j < i; j++)
                if (sections[j].Kind == section.Kind) ordinal++;
            var colour = _options.SectionColours.TryGetValue(kind, out var c) ? c : _options.DefaultColour;
            var word = _options.SectionNames.TryGetValue(kind, out var w) ? w : kind.ToString().ToUpperInvariant();
            return new CueSectionLook(colour, $"{word} {ordinal}");
        }
        return null;
    }
}
