using Sholto.Data.SetLists;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Controls.SetLists;

/// <summary>All a song's still picture depends on; two equal looks are the same picture. The size is in device pixels,
/// <paramref name="Scale"/> of them to a DIP.</summary>
public sealed record SetSongStripLook(SongProfile Song, MinimapPalette Palette, WaveformPalette Waveform,
    IWaveformStyleStrategy Style, int PixelWidth, int PixelHeight, double Scale);
