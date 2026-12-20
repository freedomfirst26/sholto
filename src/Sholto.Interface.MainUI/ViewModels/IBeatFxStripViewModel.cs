using System.ComponentModel;
using Sholto.Data.BeatFx;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The Beat FX strip in the sync strip: the one Beat FX unit's state (fed by the App's <c>BeatFxChanged</c>) and
/// the on-screen controls that steer it, each named after the FLX4 control it mirrors.</summary>
public interface IBeatFxStripViewModel : INotifyPropertyChanged
{
    /// <summary>FX ON/OFF: true while the unit is on.</summary>
    bool IsOn { get; }

    /// <summary>The selected effect as a DJ reads it: "Echo", "Reverb", "Flanger" or "Filter".</summary>
    string EffectName { get; }

    /// <summary>The resource key of the selected effect's glyph (e.g. "EffectReverbGlyph"), empty for an unknown effect.</summary>
    string EffectGlyph { get; }

    /// <summary>The selected effect's length in beats: "1/2", "4".</summary>
    string BeatsLabel { get; }

    /// <summary>LEVEL/DEPTH, the wet/dry mix, 0..1. Setting it (the slider) sends <c>SetBeatFxLevel</c>; the value shown
    /// changes only when the App answers.</summary>
    double Level { get; set; }

    bool IsDeck1 { get; }
    bool IsDeck2 { get; }
    bool IsBoth { get; }

    /// <summary>FX ON/OFF.</summary>
    void Toggle();

    /// <summary>FX SELECT back / forward.</summary>
    void SelectPrevious();
    void SelectNext();

    /// <summary>BEAT ◀ / ▶ for the Beat FX unit: halve / double its beats.</summary>
    void Shorter();
    void Longer();

    /// <summary>CH SELECT.</summary>
    void ChooseDeck1();
    void ChooseDeck2();
    void ChooseBoth();
    void ChooseChannel(BeatFxChannel channel);
}
