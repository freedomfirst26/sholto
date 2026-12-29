namespace Sholto.App.Audio.Effects;

/// <summary>
/// Read-only view of a chain effect for UI/MIDI discovery — its string id and
/// parameter metadata. Parameters are set through <see cref="IDeckEffects.SetParam"/>, not through this view.
/// </summary>
public interface IDeckEffectInfo
{
    /// <summary>Stable string id used to address this effect —
    /// e.g. "eq3", "filter", "echo".</summary>
    string EffectId { get; }

    /// <summary>This effect's parameter metadata.</summary>
    ReadOnlySpan<EffectParam> Params { get; }
}
