using Sholto.App.Audio.Native;
using Sholto.Host.Crash;
using Sholto.Host.Stacks;

namespace Sholto.Host.Tests;

/// <summary>Without a usable sound engine the composed app is the window that says so.</summary>
[Collection(ComposedAppCollection.Name)]
public class SoundEngineMissingTests
{
    [Fact]
    public void A_refused_library_starts_the_window_instead_of_the_app()
    {
        var factory = new AppStackFactory(
            new CrashLogLocator(Path.Combine(Path.GetTempPath(), "sholto-missing-logs-" + Guid.NewGuid().ToString("N"))),
            engineLibrary: new RefusedLibraryFactory());

        Assert.IsType<SoundEngineMissingStartup>(factory.CreateStartup());
    }

    private sealed class RefusedLibraryFactory : IEngineLibraryFileFactory
    {
        public IEngineLibraryFile Create() => new Refused();

        private sealed class Refused : IEngineLibraryFile
        {
            public string? Refusal() => "not there";
        }
    }
}
