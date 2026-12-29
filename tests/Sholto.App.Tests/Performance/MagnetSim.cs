using Sholto.Data.Messaging;
using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.App.Performance;

namespace Sholto.App.Tests.Performance;

internal sealed class MagnetSim
{
    public DeckSessionRig D1, D2;
    public SettableFrameClock Clock = new();
    public StubJogRecency Rec = new();
    public IMagnalockSwitch Magnalock = new MagnalockSwitch(new DataBus(new ThrowingFailureSink()), Options.Create(new MagnetismOptions()));
    public IMagnetSnap M;
    public List<string> Links = new();
    public List<(int deck, double sec, double t)> Seeks = new();
    public double T;
    public RecordingLogFactory Logs = new();
    /// <summary>0: play positions move smoothly every frame. Otherwise they move only in the audio callback, this many
    /// frames at a time (960 = 20 ms, the desk's PipeWire period), on the callback's own timeline.</summary>
    public int PeriodFrames;
    /// <summary>With <see cref="PeriodFrames"/>, 1 or more: the last callback falling due during a frame lands in the
    /// middle of the magnet's update instead, right before its <c>TearAtRead</c>-th read of a play position (either
    /// deck): when that falls between the reads of the two decks, the pair is torn by one period.</summary>
    public int TearAtRead;
    private int _reads;
    private double _nextCallback;
    private bool _callbackPending;
    public MagnetSim(double bpm1, double pos1, double bpm2, double pos2, double range = 0.16, MagnetismOptions? opt = null)
    {
        var rig = new PhaseDeckRig();
        D1 = rig.Create(bpm1, 0.5, pos1);
        D2 = rig.Create(bpm2, 0.5, pos2);
        D1.Session.SetTempoRange(range);
        D2.Session.SetTempoRange(range);
        Wire(D1, 1); Wire(D2, 2);
        M = new MagnetSnapFactory().Create(new MagnetSimDecks(D1.Session, D2.Session), Rec, new BeatPositionReader(), Clock,
            Options.Create(opt ?? new MagnetismOptions()), Logs.Create("Magnet"), new BarPhaseError(), Magnalock);
        Action onRead = () =>
        {
            if (!_callbackPending || ++_reads < TearAtRead) return;
            _callbackPending = false;
            Callback();
        };
        ((ScriptedPorts)D1.Ports).ScriptedPlayhead.OnRead = onRead;
        ((ScriptedPorts)D2.Ports).ScriptedPlayhead.OnRead = onRead;
        M.LinkChanged += l => Links.Add($"{T:F3}s {l}");
    }
    private void Wire(DeckSessionRig r, int n)
    {
        var p = (ScriptedPorts)r.Ports;
        p.Spy.OnSeek = s => { p.ScriptedPlayhead.PositionFrames += (long)Math.Round(s * 48000); Seeks.Add((n, s, T)); };
    }
    public void Step(double ms = 16)
    {
        T += ms / 1000;
        Clock.Now += TimeSpan.FromMilliseconds(ms);
        if (PeriodFrames == 0)
        {
            Adv(D1, ms); Adv(D2, ms);
        }
        else
        {
            double period = PeriodFrames / 48000.0;
            while (_nextCallback + period <= T)
            {
                // Every callback but the last one due before this frame has landed already.
                _nextCallback += period;
                if (TearAtRead > 0 && _nextCallback + period > T) { _callbackPending = true; _reads = 0; }
                else Callback();
            }
        }
        M.Update();
        if (_callbackPending) { _callbackPending = false; Callback(); }
    }

    /// <summary>One audio callback: each playing deck consumes one period at its rate.</summary>
    private void Callback()
    {
        double ms = PeriodFrames / 48.0;
        Adv(D1, ms); Adv(D2, ms);
    }

    /// <summary>The magnet's lock lines ("snap:" with a seek, "lock:" without one).</summary>
    public int Locks => Logs.Lines.Count(l => l.Message.StartsWith("snap:") || l.Message.StartsWith("lock:"));
    public void Run(double seconds) { for (double t = 0; t < seconds; t += 0.016) Step(); }
    private static void Adv(DeckSessionRig r, double ms)
    {
        var s = r.Session;
        if (!s.Loading.IsPlaying) return;
        double rate = s.Tempo.PlaybackSpeed;
        ((ScriptedPorts)r.Ports).ScriptedPlayhead.PositionFrames += (long)Math.Round(ms / 1000 * rate * 48000);
    }
    public double ErrMs()
    {
        var bp = new BeatPositionReader();
        var p1 = bp.Read(D1.Session); var p2 = bp.Read(D2.Session);
        return p1.Valid && p2.Valid ? new BarPhaseError().Ms(p2, p1, D1.Session.SourceBpm * D1.Session.Tempo.PlaybackSpeed) : double.NaN;
    }
    public void Jog(int deck, double nudgeSec)
    {
        Rec.LastJoggedDeck = deck; Rec.LastJogAt = Clock.Now;
        if (deck == 1) Rec.LastJogAt1 = Clock.Now; else Rec.LastJogAt2 = Clock.Now;
        var r = deck == 1 ? D1 : D2;
        ((ScriptedPorts)r.Ports).ScriptedPlayhead.PositionFrames += (long)Math.Round(nudgeSec * 48000);
    }
}

