namespace Sholto.Interface.Bench.Scripts;

/// <summary>Plays one script and writes what the format page says a run writes.</summary>
public interface IScriptPlayer
{
    /// <param name="samples">Every block's interleaved output, little-endian f32.</param>
    /// <param name="state">After every block, five little-endian f64 for each deck in order.</param>
    void Play(ScriptDocument script, Stream samples, Stream state);
}
