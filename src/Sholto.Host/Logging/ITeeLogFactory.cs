using Sholto.Data.Logging;

namespace Sholto.Host.Logging;

/// <summary>Makes logs that write to the console and to the daily log file.</summary>
public interface ITeeLogFactory : ILogFactory;
