using Sholto.Data.Tutorial;
using Sholto.Interface.MainUI.Controls.Guide;
using Sholto.Interface.MainUI.Tutorial;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>The controller chapter while the controller in use has no guide: the tour leaves it out, so it never tells
/// that DJ about buttons on another unit.</summary>
public class ControllerChapterTests
{
    private readonly TutorialRig _rig = new(script: new TutorialScript(
    [
        Chapter("start", TutorialNeed.None, "start.1"),
        Chapter("controller", TutorialNeed.ControllerGuide, "controller.1", "controller.2"),
        Chapter("end", TutorialNeed.None, "end.1"),
    ]));

    [Fact]
    public void With_a_guide_the_chapter_plays_in_its_place()
    {
        _rig.Tour.StartEssentials();
        _rig.Tour.Next();

        Assert.Equal("controller.1", _rig.Tour.CurrentStep!.Id);
    }

    [Fact]
    public void Without_a_guide_the_essentials_pass_it_by_and_still_finish()
    {
        _rig.Stage.IsControllerGuideAvailable = false;

        _rig.Tour.StartEssentials();
        _rig.Tour.Next();
        Assert.Equal("end.1", _rig.Tour.CurrentStep!.Id);
        _rig.Tour.Next();

        Assert.Equal(TutorialStatus.Finished, _rig.LastSaved.Status);
        Assert.DoesNotContain("controller", _rig.LastSaved.DoneChapters);
    }

    [Fact]
    public void Without_a_guide_it_cannot_be_started_and_the_menu_leaves_it_out()
    {
        _rig.Stage.IsControllerGuideAvailable = false;

        _rig.Tour.StartChapter("controller");
        Assert.False(_rig.Tour.IsShowing);

        var menu = new TourMenuViewModel(_rig.Tour);
        menu.Open(TourMenuMood.Menu);
        Assert.Equal(["start", "end"], menu.Chapters.Select(c => c.ChapterId));
    }

    [Fact]
    public void Losing_the_guide_during_the_chapter_pauses_the_tour()
    {
        _rig.Tour.StartChapter("controller");
        Assert.True(_rig.Tour.IsShowing);

        _rig.Stage.IsControllerGuideAvailable = false;

        Assert.False(_rig.Tour.IsShowing);
    }

    private static TutorialChapter Chapter(string id, TutorialNeed need, params string[] stepIds) =>
        new(id, id, "TourScreenGlyph", true, need, stepIds
            .Select(s => new TutorialStep(s, id, "library.list", -1, CalloutSide.Auto, s, s, [], TutorialAdvance.Next, -1, null))
            .ToArray());
}
