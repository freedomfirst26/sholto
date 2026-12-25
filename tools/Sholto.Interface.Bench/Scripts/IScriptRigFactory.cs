namespace Sholto.Interface.Bench.Scripts;

/// <summary>Builds a fresh <see cref="IScriptRig"/>: nothing carries over from one script to the next.</summary>
public interface IScriptRigFactory
{
    IScriptRig Create(int decks, int channels);
}
