namespace Sholto.Interface.Controller.PlayLights;

/// <summary>What the chase wants the three lights to show; <paramref name="Countdown"/> is true while they flash
/// together ahead of a section.</summary>
public readonly record struct ChaseLights(bool In, bool Out, bool Sync, bool Countdown);
