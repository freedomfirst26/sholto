using Sholto.Interface.Controller.Mappings.Ddj400;
using Sholto.Interface.Controller.Mappings.DdjFlx4;
using Sholto.Interface.Controller.Mappings.HerculesDj;
using Sholto.Interface.Controller.Mappings.NumarkDj;
using Sholto.Interface.Controller.Mappings.PioneerDdj;

namespace Sholto.Interface.Controller.Mappings;

/// <summary>
/// The one place supported devices are listed. To add a controller, create a
/// folder beside <c>DdjFlx4</c>, add its options property to
/// <see cref="ControllerMappingsOptions"/>, and add one entry to
/// <see cref="Mappings"/>. A Pioneer DJ, Hercules or Numark unit usually needs only an
/// options class: see <see cref="PioneerDdjOptions"/>, <see cref="HerculesDjOptions"/> and
/// <see cref="NumarkDjOptions"/>. The composition root hands the result to <see cref="MappingRegistry"/>.
/// </summary>
public sealed class ControllerMappingCatalog(ControllerMappingsOptions options)
{
    private readonly ControllerMappingsOptions _options = options;

    /// <summary>One mapping per supported device, built from the configured options. The order is the order of
    /// preference: with several plugged in, the first one listed is used, for its MIDI and for its sound card.</summary>
    public IReadOnlyList<IControllerMapping> Mappings =>
    [
        new DdjFlx4Mapping(_options.DdjFlx4),
        new Ddj400Mapping(_options.Ddj400),
        new PioneerDdjMapping(_options.DdjSb3),
        new PioneerDdjMapping(_options.DdjSr2),
        new PioneerDdjMapping(_options.DdjSx3),
        new PioneerDdjMapping(_options.DdjFlx10),
        new PioneerDdjMapping(_options.Ddj1000),
        new PioneerDdjMapping(_options.DdjFlx6),
        new PioneerDdjMapping(_options.Ddj800),
        new PioneerDdjMapping(_options.Ddj1000Srt),
        new PioneerDdjMapping(_options.Ddj200),
        new HerculesDjMapping(_options.DjControlInpulse300),
        new HerculesDjMapping(_options.DjControlInpulse200),
        new HerculesDjMapping(_options.DjControlInpulse500),
        new HerculesDjMapping(_options.DjControlStarlight),
        new NumarkDjMapping(_options.MixtrackProFx),
        new NumarkDjMapping(_options.MixtrackPlatinumFx),
        new NumarkDjMapping(_options.PartyMix),
    ];
}
