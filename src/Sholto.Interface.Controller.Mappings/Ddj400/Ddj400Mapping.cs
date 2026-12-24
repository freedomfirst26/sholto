using Sholto.Interface.Controller.Mappings.PioneerDdj;

namespace Sholto.Interface.Controller.Mappings.Ddj400;

/// <summary>Pioneer DDJ-400 mapping. <b>Experimental: written from the maker's published MIDI list and never tried on a
/// real unit.</b> See <see cref="PioneerDdjMapping"/>; every wire number lives in <see cref="Ddj400Options"/>.</summary>
public sealed class Ddj400Mapping(Ddj400Options? options = null) : PioneerDdjMapping(options ?? new Ddj400Options());
