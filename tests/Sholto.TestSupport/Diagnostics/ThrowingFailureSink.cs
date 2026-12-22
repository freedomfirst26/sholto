using Sholto.Data.Messaging;

namespace Sholto.TestSupport.Diagnostics;

internal sealed class ThrowingFailureSink : IHandlerFailureSink
{
    public void Report(in HandlerFailure failure) => throw failure.Exception;
}
