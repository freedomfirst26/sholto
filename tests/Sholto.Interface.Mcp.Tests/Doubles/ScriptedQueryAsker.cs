using Sholto.Data.Messaging;

namespace Sholto.Interface.Mcp.Tests.Doubles;

/// <summary>Answers each query type with the scripted value; like the bus with no handler, an unscripted query gets
/// <c>default</c>.</summary>
public sealed class ScriptedQueryAsker : IQueryAsker
{
    /// <summary>The answers, keyed by query type.</summary>
    public Dictionary<Type, object> Answers { get; } = [];

    /// <summary>Every query asked, boxed, in order.</summary>
    public List<object> Asked { get; } = [];

    public TR Ask<TQ, TR>(in TQ query) where TQ : struct, IQuery<TR>
    {
        Asked.Add(query);
        return Answers.TryGetValue(typeof(TQ), out var answer) ? (TR)answer : default!;
    }
}
