using Sholto.Data.Messaging;

namespace Sholto.Data.Tests;

public readonly record struct Double(int Value) : IQuery<int>;
