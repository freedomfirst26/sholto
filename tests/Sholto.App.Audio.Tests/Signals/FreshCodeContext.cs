using System.Reflection;
using System.Runtime.Loader;

namespace Sholto.App.Audio.Tests.Signals;

/// <summary>Loads its own copy of this test assembly and of Sholto.App.Audio, so their methods are compiled anew by
/// whichever thread calls them first, whatever other tests ran before.</summary>
public sealed class FreshCodeContext() : AssemblyLoadContext("fresh code", isCollectible: true)
{
    private readonly HashSet<string> _own = [typeof(FreshCodeContext).Assembly.GetName().Name!, "Sholto.App.Audio"];

    /// <summary>A new <typeparamref name="T"/> from the fresh copy, seen only by reflection.</summary>
    public object Create<T>() =>
        Activator.CreateInstance(LoadFromAssemblyPath(typeof(T).Assembly.Location).GetType(typeof(T).FullName!, throwOnError: true)!)!;

    protected override Assembly? Load(AssemblyName name) =>
        name.Name is { } own && _own.Contains(own)
            ? LoadFromAssemblyPath(Path.Combine(Path.GetDirectoryName(typeof(FreshCodeContext).Assembly.Location)!, own + ".dll"))
            : null;
}
