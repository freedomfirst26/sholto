namespace Sholto.App.ExternalTools.Discovery;

/// <summary>
/// Builds <see cref="ExternalToolOptions"/> — the platform defaults, and the env-var
/// overrides on top of them.
///
/// Split out so the options type is a plain value: a POCO that carries settings and
/// decides nothing. Knowing what a Linux box looks like,
/// and which environment variables may override it, is a
/// separate job from being the settings — and it is a job that happens exactly once,
/// at the composition root.
/// </summary>
public sealed class ExternalToolOptionsFactory(IExternalToolCatalog catalog) : IExternalToolOptionsFactory
{
    private readonly IExternalToolCatalog _catalog = catalog;

    /// <summary>Prepended to the search directories when set, so an override binary is
    /// found before every platform default without touching <c>~/.local/bin</c>.</summary>
    public const string ToolPathVariable = "SHOLTO_TOOL_PATH";

    /// <summary>Replaces the cache root entirely when set.</summary>
    public const string CacheRootVariable = "SHOLTO_CACHE_ROOT";

    /// <summary>What the composition root calls: platform defaults with any env-var
    /// overrides applied. Both variables default to today's values, so an unset
    /// environment behaves exactly as before.
    ///
    /// Deliberately NOT extended to <c>StemWorkerTool.ModelDir</c> or the stem filenames —
    /// those are the stem worker's own pinned output contract, not a machine fact. A settable knob there would be a
    /// silent-failure mode, not a convenience.</summary>
    public ExternalToolOptions FromEnvironment()
    {
        var defaults = Linux();
        var toolPath = Environment.GetEnvironmentVariable(ToolPathVariable);
        var cacheRoot = Environment.GetEnvironmentVariable(CacheRootVariable);
        if (toolPath is null && cacheRoot is null) return defaults;

        return new ExternalToolOptions
        {
            SearchDirectories = toolPath is null
                ? defaults.SearchDirectories
                : new[] { toolPath }.Concat(defaults.SearchDirectories).ToList(),
            CacheRoot = cacheRoot ?? defaults.CacheRoot,
            Tools = defaults.Tools,
            SetupCommand = defaults.SetupCommand,
        };
    }

    /// <summary>Search order: <c>~/.local/bin</c>, <c>/usr/local/bin</c>, <c>/usr/bin</c>,
    /// then <c>PATH</c>. The installer, <c>sholto-setup</c>, searches through <see cref="ExternalToolFinder"/>
    /// itself, so its search cannot drift from the app's.</summary>
    public ExternalToolOptions Linux() => new()
    {
        SearchDirectories =
        [
            AppContext.BaseDirectory,
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin"),
            "/usr/local/bin",
            "/usr/bin",
        ],
        Tools = _catalog.All,
        CacheRoot = DefaultCacheRoot(),
        SetupCommand = "./" + ExternalToolNames.Setup,
    };

    private string DefaultCacheRoot() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "sholto");
}
