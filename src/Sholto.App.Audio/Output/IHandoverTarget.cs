using SoundFlow.Interfaces;

namespace Sholto.App.Audio.Output;

/// <summary>A data provider that can take over from another mid-play without a seek: <see cref="StartAt"/> puts its playhead
/// where the outgoing provider's was, with no declick fade, because the audio on both sides of the handover is the same
/// track at the same position (the stems sum back to the mix).</summary>
internal interface IHandoverTarget : ISoundDataProvider
{
    /// <summary>Audio thread (or before the provider is ever read): start reading at <paramref name="position"/> samples.</summary>
    void StartAt(int position);
}
