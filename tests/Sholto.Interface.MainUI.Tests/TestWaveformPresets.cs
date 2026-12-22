using Sholto.Interface.MainUI.Theming;
using Sholto.TestSupport.Platform.Repository;

namespace Sholto.Interface.MainUI.Tests;

/// <summary>Builds <see cref="WaveformPresets"/> from the real bundled catalogue file.</summary>
internal sealed class TestWaveformPresets
{
    public WaveformPresets Create()
    {
        var json = File.ReadAllText(new RepoFolder().Combine("src", "Sholto.Interface.MainUI", "Themes", "waveform-presets.json"));
        return new WaveformPresets(new WaveformPresetCatalogueFactory().Create(json));
    }
}
