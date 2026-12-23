namespace Sholto.McpBridge.Connection;

/// <summary>Asks the running Sholto. A missing or silent app is an <see cref="AppReply"/>, never an exception.</summary>
public interface IAppClient
{
    Task<AppReply> ListAsync(CancellationToken cancel);

    /// <param name="argumentsJson">One JSON object.</param>
    Task<AppReply> CallAsync(string name, string argumentsJson, CancellationToken cancel);
}
