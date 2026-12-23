namespace Sholto.McpBridge.Connection;

/// <summary>What came back from the app.</summary>
/// <param name="Reachable">False when nothing answered on the socket.</param>
/// <param name="Tools">The tool list, for a list request.</param>
/// <param name="IsError">The tool itself reported an error.</param>
/// <param name="Result">The tool's JSON object as text, for a call.</param>
/// <param name="Failure">Set when the app answered <c>ok:false</c>, answered nonsense, or did not answer in time.</param>
public sealed record AppReply(bool Reachable, IReadOnlyList<AppTool>? Tools, bool IsError, string? Result, string? Failure);
