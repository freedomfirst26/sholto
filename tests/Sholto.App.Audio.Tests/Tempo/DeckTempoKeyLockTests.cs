using Xunit;
using Sholto.App.Audio.Tempo;

namespace Sholto.App.Audio.Tests.Tempo;

public sealed class DeckTempoKeyLockTests
{
    [Fact]
    public void KeyLock_is_off_by_default()
    {
        var tempo = new DeckTempo();

        Assert.False(tempo.KeyLock);
    }

    [Fact]
    public void Turning_key_lock_on_raises_KeyLockChanged_once()
    {
        var tempo = new DeckTempo();
        var raised = new List<bool>();
        tempo.KeyLockChanged += raised.Add;

        tempo.KeyLock = true;

        Assert.Equal([true], raised);
    }

    [Fact]
    public void Setting_the_same_value_again_raises_nothing()
    {
        var tempo = new DeckTempo { KeyLock = true };
        var raised = new List<bool>();
        tempo.KeyLockChanged += raised.Add;

        tempo.KeyLock = true;

        Assert.Empty(raised);
    }

    [Fact]
    public void KeyLock_never_changes_PlaybackSpeed()
    {
        var tempo = new DeckTempo { TempoRange = 0.08, TempoPosition = 1.0 };
        float before = tempo.PlaybackSpeed;
        var speeds = new List<float>();
        tempo.PlaybackSpeedChanged += speeds.Add;

        tempo.KeyLock = true;
        tempo.KeyLock = false;

        Assert.Equal(before, tempo.PlaybackSpeed);
        Assert.Empty(speeds);
    }
}
