using System.Text.RegularExpressions;

namespace Sholto.Architecture.Tests;

/// <summary>Something this code base has tried and must not try again.</summary>
/// <param name="Pattern">What to look for in the code, comments left out.</param>
/// <param name="Why">What went wrong.</param>
/// <param name="Instead">What to do instead.</param>
/// <param name="Allowed">The files that may hold it.</param>
public sealed record BannedCode(Regex Pattern, string Why, string Instead, params string[] Allowed);
