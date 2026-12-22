namespace Sholto.App.Audio.Golden;

/// <summary>Any exception fails an xunit test — this one just carries a
/// message diagnosable enough to act on without re-running anything.</summary>
internal sealed class GoldenAssertionException(string message) : Exception(message);
