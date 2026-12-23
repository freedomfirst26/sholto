using Sholto.Interface.MainUI.Theming;
using Sholto.TestSupport.Platform.Repository;

namespace Sholto.Interface.MainUI.Tests;

/// <summary>Builds <see cref="ThemeDefaults"/> from the real bundled defaults.json.</summary>
internal sealed class TestThemeDefaults
{
    public ThemeDefaults Create()
    {
        var json = File.ReadAllText(new RepoFolder().Combine("src", "Sholto.Interface.MainUI", "Themes", "defaults.json"));
        return new ThemeDefaults(new ThemeDefaultColoursFactory().Create(json));
    }
}
