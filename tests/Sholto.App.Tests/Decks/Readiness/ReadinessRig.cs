using System.Reflection;
using Sholto.App.Analysis.Stems;
using Sholto.App.Decks;
using Sholto.App.Decks.Readiness;
using Sholto.App.Library;
using Sholto.App.Tests.TestDoubles;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;

namespace Sholto.App.Tests.Decks.Readiness;

/// <summary>A real deck session in any <see cref="DeckSituation"/>, and the readiness gate in front of a handler that counts what it
/// lets through. A command is built from its type, so the same rig takes every deck command there is.</summary>
internal sealed class ReadinessRig
{
    private static readonly Track Old = new("/music/old.mp3", "Old", "Artist", TimeSpan.FromMinutes(3));
    private static readonly Track New = new("/music/new.mp3", "New", "Artist", TimeSpan.FromMinutes(3));

    private readonly ScriptedPorts _ports = new(new TestDeckFactory().Create());
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly RecordingHandler<DeckNotReady> _refusals = new();

    public ReadinessRig(DeckSituation situation)
    {
        Deck = new DeckSessionRig(_ports).Session;
        var other = new DeckSessionRig(new ScriptedPorts(new TestDeckFactory().Create()), 1).Session;
        Registry = new ReadinessGatedCommandRegistry(_bus, new DeckReadiness(new DeckPair(Deck, other), _bus), new DeckCommandPolicies());
        _bus.Subscribe(_refusals);
        Put(situation);
    }

    public IDeckSession Deck { get; }

    public ReadinessGatedCommandRegistry Registry { get; }

    public IReadOnlyList<DeckNotReady> Refusals => _refusals.Received;

    /// <summary>Sends a command of this type to deck 1 (the press of a held control, unless <paramref name="release"/>); true when it reached its handler.</summary>
    public bool Reaches(Type command, bool release = false) =>
        (bool)GetType().GetMethod(nameof(Send), BindingFlags.Instance | BindingFlags.NonPublic)!
            .MakeGenericMethod(command).Invoke(this, [Build(command, release)])!;

    private bool Send<T>(T command) where T : struct, ICommand
    {
        var handler = new CountingCommandHandler<T>();
        Registry.Register(handler);
        _bus.Send(command);
        return handler.Count == 1;
    }

    /// <summary>The command with deck 1, "pressed" for every yes/no it asks, and the default of anything else.</summary>
    private object Build(Type command, bool release)
    {
        var constructor = command.GetConstructors().MaxBy(c => c.GetParameters().Length)!;
        return constructor.Invoke([.. constructor.GetParameters().Select(p => Value(p.ParameterType, release))]);
    }

    private object? Value(Type type, bool release) =>
        type == typeof(bool) ? !release : type.IsValueType ? Activator.CreateInstance(type) : null;

    private void Put(DeckSituation situation)
    {
        switch (situation)
        {
            case DeckSituation.Loading:
                Deck.BeginLoad(New);
                break;
            case DeckSituation.LoadingOverStopped:
            case DeckSituation.LoadingOverPlaying:
                Deck.LoadTrack(Old, Old.FilePath, []);
                _ports.ScriptedLoading.IsPlaying = situation == DeckSituation.LoadingOverPlaying;
                Deck.BeginLoad(New);
                break;
            case DeckSituation.LoadedNoStems:
                Deck.LoadTrack(New, New.FilePath, []);
                break;
            case DeckSituation.LoadedWithStems:
                Deck.LoadTrack(New, New.FilePath, []);
                _ports.ScriptedLoading.Analysis.Set(new StemPaths("/stems"));
                break;
            case DeckSituation.Failed:
                Deck.BeginLoad(New);
                Deck.LoadFailed();
                break;
        }
    }
}
