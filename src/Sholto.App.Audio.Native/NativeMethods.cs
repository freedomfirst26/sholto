using System.Runtime.InteropServices;

// libsholto_engine.so is looked for in the app's own folder.
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]

namespace Sholto.App.Audio.Native;

/// <summary>The engine's C interface; the declarations are generated (<c>NativeMethods.g.cs</c>).</summary>
internal static unsafe partial class NativeMethods
{
}
