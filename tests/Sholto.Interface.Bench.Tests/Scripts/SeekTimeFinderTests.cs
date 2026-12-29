using Sholto.Interface.Bench.Scripts;

namespace Sholto.Interface.Bench.Tests.Scripts;

/// <summary>A found time must land on its sample by the player's single-precision arithmetic.</summary>
public sealed class SeekTimeFinderTests
{
    private readonly SeekTimeFinder _finder = new();

    [Theory]
    [InlineData(24_000)]
    [InlineData(96_000)]
    [InlineData(288_000)]
    public void EverySample_IsLandedOn(long length)
    {
        float duration = (float)length / 2f / 48000f;

        for (long sample = 0; sample <= length - 2; sample += 2)
        {
            var time = _finder.Find(sample, duration, length);

            float seconds = Math.Clamp((float)time.TotalSeconds, 0f, duration);
            Assert.Equal(sample, (int)(seconds / duration * (float)length) / 2 * 2);
        }
    }
}
