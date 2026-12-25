namespace Sholto.App.Audio.Native;

/// <summary>Whether the library can be used here: it loads, speaks this version, lays out every struct as this side
/// does, and creates an engine from the configuration.</summary>
internal sealed unsafe class NativeEngineProbe(INativeEngineApi api, INativeEngineConfigFactory config)
{
    private readonly INativeEngineApi _api = api;
    private readonly INativeEngineConfigFactory _config = config;

    /// <summary>The struct sizes on this side, in <c>sh_abi_sizes</c> order.</summary>
    public IReadOnlyList<uint> ExpectedSizes() =>
    [
        (uint)sizeof(sh_options),
        (uint)sizeof(sh_engine_config),
        (uint)sizeof(sh_device_info),
        (uint)sizeof(sh_device_config),
        (uint)sizeof(sh_buffer),
        (uint)sizeof(sh_effect_param_info),
        (uint)sizeof(sh_deck_state),
        (uint)sizeof(sh_engine_state),
        (uint)sizeof(sh_event),
    ];

    /// <summary>Why the library cannot be used, or null when it can.</summary>
    public string? Refusal()
    {
        try
        {
            var version = _api.AbiVersion();
            if (version != NativeMethods.SH_ABI_VERSION)
                return $"the library speaks interface version {version}, Sholto speaks {NativeMethods.SH_ABI_VERSION}";

            var expected = ExpectedSizes();
            var sizes = new uint[expected.Count];
            var status = _api.StructSizes(sizes);
            if (status != NativeMethods.SH_OK) return $"the library would not give its struct sizes ({status}): {_api.LastError()}";
            if (!sizes.SequenceEqual(expected))
                return $"struct sizes differ: library {string.Join(',', sizes)}, Sholto {string.Join(',', expected)}";

            status = _api.Create(_config.Create(), out var engine);
            if (status != NativeMethods.SH_OK || engine == 0)
                return $"the library would not create an engine ({status}): {_api.LastError()}";
            _api.Destroy(engine);
            return null;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            return $"the library could not be loaded: {ex.Message}";
        }
    }
}
