namespace Sholto.Interface.MainUI.SetLists;

/// <summary>What the playing set makes of one join on the rail.</summary>
/// <param name="Icon">The picture it wears; null keeps the join's own.</param>
/// <param name="BarsToGo">The countdown in it; null shows none.</param>
public sealed record SetJoinPlay(SetJoinIcon? Icon, int? BarsToGo, string Tip);
