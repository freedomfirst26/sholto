using System.Collections.Generic;
using System.ComponentModel;

namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>The phrase-transition countdown chip in the sync strip: a clock and the bars to the line, the beats of
/// the last bar, the mixing picture, or the refused picture. Fed by the App's <c>TransitionChanged</c>.</summary>
public interface ITransitionChipViewModel : INotifyPropertyChanged
{
    /// <summary>False while nothing is queued (Idle, Done, Cancelled).</summary>
    bool IsVisible { get; }

    TransitionChipGlyph Glyph { get; }

    /// <summary>Bars to the phrase line (Armed, PreRoll) or left in the window (Running).</summary>
    int BarsToGo { get; }

    /// <summary>Beats left in the last bar before the line; 0 unless <see cref="BarsToGo"/> is 1.</summary>
    int BeatsToGo { get; }

    /// <summary>The blink phase: the chip's picture is bright while on, dimmed while off.</summary>
    bool FlashOn { get; }

    /// <summary>The countdown picture on the blink's off phase: dimmed. The mixing and refused pictures never dim.</summary>
    bool IsDimmed { get; }

    /// <summary>What the chip means, in plain words; the only words the chip has.</summary>
    string ToolTip { get; }

    /// <summary>The figure beside the picture: the bars to go while counting down, empty otherwise.</summary>
    string Digit { get; }

    bool IsClock { get; }
    bool IsBeatCells { get; }
    bool IsMix { get; }
    bool IsRefused { get; }

    /// <summary>The four beat cells of the last bar, left to right; the first <see cref="BeatsToGo"/> are lit.</summary>
    IReadOnlyList<bool> BeatCells { get; }
}
