namespace Sholto.App.Setup.Releases;

/// <summary>Where an installed Sholto lives.</summary>
/// <param name="Root">The install folder (<c>~/sholto</c>).</param>
/// <param name="AppDir">The folder the release is unpacked into (the root; the user's own files may sit beside it).</param>
/// <param name="VersionFile">The file that records the installed release tag.</param>
/// <param name="AppExecutable">The Sholto executable.</param>
/// <param name="SetupExecutable">The sholto-setup executable shipped with the app.</param>
public sealed record InstallLayout(string Root, string AppDir, string VersionFile, string AppExecutable,
    string SetupExecutable);
