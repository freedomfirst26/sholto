using Sholto.App.Setup.Releases;

namespace Sholto.App.Setup.Tests.Releases;

public sealed class InstallLayoutFactoryTests
{
    private static readonly string Home = Path.Combine(Path.GetTempPath(), "home-a");

    private readonly InstallLayoutFactory _factory = new(new SetupOptions(), Home);

    [Fact]
    public void It_installs_into_sholto_under_home()
    {
        var root = Path.Combine(Home, "sholto");

        Assert.Equal(new InstallLayout(root, root, Path.Combine(root, ".version"), Path.Combine(root, "Sholto"),
            Path.Combine(root, "sholto-setup")), _factory.Create(null));
    }

    [Fact]
    public void It_honours_a_given_folder()
    {
        var root = Path.Combine(Path.GetTempPath(), "elsewhere");

        Assert.Equal(new InstallLayout(root, root, Path.Combine(root, ".version"), Path.Combine(root, "Sholto"),
            Path.Combine(root, "sholto-setup")), _factory.Create(root));
    }
}
