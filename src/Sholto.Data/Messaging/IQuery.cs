namespace Sholto.Data.Messaging;

/// <summary>Marker: "I want to know". A query is a <c>readonly record struct</c> answered by exactly
/// one App handler with a <typeparamref name="TResult"/>. A query never changes state.
/// <para>One exception to "App handler": what is on the window only the window knows, so MainUI answers
/// <see cref="Surface.CaptureMainWindow"/>.</para></summary>
public interface IQuery<TResult>;
