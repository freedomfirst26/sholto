using System.Runtime.CompilerServices;
using Xunit;

namespace Sholto.TestSupport.Platform;

/// <summary>A <see cref="FactAttribute"/> that runs on Linux only and is reported skipped, with
/// <paramref name="reason"/>, everywhere else. The reason says what ties the test to Linux.</summary>
public sealed class LinuxOnlyFactAttribute : FactAttribute
{
    public LinuxOnlyFactAttribute(
        string reason,
        [CallerFilePath] string? sourceFilePath = null,
        [CallerLineNumber] int sourceLineNumber = -1)
        : base(sourceFilePath, sourceLineNumber)
    {
        if (!OperatingSystem.IsLinux()) Skip = reason;
    }
}
