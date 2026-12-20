using Sholto.Interface.MainUI.Shell;

namespace Sholto.Interface.MainUI.Tests;

/// <summary>Records each folder it is asked to open and answers <see cref="Succeeds"/>; never starts a file manager.</summary>
internal sealed class FakeFolderOpener : IFolderOpener
{
    public List<string> Opened { get; } = [];

    public bool Succeeds { get; set; } = true;

    public bool Open(string folder)
    {
        Opened.Add(folder);
        return Succeeds;
    }
}
