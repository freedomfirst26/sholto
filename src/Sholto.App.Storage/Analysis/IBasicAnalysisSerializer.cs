using Sholto.App.Analysis.Analyzers;

namespace Sholto.App.Storage.Analysis;

/// <summary>Binary (de)serialization of <see cref="BasicAnalysis"/> for the analyses table.</summary>
public interface IBasicAnalysisSerializer
{
    byte[] Encode(BasicAnalysis a);

    BasicAnalysis? Decode(byte[] blob);
}
