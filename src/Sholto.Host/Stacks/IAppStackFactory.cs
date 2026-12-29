using Sholto.Interface.MainUI.Lifecycle;

namespace Sholto.Host.Stacks;

public interface IAppStackFactory
{
    AppStack Create();

    /// <summary>The app, or the window that says it cannot play sound.</summary>
    IApplicationStartup CreateStartup();
}
