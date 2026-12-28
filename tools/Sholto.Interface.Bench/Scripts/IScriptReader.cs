namespace Sholto.Interface.Bench.Scripts;

/// <summary>Reads a scenario script file, version 1.</summary>
public interface IScriptReader
{
    ScriptDocument Read(string path);
}
