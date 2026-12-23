namespace Sholto.Interface.MainUI.SetLists;

/// <summary>The playing set's next join while it is planned and not armed yet: the bar each deck's song is joined on.</summary>
public readonly record struct SetJoinAhead(int FromDeck, int ToDeck, int FromBar, int ToBar, int LengthBars);
