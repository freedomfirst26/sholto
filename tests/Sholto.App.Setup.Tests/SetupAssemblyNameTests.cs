using System.Xml.Linq;
using Sholto.App.ExternalTools;
using Sholto.TestSupport.Platform.Repository;

namespace Sholto.App.Setup.Tests;

/// <summary>The installer's executable name is written in three places that must agree: the exe project, the name the
/// app looks for, and the release (which ships sholto-setup / sholto-setup.exe).</summary>
public sealed class SetupAssemblyNameTests
{
    [Fact]
    public void The_exe_is_named_what_the_app_and_release_call_it()
    {
        var project = XDocument.Load(new RepoFolder().Combine("src", "Sholto.Setup", "Sholto.Setup.csproj"));
        var assemblyName = project.Descendants("AssemblyName").Single().Value;

        Assert.Equal("sholto-setup", ExternalToolNames.Setup);
        Assert.Equal(ExternalToolNames.Setup, assemblyName);
    }

    [Fact]
    public void The_built_exe_is_beside_the_tests_under_that_name()
    {
        Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, ExternalToolNames.Setup + ".dll")));
    }
}
