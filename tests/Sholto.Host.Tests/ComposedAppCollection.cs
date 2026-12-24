namespace Sholto.Host.Tests;

/// <summary>
/// Every test class that builds the whole app (<c>AppStackFactory.Create</c>) joins this collection, so they run one at
/// a time. Building the app posts to Avalonia's process-wide <c>Dispatcher.UIThread</c>, which the first caller creates.
/// Avalonia publishes that dispatcher before its constructor has finished, so a second thread posting at that moment
/// gets a <see cref="NullReferenceException"/>. The real app builds itself once, on its main thread.
/// </summary>
[CollectionDefinition(Name)]
public sealed class ComposedAppCollection
{
    public const string Name = "Composed app";
}
