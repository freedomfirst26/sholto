using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Tests;

/// <summary>A toast wait that never ends: the toast stays up for the whole test.</summary>
internal sealed class NeverToastDelay : IToastDelay
{
    public void After(ToastLength length, Action elapsed)
    {
    }
}
