namespace Sholto.StemWorker.Input;

public interface IAudioInputReader
{
    /// <summary>How <see cref="Read"/> decodes, in one line for the stem set's manifest.</summary>
    string Description { get; }

    /// <summary>Decodes <paramref name="path"/> to 44.1 kHz stereo floats.</summary>
    StereoAudio Read(string path, CancellationToken ct);
}
