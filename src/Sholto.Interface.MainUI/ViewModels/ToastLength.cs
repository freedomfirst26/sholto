using Sholto.Interface.MainUI.Configuration;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>How long a toast stays up (see <see cref="ToastOptions"/>).</summary>
public enum ToastLength
{
    /// <summary>A plain confirmation.</summary>
    Brief,

    /// <summary>A toast that can be clicked.</summary>
    Action,
}
