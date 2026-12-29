using Sholto.Data.Logging;

namespace Sholto.App.Audio.Native;

/// <summary>The one engine of the run, its buffer loans and the gate every call into it goes through. <see cref="Handle"/>
/// is 0 until <see cref="Create"/>. <c>sh_engine_destroy</c> has to be the last call on a handle, which the gate
/// guarantees: a caller reads <see cref="Handle"/> and uses it under <see cref="Gate"/>.</summary>
internal sealed class NativeEngineSession(INativeEngineApi api, sh_engine_config config, BufferLoans loans, ILog log)
{
    private readonly INativeEngineApi _api = api;
    private readonly sh_engine_config _config = config;
    private readonly BufferLoans _loans = loans;
    private readonly ILog _log = log;
    private readonly List<INativeSessionMember> _members = [];
    private bool _faultLogged;

    public Lock Gate { get; } = new();

    public INativeEngineApi Api => _api;

    public BufferLoans Loans => _loans;

    public nint Handle { get; private set; }

    /// <summary>The sound card went away. Cleared when a device is next started.</summary>
    public bool DeviceLost { get; set; }

    public int SampleRate => (int)_config.sample_rate;

    /// <summary>The engine caught a panic: it is silent and refuses orders until it is replaced.</summary>
    public bool IsFaulted
    {
        get
        {
            lock (Gate) return Handle != 0 && _api.ReadEngine(Handle).Faulted;
        }
    }

    public void Join(INativeSessionMember member)
    {
        lock (Gate)
        {
            _members.Add(member);
            if (Handle != 0) member.Replay();
        }
    }

    /// <summary>Creates the engine and tells it what every member wants. Does nothing when there is one.</summary>
    /// <exception cref="InvalidOperationException">The library refused.</exception>
    public void Create()
    {
        lock (Gate)
        {
            if (Handle != 0) return;
            var status = _api.Create(_config, out var engine);
            if (status != NativeMethods.SH_OK || engine == 0)
                throw new InvalidOperationException($"the native engine could not be created ({status}): {_api.LastError()}");
            Handle = engine;
            _faultLogged = false;
            foreach (var member in _members) member.Replay();
        }
    }

    /// <summary>Destroys the engine, and only then ends every loan.</summary>
    public void Destroy()
    {
        lock (Gate)
        {
            if (Handle == 0) return;
            var status = _api.Destroy(Handle);
            Handle = 0;
            if (status != NativeMethods.SH_OK)
            {
                // Nothing says the library let go: keep every pin rather than risk a read of freed memory.
                _log.Error($"destroying the native engine failed ({status}): {_api.LastError()}; {_loans.Outstanding} buffers stay pinned");
                return;
            }
            _loans.EndAll();
        }
    }

    /// <summary>A fresh engine holding what the old one did: the way out of a fault.</summary>
    public void Restart()
    {
        lock (Gate)
        {
            if (Handle != 0)
            {
                foreach (var member in _members) member.Capture();
                Destroy();
            }
            Create();
        }
    }

    /// <summary>Whether a call succeeded; a failure is logged, a fault only once. Call under <see cref="Gate"/>.</summary>
    public bool Check(int status, string what)
    {
        if (status == NativeMethods.SH_OK) return true;
        if (status == NativeMethods.SH_ERR_FAULTED)
        {
            if (_faultLogged) return false;
            _faultLogged = true;
        }
        _log.Warn($"native engine: {what} failed ({status}): {_api.LastError()}");
        return false;
    }
}
