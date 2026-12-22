using Sholto.App.Audio.Decks;


namespace Sholto.Host.Configuration;

/// <summary>Builds the loop options.</summary>
public interface ILoopOptionsFactory
{
    LoopOptions Create();
}
