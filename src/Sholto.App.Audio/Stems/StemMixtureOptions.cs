namespace Sholto.App.Audio.Stems;

/// <summary>When a track's stems may be subtracted from it (<see cref="StemMixtureCheck"/>). Read once, when the decks are built.</summary>
public sealed class StemMixtureOptions
{
    /// <summary>The most that may be left over when the four stems are subtracted from the track, in dB against the track. Default -25.
    /// Measured on real tracks: stems at their true level leave -37.6 and -36.8 dB; stems with a drums file 1.5 and 1.3 times too
    /// quiet left -12.9 and -16.2 dB; stems 25 ms late left +2.1 dB. What is left over goes into Other, so this also bounds how much
    /// of a muted stem can still be heard.</summary>
    public double MaxLeftoverDb { get; set; } = -25;

    /// <summary>How many stretches of the track are compared, spread evenly over it. Default 16.</summary>
    public int Stretches { get; set; } = 16;

    /// <summary>The length of each stretch. Default 1 s: two beats or so, so most hold some drums.</summary>
    public TimeSpan StretchLength { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>How far apart in time the track and its stems are looked for when they do not agree, for the log line only. Default
    /// 50 ms: twice an MP3 decoder's delay.</summary>
    public TimeSpan MaxLag { get; set; } = TimeSpan.FromMilliseconds(50);
}
