using Sholto.Interface.Controller.Mappings.Ddj1000;
using Sholto.Interface.Controller.Mappings.Ddj1000Srt;
using Sholto.Interface.Controller.Mappings.Ddj200;
using Sholto.Interface.Controller.Mappings.Ddj400;
using Sholto.Interface.Controller.Mappings.Ddj800;
using Sholto.Interface.Controller.Mappings.DdjFlx10;
using Sholto.Interface.Controller.Mappings.DdjFlx4;
using Sholto.Interface.Controller.Mappings.DdjFlx6;
using Sholto.Interface.Controller.Mappings.DdjSb3;
using Sholto.Interface.Controller.Mappings.DdjSr2;
using Sholto.Interface.Controller.Mappings.DdjSx3;
using Sholto.Interface.Controller.Mappings.DjControlInpulse200;
using Sholto.Interface.Controller.Mappings.DjControlInpulse300;
using Sholto.Interface.Controller.Mappings.DjControlInpulse500;
using Sholto.Interface.Controller.Mappings.DjControlStarlight;
using Sholto.Interface.Controller.Mappings.MixtrackPlatinumFx;
using Sholto.Interface.Controller.Mappings.MixtrackProFx;
using Sholto.Interface.Controller.Mappings.PartyMix;

namespace Sholto.Interface.Controller.Mappings;

/// <summary>Configuration for every supported controller — one property per
/// device. Add a property here when you add a device.</summary>
public sealed class ControllerMappingsOptions
{
    public DdjFlx4Options DdjFlx4 { get; set; } = new();

    public Ddj400Options Ddj400 { get; set; } = new();

    public DdjSb3Options DdjSb3 { get; set; } = new();

    public DdjSr2Options DdjSr2 { get; set; } = new();

    public DdjSx3Options DdjSx3 { get; set; } = new();

    public DdjFlx10Options DdjFlx10 { get; set; } = new();

    public Ddj1000Options Ddj1000 { get; set; } = new();

    public DdjFlx6Options DdjFlx6 { get; set; } = new();

    public Ddj800Options Ddj800 { get; set; } = new();

    public Ddj1000SrtOptions Ddj1000Srt { get; set; } = new();

    public Ddj200Options Ddj200 { get; set; } = new();

    public DjControlInpulse300Options DjControlInpulse300 { get; set; } = new();

    public DjControlInpulse200Options DjControlInpulse200 { get; set; } = new();

    public DjControlInpulse500Options DjControlInpulse500 { get; set; } = new();

    public DjControlStarlightOptions DjControlStarlight { get; set; } = new();

    public MixtrackProFxOptions MixtrackProFx { get; set; } = new();

    public MixtrackPlatinumFxOptions MixtrackPlatinumFx { get; set; } = new();

    public PartyMixOptions PartyMix { get; set; } = new();
}
