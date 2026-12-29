namespace Sholto.Interface.MainUI.SetLists;

/// <summary>The followed set's next join while the DJ has not queued it: the bar each deck's song is joined on.</summary>
public readonly record struct SetJoinAhead(int FromDeck, int ToDeck, int FromBar, int ToBar, int LengthBars);
