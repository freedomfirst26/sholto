using Sholto.Interface.Controller.Midi;

namespace Sholto.Interface.Controller.Tests.Midi;

/// <summary>A port whose device goes away the moment anyone listens for it: the loss is reported before the connection is complete.</summary>
internal sealed class MortalPort : IRawMidiPort
{
    private Action? _disconnected;

    public event Action<byte, byte, byte>? MessageReceived
    {
        add { }
        remove { }
    }

    public event Action? Disconnected
    {
        add
        {
            _disconnected += value;
            value?.Invoke();
        }
        remove => _disconnected -= value;
    }

    public void Start()
    {
    }

    public void Send(byte[] bytes)
    {
    }

    public void Dispose()
    {
    }
}
