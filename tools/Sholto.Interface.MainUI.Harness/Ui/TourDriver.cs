using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.Tutorial;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.Views;

namespace Sholto.Interface.MainUI.Harness.Ui;

public sealed class TourDriver(MainWindow window, MainViewModel vm, IUiSettler settler) : ITourDriver
{
    private const string TourChapterPrefix = "Chapter:";

    private const string TourStepPrefix = "Step:";

    private readonly MainWindow _window = window;
    private readonly MainViewModel _vm = vm;
    private readonly IUiSettler _settler = settler;

    /// <summary>Drives the first-run tour the way its menu, F1 and the card's Next do ("Tutorial:Welcome",
    /// "Tutorial:Menu", "Tutorial:Start", "Tutorial:Next", "Tutorial:Chapter:&lt;id&gt;", "Tutorial:Step:&lt;id&gt;").
    /// "Tutorial:Step:&lt;id&gt;" plays the step's chapter and presses Next until that step shows, as a DJ reading
    /// the cards would. A name the tour does not know throws rather than shooting the wrong card.</summary>
    public void Click(string name, string target)
    {
        var tour = _vm.Tutorial ?? throw new InvalidOperationException("The harness built no tour (MainViewModel.Tutorial is null).");
        switch (name)
        {
            case "Welcome":
                tour.Menu.Open(TourMenuMood.Welcome);
                break;
            case "Menu":
                tour.OpenMenu();
                break;
            case "Start":
                tour.StartEssentials();
                break;
            case "Next":
                tour.Next();
                break;
            default:
                if (name.StartsWith(TourChapterPrefix, StringComparison.Ordinal))
                    StartTourChapter(tour, name[TourChapterPrefix.Length..], target);
                else if (name.StartsWith(TourStepPrefix, StringComparison.Ordinal))
                    ShowTourStep(tour, name[TourStepPrefix.Length..], target);
                else
                    throw new InvalidOperationException($"unknown tour target \"{target}\"");
                break;
        }
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>A real click at the centre of the named button on the tour's card, wherever it is on screen, so
    /// whatever lies over it (or a disabled button) takes the click as it would for a DJ's mouse.</summary>
    public void ClickCard(string buttonName)
    {
        _settler.Settle();
        var layer = _window.GetVisualDescendants().OfType<GuideLayer>().FirstOrDefault()
            ?? throw new InvalidOperationException("No GuideLayer in the window.");
        var button = layer.FindControl<Button>(buttonName)
            ?? throw new InvalidOperationException($"The tour card has no button \"{buttonName}\".");
        // Clicked even when hidden or disabled: the outcome then shows the click moved nothing, as for a DJ.
        var at = button.TranslatePoint(new Avalonia.Point(button.Bounds.Width / 2, button.Bounds.Height / 2), _window)
            ?? throw new InvalidOperationException($"{buttonName} is not in the window's visual tree.");
        _window.MouseDown(at, MouseButton.Left);
        _window.MouseUp(at, MouseButton.Left);
        _settler.Settle();
    }

    private void StartTourChapter(ITutorialViewModel tour, string chapterId, string target)
    {
        if (!tour.Script.Chapters.Any(c => c.Id == chapterId))
            throw new InvalidOperationException($"unknown tour target \"{target}\": no chapter \"{chapterId}\"");
        tour.StartChapter(chapterId);
    }

    private void ShowTourStep(ITutorialViewModel tour, string stepId, string target)
    {
        var chapter = tour.Script.Chapters.FirstOrDefault(c => c.Steps.Any(s => s.Id == stepId))
            ?? throw new InvalidOperationException($"unknown tour target \"{target}\": no step \"{stepId}\"");
        tour.StartChapter(chapter.Id);
        Dispatcher.UIThread.RunJobs();
        // A detour (a chapter that needs a loaded deck first) adds a card, so allow for one more than the chapter has.
        for (var presses = 0; tour.CurrentStep?.Id != stepId; presses++)
        {
            if (!tour.IsShowing || presses > chapter.Steps.Count)
                throw new InvalidOperationException(
                    $"tour target \"{target}\": the tour stopped at \"{tour.CurrentStep?.Id}\" (showing: {tour.IsShowing}) before reaching it");
            tour.Next();
            Dispatcher.UIThread.RunJobs();
        }
    }
}
