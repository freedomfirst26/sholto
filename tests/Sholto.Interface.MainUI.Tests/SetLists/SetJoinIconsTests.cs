using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Sholto.Data.SetLists;
using Sholto.Data.Transitions;
using Sholto.Interface.MainUI.Controls.SetLists;
using Sholto.Interface.MainUI.SetLists;

namespace Sholto.Interface.MainUI.Tests.SetLists;

/// <summary>Each state of a join has its own picture, told apart by shape and not only by colour.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class SetJoinIconsTests
{
    private readonly Rect _grid = new(0, 0, 24, 24);

    public SetJoinIconsTests() => AvaloniaTestApp.EnsureStarted();

    [Theory]
    [InlineData(JoinState.SongMissing, SetJoinIcon.Missing)]
    [InlineData(JoinState.NeedsAnalysis, SetJoinIcon.Analyse)]
    [InlineData(JoinState.Unplanned, SetJoinIcon.Unplanned)]
    [InlineData(JoinState.TempoTooFar, SetJoinIcon.Tempo)]
    [InlineData(JoinState.NeedsCheck, SetJoinIcon.Check)]
    [InlineData(JoinState.PastEnd, SetJoinIcon.Check)]
    [InlineData(JoinState.Overlaps, SetJoinIcon.Check)]
    [InlineData(JoinState.Ready, SetJoinIcon.Ready)]
    public void Each_state_has_its_picture(JoinState state, SetJoinIcon icon) =>
        Assert.Equal(icon, new SetJoinViewModel(Join(state)).Icon);

    [Fact]
    public void A_ready_join_says_its_bars_who_picked_them_and_whether_stems_move()
    {
        var every = new TransitionDeckSettings(true, true, true);
        string Tip(TransitionSettings settings) => new SetJoinViewModel(Join(JoinState.Ready) with { Settings = settings }).Tip;

        Assert.Equal("Planned: 16 bars from IN to OUT", Tip(new(TransitionLength.Sixteen, TransitionStemMove.Switch, every, every)));
        Assert.Equal("Planned: 16 bars from IN to OUT, picked by Sholto, with stems",
            Tip(new(TransitionLength.Auto, TransitionStemMove.Ride, every with { Vocals = false }, every)));
    }

    [Fact]
    public void Every_state_has_words_of_its_own() =>
        Assert.Distinct(Enum.GetValues<JoinState>().Select(state => new SetJoinViewModel(Join(state)).Tip));

    [Fact]
    public void Every_picture_has_its_own_shape_on_the_24_grid()
    {
        var glyphs = Enum.GetValues<SetJoinIcon>().Select(Glyph).ToArray();

        Assert.All(glyphs, glyph => Assert.True(_grid.Contains(glyph.Bounds) && glyph.Bounds.Width > 4 && glyph.Bounds.Height > 4, $"{glyph.Bounds}"));
        Assert.Distinct(glyphs.Select(Footprint));
    }

    [Theory]
    [InlineData("SetListTrackListIcon")]
    [InlineData("SetListIcon")]
    [InlineData("SetListSongsIcon")]
    [InlineData("SetListTimeIcon")]
    public void The_switch_and_chip_pictures_resolve(string key)
    {
        Assert.True(Application.Current!.TryFindResource(key, out var value), $"{key} is not a resource");
        Assert.True(_grid.Contains(Assert.IsAssignableFrom<Geometry>(value).Bounds));
    }

    /// <summary>The geometry the rail really draws: what the control's own styles give it.</summary>
    private Geometry Glyph(SetJoinIcon icon)
    {
        var node = new JoinNode { Icon = icon };
        var window = new Window { Content = node };
        window.Show();
        try { return node.Glyph ?? throw new InvalidOperationException($"{icon} has no picture"); }
        finally { window.Close(); }
    }

    /// <summary>Which points of the grid the shape fills.</summary>
    private string Footprint(Geometry glyph) => string.Concat(
        from y in Enumerable.Range(0, 48)
        from x in Enumerable.Range(0, 48)
        select glyph.FillContains(new Point(x / 2.0 + 0.25, y / 2.0 + 0.25)) ? '#' : '.');

    private SetJoin Join(JoinState state) => new(Guid.NewGuid(), Guid.NewGuid(), state) { LengthBars = 16 };
}
