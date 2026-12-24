using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;

namespace Sholto.App.ProblemReports;

/// <summary>See <see cref="ISystemSummary"/>. Reads small text files under <c>/etc</c>, <c>/proc</c> and <c>/sys</c> and
/// starts no program. <paramref name="root"/> is <c>/</c> outside tests; <paramref name="variable"/> reads an environment
/// variable; <paramref name="renderers"/> is the order the window's renderers are tried in.</summary>
public sealed class LinuxSystemSummary(string version, string renderers, string root, Func<string, string?> variable) : ISystemSummary
{
    private const double KbPerGb = 1024.0 * 1024.0;
    private const string NotKnown = "not known";

    private readonly string _version = version;
    private readonly string _renderers = renderers;
    private readonly string _root = root;
    private readonly Func<string, string?> _variable = variable;

    public IReadOnlyList<string> Lines() =>
    [
        $"Sholto {_version} ({RuntimeInformation.ProcessArchitecture}), {RuntimeInformation.FrameworkDescription}",
        $"Linux: {Value("etc/os-release", "PRETTY_NAME=") ?? NotKnown}, kernel {FirstLine("proc/sys/kernel/osrelease") ?? NotKnown}",
        $"Desktop: {_variable("XDG_CURRENT_DESKTOP") ?? NotKnown} on {_variable("XDG_SESSION_TYPE") ?? NotKnown}",
        $"Processor: {Value("proc/cpuinfo", "model name")?.TrimStart('\t', ' ', ':') ?? NotKnown}, {Environment.ProcessorCount} threads, "
            + $"AVX2 {InUse(Avx2.IsSupported)}, AVX-512 {InUse(Avx512F.IsSupported)}",
        $"Memory: {Memory()}",
        $"Graphics: {Graphics()}; renderers tried in this order: {_renderers}",
        $"Sound server: {SoundServer()}",
        $"Sound cards: {SoundCards()}",
    ];

    // What the .NET JIT uses, which is what matters for a crash in vector code: the processor may have more.
    private string InUse(bool used) => used ? "in use" : "not in use";

    private string Memory()
    {
        var total = Value("proc/meminfo", "MemTotal:")?.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return long.TryParse(total, NumberStyles.None, CultureInfo.InvariantCulture, out var kb)
            ? string.Create(CultureInfo.InvariantCulture, $"{kb / KbPerGb:F1} GB")
            : NotKnown;
    }

    // The kernel driver of each card (amdgpu, i915, nvidia...), with NVIDIA's own version when it is there.
    private string Graphics()
    {
        var drivers = Try(() => Directory.EnumerateDirectories(At("sys/class/drm"), "card*")
            .Where(card => !Path.GetFileName(card).Contains('-', StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(card => Path.GetFileName(new DirectoryInfo(Path.Combine(card, "device", "driver")).LinkTarget))
            .OfType<string>()
            .ToList());
        var cards = drivers is { Count: > 0 } ? string.Join(", ", drivers) : NotKnown;
        return FirstLine("proc/driver/nvidia/version") is { } nvidia ? $"{cards} ({nvidia})" : cards;
    }

    private string SoundServer()
    {
        if (_variable("XDG_RUNTIME_DIR") is not { Length: > 0 } runtime)
            return NotKnown;
        string[] found =
        [
            .. Try(() => File.Exists(Path.Combine(runtime, "pipewire-0"))) ? ["PipeWire"] : Array.Empty<string>(),
            .. Try(() => File.Exists(Path.Combine(runtime, "pulse", "native"))) ? ["PulseAudio (or PipeWire in its place)"] : Array.Empty<string>(),
        ];
        return found.Length == 0 ? "none found" : string.Join(", ", found);
    }

    // " 1 [DDJFLX4        ]: USB-Audio - DDJ-FLX4", then an indented line on where it is plugged in, which is not needed.
    private string SoundCards()
    {
        var cards = Try(() => File.ReadLines(At("proc/asound/cards"))
            .Select(line => line.Split("]: ", 2))
            .Where(parts => parts.Length == 2)
            .Select(parts => parts[1].Trim())
            .ToList());
        return cards is { Count: > 0 } ? string.Join("; ", cards) : "none found";
    }

    private string? FirstLine(string path) => Try(() => File.ReadLines(At(path)).FirstOrDefault()?.Trim());

    private string? Value(string path, string key) => Try(() => File.ReadLines(At(path))
        .FirstOrDefault(line => line.StartsWith(key, StringComparison.Ordinal))?[key.Length..].Trim().Trim('"'));

    private string At(string path) => Path.Combine(_root, path);

    private T? Try<T>(Func<T> read)
    {
        try { return read(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException) { return default; }
    }
}
