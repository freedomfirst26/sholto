using System.Reflection;
using System.Runtime.CompilerServices;
using Sholto.Data.Messaging;

namespace Sholto.Architecture.Tests;

/// <summary>Only three kinds of message cross the bus, all declared in Sholto.Data: a Command ("do this"), a Query ("I want
/// to know") and an Event ("this happened"). The bus's own signatures already refuse a class.</summary>
public sealed class MessageKindTests
{
    private readonly AssemblyReferences _assemblies = new();

    [Fact]
    public void Every_message_is_a_readonly_record_struct_in_Sholto_Data()
    {
        var messages = _assemblies.Production().SelectMany(_assemblies.TypesOf).Where(IsMessage).ToList();
        Assert.NotEmpty(messages);

        var offenders = messages.Select(ProblemWith).OfType<string>().ToList();

        Assert.True(offenders.Count == 0,
            "A Command, Query or Event is a readonly record struct in Sholto.Data.\n"
            + "Fix: public readonly record struct SeekDeck(int Deck, double Seconds, Origin Origin) : ICommand;\n  " + string.Join("\n  ", offenders));
    }

    [Fact]
    public void Planted_messages_are_told_apart()
    {
        // This assembly is not Sholto.Data, so even a well-made message here is in the wrong place.
        Assert.Contains("not a readonly record struct", ProblemWith(typeof(LooseEvent)));
        Assert.Contains("declared in Sholto.Architecture.Tests", ProblemWith(typeof(SoundEvent)));
        Assert.Null(ProblemWith(typeof(Sholto.Data.Decks.SeekDeck)));
    }

    private static bool IsMessage(Type type) =>
        !type.IsInterface && !type.IsGenericTypeDefinition
        && type.GetInterfaces().Any(i => i == typeof(ICommand) || i == typeof(IEvent) || (i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IQuery<>)));

    private static string? ProblemWith(Type type)
    {
        if (!type.IsValueType || !type.IsDefined(typeof(IsReadOnlyAttribute), inherit: false) || !IsRecordStruct(type))
            return $"{type.FullName}: not a readonly record struct";
        var home = type.Assembly.GetName().Name;
        return home == "Sholto.Data" ? null : $"{type.FullName}: declared in {home}";
    }

    // A record struct carries a compiler-written PrintMembers.
    private static bool IsRecordStruct(Type type) =>
        type.GetMethod("PrintMembers", BindingFlags.Instance | BindingFlags.NonPublic)?.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false) == true;

    private record struct LooseEvent(int Deck) : IEvent;

    private readonly record struct SoundEvent(int Deck) : IEvent;
}
