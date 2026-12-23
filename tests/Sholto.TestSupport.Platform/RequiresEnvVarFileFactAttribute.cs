using System.Runtime.CompilerServices;
using Xunit;

namespace Sholto.TestSupport.Platform;

/// <summary>A <see cref="FactAttribute"/> that runs only when the environment variable
/// <paramref name="variable"/> names an existing file, and is reported skipped otherwise.</summary>
public sealed class RequiresEnvVarFileFactAttribute : FactAttribute
{
    public RequiresEnvVarFileFactAttribute(
        string variable,
        [CallerFilePath] string? sourceFilePath = null,
        [CallerLineNumber] int sourceLineNumber = -1)
        : base(sourceFilePath, sourceLineNumber)
    {
        string path = Environment.GetEnvironmentVariable(variable) ?? "";
        if (!File.Exists(path)) Skip = $"Set {variable} to an existing file to run this test.";
    }
}
