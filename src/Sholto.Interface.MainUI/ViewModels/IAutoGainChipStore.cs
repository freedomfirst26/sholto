namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>Where the DJ's "Show auto gain on the decks" choice is kept between runs.</summary>
public interface IAutoGainChipStore
{
    /// <summary>Whether the chip shows: the saved choice, or the default when none was saved.</summary>
    bool Load();

    /// <summary>Keeps the choice. Must not block.</summary>
    void Save(bool show);
}
