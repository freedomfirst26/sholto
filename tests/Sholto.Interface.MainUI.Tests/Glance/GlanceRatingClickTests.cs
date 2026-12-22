using Sholto.Data.Library;

namespace Sholto.Interface.MainUI.Tests.Glance;

/// <summary>The rating stars in the search results follow the Track List's two-click rule: an unrated song is rated by
/// one click, a rated one only by a second click on the same star.</summary>
public class GlanceRatingClickTests
{
    private readonly GlanceRig _rig = new();
    private readonly List<object> _sent = [];

    public GlanceRatingClickTests()
    {
        _rig.Bus.Register(new LoggingCommandHandler<SetTrackRating>(_sent));
        _rig.Show(GlanceRig.Track("Alpha") with { Rating = 0 }, GlanceRig.Track("Bravo") with { Rating = 3 });
        _rig.Glance.Open();
    }

    private int[] Sent => _sent.OfType<SetTrackRating>().Select(r => r.Rating).ToArray();

    [Fact]
    public void One_click_rates_an_unrated_result()
    {
        _rig.Glance.ClickStar(_rig.Library.Items[0], 4);

        Assert.Equal([4], Sent);
    }

    [Fact]
    public void A_rated_result_changes_only_on_a_second_click_on_the_same_star()
    {
        var row = _rig.Library.Items[1];

        _rig.Glance.ClickStar(row, 5);
        Assert.Empty(Sent);
        Assert.Equal(5, row.PendingRating);
        Assert.Equal(3, row.Rating);

        _rig.Glance.ClickStar(row, 5);
        Assert.Equal([5], Sent);
        Assert.Null(row.PendingRating);
    }
}
