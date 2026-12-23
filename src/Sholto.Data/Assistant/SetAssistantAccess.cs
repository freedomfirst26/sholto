using Sholto.Data.Messaging;

namespace Sholto.Data.Assistant;

/// <summary>Let an AI assistant on this computer connect to Sholto, or stop listening and drop the one that is connected.
/// The choice is remembered for the next launch and answered with <see cref="AssistantAccessChanged"/>. Sending on again
/// while that event carries a problem tries again.</summary>
public readonly record struct SetAssistantAccess(bool On, Origin Origin) : ICommand;
