namespace Sholto.Interface.MainUI.ViewModels.CuePane;

/// <summary>Where each cue card's width and collapsed state are kept between runs: one text value per card key.</summary>
public interface ICuePaneStore
{
    /// <summary>The saved value for the card, or null when none was ever saved.</summary>
    string? Load(string key);

    /// <summary>Keeps <paramref name="value"/> for the card, replacing the last one. Must not block.</summary>
    void Save(string key, string value);
}
