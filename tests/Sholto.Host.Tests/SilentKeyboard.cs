using Avalonia.Input;
using Sholto.Interface.Keyboard;

namespace Sholto.Host.Tests;

/// <summary>A keyboard nobody types on.</summary>
internal sealed class SilentKeyboard : IKeyboard
{
    public event Action<KeyEventArgs>? KeyPressed { add { } remove { } }
}
