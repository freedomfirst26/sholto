using Sholto.App.Transitions;

namespace Sholto.App.Tests.Transitions;

/// <summary>Bars and phrase lines are read from the deck's current grid.</summary>
public class PhraseLinesTests
{
    [Fact]
    public void Lines_follow_a_grid_nudge()
    {
        var sim = new TransitionSim();
        sim.PlaceA(10.0);
        double before = sim.Bars.Bar(0);
        double halfBar = 4 * 60.0 / 124 / 2;

        sim.SetGrid(0, 124, TransitionSim.FirstDownbeatSec + halfBar);

        Assert.Equal(before - 0.5, sim.Bars.Bar(0), 6);
        Assert.Equal(16, sim.Lines.NextLine(0, sim.Bars.Bar(0), 1));
    }

    [Fact]
    public void Next_line_and_line_before_respect_the_phase_bar()
    {
        var sim = new TransitionSim(phaseBarA: 4);

        Assert.Equal(12, sim.Lines.NextLine(0, 5.0, 0));
        Assert.Equal(4, sim.Lines.LineAtOrBefore(0, 11.9));
        Assert.Null(sim.Lines.LineAtOrBefore(0, 3.9));
    }

    /// <summary>A deck cued on a phrase line stops on a whole engine frame (after a whole file sample, when the
    /// line was stored at the file's rate), so its bar reads a little early or late. It is still on that line.</summary>
    [Theory]
    [InlineData(44100)]
    [InlineData(48000)]
    public void A_deck_placed_on_a_line_reads_as_on_that_line(int fileRate)
    {
        var sim = new TransitionSim();
        double largest = 0;
        var wrong = new List<string>();
        for (int bpm = 70; bpm <= 200; bpm++)
        {
            sim.SetGrid(0, bpm + 0.37, TransitionSim.FirstDownbeatSec);
            for (int line = 0; line <= 32; line += 8)
            {
                double sampleSec = Math.Round(sim.Bars.Seconds(0, line) * fileRate) / fileRate;
                sim.PlaceA((sampleSec - TransitionSim.FirstDownbeatSec) / sim.A.SectionGrid.BarPeriodSec);
                double read = sim.Bars.Bar(0);
                largest = Math.Max(largest, Math.Abs(read - line));

                int? next = sim.Lines.NextLine(0, read, 0);
                int? before = sim.Lines.LineAtOrBefore(0, read);
                if (next != line || before != line) wrong.Add($"{bpm + 0.37} BPM, line {line}: next {next}, at or before {before}");
            }
        }

        TestContext.Current.SendDiagnosticMessage($"{fileRate} Hz: largest read error {largest:E2} bar");
        Assert.True(wrong.Count == 0, $"{wrong.Count} wrong (largest read error {largest:E2} bar), first: {wrong.FirstOrDefault()}");
        Assert.InRange(largest, 1e-6, new TransitionOptions().BarReadToleranceBars / 2);
    }

    [Theory]
    [InlineData(15.99, 16, 8)]
    [InlineData(16.01, 24, 16)]
    [InlineData(15.999, 16, 8)]
    [InlineData(16.001, 24, 16)]
    public void A_deck_truly_off_a_line_is_not_on_it(double bar, int next, int before)
    {
        var sim = new TransitionSim();
        sim.PlaceA(bar);

        Assert.Equal(next, sim.Lines.NextLine(0, sim.Bars.Bar(0), 0));
        Assert.Equal(before, sim.Lines.LineAtOrBefore(0, sim.Bars.Bar(0)));
    }
}
