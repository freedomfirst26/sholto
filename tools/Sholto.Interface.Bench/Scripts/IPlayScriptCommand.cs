namespace Sholto.Interface.Bench.Scripts;

/// <summary>The <c>play-script</c> command.</summary>
public interface IPlayScriptCommand
{
    /// <summary>0 when every script played.</summary>
    int Run(string[] args);
}
