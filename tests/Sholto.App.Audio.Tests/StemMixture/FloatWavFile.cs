using System.Text;

namespace Sholto.App.Audio.Tests.StemMixture;

/// <summary>Writes interleaved stereo float PCM as a 32-bit IEEE float WAV, the format the stem worker writes.</summary>
internal sealed class FloatWavFile
{
    public void Write(string path, float[] interleaved, int sampleRate, int channels = 2)
    {
        using var w = new BinaryWriter(File.Create(path));
        int dataBytes = interleaved.Length * sizeof(float);
        w.Write(Encoding.ASCII.GetBytes("RIFF"));
        w.Write(36 + dataBytes);
        w.Write(Encoding.ASCII.GetBytes("WAVE"));
        w.Write(Encoding.ASCII.GetBytes("fmt "));
        w.Write(16);
        w.Write((short)3);
        w.Write((short)channels);
        w.Write(sampleRate);
        w.Write(sampleRate * channels * sizeof(float));
        w.Write((short)(channels * sizeof(float)));
        w.Write((short)32);
        w.Write(Encoding.ASCII.GetBytes("data"));
        w.Write(dataBytes);
        foreach (float s in interleaved) w.Write(s);
    }
}
