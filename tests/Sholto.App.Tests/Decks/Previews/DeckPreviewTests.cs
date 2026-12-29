using Sholto.App.Decks.Previews;

namespace Sholto.App.Tests.Decks.Previews;

/// <summary>The one owner of a held preview.</summary>
public class DeckPreviewTests
{
    private readonly DeckPreview _preview = new();

    [Fact]
    public void Nobody_owns_it_at_first()
    {
        Assert.False(_preview.IsOn);
        Assert.False(_preview.IsCue);
        Assert.False(_preview.IsPad(0));
        Assert.False(_preview.IsPad(-1));
        Assert.False(_preview.Latch());
    }

    [Fact]
    public void A_new_button_takes_it_from_the_old_one()
    {
        _preview.TakeForCue();
        Assert.True(_preview.IsCue);

        _preview.TakeForPad(3);
        Assert.False(_preview.IsCue);
        Assert.True(_preview.IsPad(3));
        Assert.False(_preview.IsPad(2));

        _preview.TakeForCue();
        Assert.False(_preview.IsPad(3));
        Assert.True(_preview.IsCue);
    }

    [Fact]
    public void Latching_ends_it_once()
    {
        _preview.TakeForPad(0);

        Assert.True(_preview.Latch());
        Assert.False(_preview.IsOn);
        Assert.False(_preview.Latch());
    }
}
