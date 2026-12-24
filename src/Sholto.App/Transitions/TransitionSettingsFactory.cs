using Microsoft.Extensions.Options;
using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

/// <summary>Everything open but the incoming deck's LOW, which starts at <see cref="TransitionOptions.DefaultInLow"/>.</summary>
public sealed class TransitionSettingsFactory(IOptions<TransitionOptions> options) : ITransitionSettingsFactory
{
    private readonly TransitionShape _shape = options.Value.DefaultShape;
    private readonly double _inLow = options.Value.DefaultInLow;

    public TransitionSettings Create() => new(_shape,
        Out: new TransitionDeckSettings(Drums: true, Vocals: true, Instrumental: true, Low: 1, Mid: 1, High: 1),
        In: new TransitionDeckSettings(Drums: true, Vocals: true, Instrumental: true, Low: _inLow, Mid: 1, High: 1));
}
