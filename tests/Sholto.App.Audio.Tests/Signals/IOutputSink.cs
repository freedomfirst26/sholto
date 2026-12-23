namespace Sholto.App.Audio.Tests.Signals;

/// <summary>Takes an effect's output one float at a time.</summary>
internal interface IOutputSink
{
    void Add(float sample);
}
