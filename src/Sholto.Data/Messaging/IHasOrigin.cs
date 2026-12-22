namespace Sholto.Data.Messaging;

/// <summary>Implemented by every command: reports the <see cref="Messaging.Origin"/> that issued it.</summary>
public interface IHasOrigin
{
    Origin Origin { get; }
}
