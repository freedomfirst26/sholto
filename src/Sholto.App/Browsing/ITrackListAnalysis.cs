using Sholto.Data;

namespace Sholto.App.Browsing;

public interface ITrackListAnalysis : ICommandHandler<AnalyzeTrackList>, ICommandHandler<CancelTrackListAnalysis>;
