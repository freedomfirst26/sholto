using Sholto.App.Audio.Effects;

namespace Sholto.App.Audio.Tests.Effects;

public sealed class TrimOptionsTests
{
    [Fact]
    public void Options_default_to_twelve_db_of_boost() => Assert.Equal(12.0, new TrimOptions().MaxDb);
}
