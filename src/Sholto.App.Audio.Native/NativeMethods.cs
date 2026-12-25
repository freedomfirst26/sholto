using System.Runtime.InteropServices;

namespace Sholto.App.Audio.Native;

/// <summary>libsholto_engine.so is looked for in the app's own folder, and nowhere else.</summary>
[DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
internal static unsafe partial class NativeMethods
{
}
