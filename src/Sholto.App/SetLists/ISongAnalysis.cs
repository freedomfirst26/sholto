using Sholto.Data.Messaging;
using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <summary>Analyses chosen songs in the background and stops that run.</summary>
public interface ISongAnalysis : ICommandHandler<AnalyzeSongs>, ICommandHandler<CancelSongAnalysis>;
