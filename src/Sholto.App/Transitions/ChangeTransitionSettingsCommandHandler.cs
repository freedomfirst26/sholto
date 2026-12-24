using Sholto.Data.Messaging;
using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

/// <summary>Hands the editor's settings to the store.</summary>
public sealed class ChangeTransitionSettingsCommandHandler(ITransitionSettingsStore store) : ICommandHandler<ChangeTransitionSettings>
{
    private readonly ITransitionSettingsStore _store = store;

    public void Handle(in ChangeTransitionSettings command) => _store.Change(command.Settings);
}
