namespace Sholto.Interface.MainUI.SetLists;

/// <summary>Where a join lies: the bar the outgoing song leaves on, the bar the incoming one enters on, and how many
/// bars both play.</summary>
public readonly record struct JoinWindow(int FromBar, int ToBar, int LengthBars);
