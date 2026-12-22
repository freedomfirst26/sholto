using Sholto.Data.Analysis;
using Sholto.Data.Messaging;

namespace Sholto.App.Browsing;

public interface ITrackListAnalysis : ICommandHandler<AnalyzeTrackList>, ICommandHandler<CancelTrackListAnalysis>;
