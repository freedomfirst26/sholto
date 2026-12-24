using Microsoft.Extensions.Options;
using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

/// <summary>Every stem stays: a transition moves no stem until the DJ picks one.</summary>
public sealed class TransitionSettingsFactory(IOptions<TransitionOptions> options) : ITransitionSettingsFactory
{
    private readonly TransitionLength _length = options.Value.DefaultLength;
    private readonly TransitionStemMove _stemMove = options.Value.DefaultStemMove;

    public TransitionSettings Create()
    {
        var every = new TransitionDeckSettings(Drums: true, Vocals: true, Instrumental: true);
        return new TransitionSettings(_length, _stemMove, Out: every, In: every);
    }
}
