using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Processing;
using Sholto.Data.Stems;

namespace Sholto.App.Audio.Stems;

/// <summary>See <see cref="IStemsStatusFactory"/>. Running maps by its message: "waiting" is queued, "loading" is the
/// decode after the worker, anything else is separation at its percentage (in steps of 5, so the deck is not
/// republished on every tick). Complete is still Loading: the deck marks Ready itself once the stems are applied.</summary>
public sealed class StemsStatusFactory : IStemsStatusFactory
{
    private const int PercentStep = 5;

    public StemsStatus Create(AnalysisState state, double progress, string? message) => state switch
    {
        AnalysisState.Failed => new StemsStatus(StemsState.Failed, 0, message),
        AnalysisState.Complete => new StemsStatus(StemsState.Loading, 100),
        AnalysisState.Running => FromRunning(progress, message),
        _ => new StemsStatus(StemsState.Queued),
    };

    private StemsStatus FromRunning(double progress, string? message)
    {
        if (message == AnalysisSteps.StemsWaitingMessage) return new StemsStatus(StemsState.Queued);
        var percent = (int)(Math.Clamp(progress, 0, 1) * 100) / PercentStep * PercentStep;
        return message == AnalysisSteps.StemsLoadingMessage
            ? new StemsStatus(StemsState.Loading, percent)
            : new StemsStatus(StemsState.Separating, percent);
    }
}
