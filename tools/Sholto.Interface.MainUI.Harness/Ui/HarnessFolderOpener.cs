using Sholto.Interface.MainUI.Shell;

namespace Sholto.Interface.MainUI.Harness.Ui;

/// <summary>The harness never starts a file manager: an open only says it worked.</summary>
public sealed class HarnessFolderOpener : IFolderOpener
{
    public bool Open(string folder) => true;
}
