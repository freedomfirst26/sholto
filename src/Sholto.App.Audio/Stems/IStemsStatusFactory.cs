using Sholto.App.Analysis.Analyzers;
using Sholto.Data.Stems;

namespace Sholto.App.Audio.Stems;

/// <summary>Turns the reporter's "stems" step into the status a deck shows.</summary>
public interface IStemsStatusFactory
{
    StemsStatus Create(AnalysisState state, double progress, string? message);
}
