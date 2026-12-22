using Sholto.App.Audio.Decks;


namespace Sholto.Host;

/// <summary>Builds the loop options.</summary>
public interface ILoopOptionsFactory
{
    LoopOptions Create();
}
