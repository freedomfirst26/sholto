using Microsoft.Extensions.Options;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Recording;
using Sholto.App.Audio.Timing;
using Sholto.App.Dsp;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Enums;
using SoundFlow.Structs;
using Xunit;

namespace Sholto.App.Audio.Tests.Headphones;

/// <summary>The headphone bus (ch3-4) under the headphones MIX knob, rendered through the real router: deck 1 plays a 440 Hz tone
/// on the master only (fader up, not cued), deck 2 a 1 kHz tone on the cue only (cued, fader down). Fully CUE must carry only
/// the 1 kHz tone, fully MASTER only the 440 Hz tone, and between them both, blended on the crossfader's equal-power curve.</summary>
public class HeadphoneMixTests
{
    private const int SampleRate = 48000;
    private const int Frames = 4800; // 100 ms: whole cycles of both tones, so each sits in one exact bin
    private const double MasterTone = 440, CueTone = 1000;
    private const float Amplitude = 0.5f; // -6 dBFS
    private const double Silent = -90; // dBFS

    private readonly MiniAudioEngine _engine = new();
    private readonly AudioFormat _stereo = new() { SampleRate = SampleRate, Channels = 2, Format = SampleFormat.F32 };
    private readonly AudioFormat _device = new() { SampleRate = SampleRate, Channels = 4, Format = SampleFormat.F32 };
    private readonly ICueOutputRouterFactory _factory = new CueOutputRouterFactory(Options.Create(new AudioTimingOptions()), Options.Create(new Sholto.App.Audio.Tests.Recording.TransparentStaging().Options));
    private readonly ICrossfadeCurve _curve = new EqualPowerCrossfade();
    private readonly ToneLevel _level = new();

    /// <summary>The knob as the FLX4 sends it (MSB 0..127) and as the mapping reads it (value / 127).</summary>
    private HeadphoneMixGains Knob(int midi)
    {
        _curve.ComputeGains(midi / 127.0, out float cue, out float master);
        return new HeadphoneMixGains(cue, master);
    }

    /// <summary>The router as built (its own pan stage is exactly unity); kept as one place to adjust a rendered router.</summary>
    private CueOutputRouter Unity(CueOutputRouter router)
    {
        return router;
    }

    private float[] Render(HeadphoneMixGains mix, bool masterCue = false, IReadOnlyList<IMixSource>? decks = null)
    {
        decks ??=
        [
            new ToneSource(_engine, _stereo, MasterTone, Amplitude, masterGain: 1f, cueActive: false),
            new ToneSource(_engine, _stereo, CueTone, Amplitude, masterGain: 0f, cueActive: true),
        ];
        var router = Unity(_factory.Create(_engine, _device, decks, masterCue, new NullMasterTap(), mix));
        var buffer = new float[Frames * 4];
        router.Process(buffer, 4);
        return buffer;
    }

    private double Phones(float[] buffer, double tone, int channel = 2) =>
        _level.Dbfs(_level.Amplitude(buffer, 4, channel, tone, SampleRate));

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void Fully_CUE_carries_only_the_cued_deck(int channel)
    {
        var buffer = Render(Knob(0));

        Assert.InRange(Phones(buffer, CueTone, channel), -6.1, -5.9);
        Assert.True(Phones(buffer, MasterTone, channel) < Silent, $"master bleeds into CUE at {Phones(buffer, MasterTone, channel):F1} dBFS");
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void Fully_MASTER_carries_only_the_master_mix(int channel)
    {
        var buffer = Render(Knob(127));

        Assert.InRange(Phones(buffer, MasterTone, channel), -6.1, -5.9);
        Assert.True(Phones(buffer, CueTone, channel) < Silent, $"cue bleeds into MASTER at {Phones(buffer, CueTone, channel):F1} dBFS");
    }

    [Fact]
    public void The_ends_are_exact_zero_on_the_other_side_sample_for_sample()
    {
        IMixSource MasterOnly() => new ToneSource(_engine, _stereo, MasterTone, Amplitude, masterGain: 1f, cueActive: false);
        IMixSource CueOnly() => new ToneSource(_engine, _stereo, CueTone, Amplitude, masterGain: 0f, cueActive: true);

        var cueEnd = Render(Knob(0), decks: [MasterOnly()]);
        var masterEnd = Render(Knob(127), decks: [CueOnly()]);

        for (int f = 0; f < Frames; f++)
        {
            Assert.Equal(0f, cueEnd[f * 4 + 2]);
            Assert.Equal(0f, cueEnd[f * 4 + 3]);
            Assert.Equal(0f, masterEnd[f * 4 + 2]);
            Assert.Equal(0f, masterEnd[f * 4 + 3]);
        }
    }

    [Fact]
    public void The_middle_blends_both_at_equal_power()
    {
        var buffer = Render(Knob(64));

        double cue = _level.Amplitude(buffer, 4, 2, CueTone, SampleRate) / Amplitude;
        double master = _level.Amplitude(buffer, 4, 2, MasterTone, SampleRate) / Amplitude;
        Assert.InRange(20 * Math.Log10(cue), -3.5, -2.5);
        Assert.InRange(20 * Math.Log10(master), -3.5, -2.5);
        Assert.InRange(cue * cue + master * master, 0.999, 1.001);
    }

    [Fact]
    public void Turning_from_CUE_to_MASTER_moves_the_balance_monotonically()
    {
        double lastCue = double.MaxValue, lastMaster = double.MinValue;
        for (int midi = 0; midi <= 127; midi += 9)
        {
            var buffer = Render(Knob(midi));
            double cue = _level.Amplitude(buffer, 4, 2, CueTone, SampleRate);
            double master = _level.Amplitude(buffer, 4, 2, MasterTone, SampleRate);
            Assert.True(cue < lastCue, $"cue did not fall at {midi}");
            Assert.True(master > lastMaster, $"master did not rise at {midi}");
            lastCue = cue;
            lastMaster = master;
        }
    }

    [Fact]
    public void The_master_output_ignores_the_knob()
    {
        foreach (var midi in new[] { 0, 64, 127 })
        {
            var buffer = Render(Knob(midi));
            Assert.InRange(Phones(buffer, MasterTone, channel: 0), -6.1, -5.9);
            Assert.True(Phones(buffer, CueTone, channel: 0) < Silent, "a cued, faded-down deck leaked onto the master");
        }
    }

    /// <summary>Both decks on the master (deck 1 at 0.8, deck 2 at 0.3), so a second helping of the master would show. The phones
    /// are the cued decks at full level times the CUE gain plus the master mix times the MASTER gain, sample for sample, whatever
    /// MASTER CUE says; the speakers are the master mix alone. A null knob (not turned yet) is the cue side plus, with MASTER CUE
    /// on, the master.</summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void The_phones_and_the_speakers_carry_exactly_the_expected_mix(bool cue1, bool cue2)
    {
        foreach (int? knob in new int?[] { null, 0, 64, 127 })
            foreach (bool masterCue in new[] { false, true })
                AssertExactMix(knob, masterCue, cue1, cue2);
    }

    private void AssertExactMix(int? knob, bool masterCue, bool cue1, bool cue2)
    {
        const float Master1 = 0.8f, Master2 = 0.3f;
        IMixSource Deck1() => new ToneSource(_engine, _stereo, MasterTone, Amplitude, Master1, cue1);
        IMixSource Deck2() => new ToneSource(_engine, _stereo, CueTone, Amplitude, Master2, cue2);
        var mix = knob is { } midi ? Knob(midi) : null;
        float cueGain = mix?.Cue ?? 1f, masterGain = mix?.Master ?? (masterCue ? 1f : 0f);

        // Built directly: no headroom gain and no limiter, so every sample is the plain sum.
        var router = new CueOutputRouter(_engine, _device, [Deck1(), Deck2()], null, new NullMasterTap(), masterCue, headphoneMix: mix);
        var buffer = new float[Frames * 4];
        router.Process(buffer, 4);

        var tone1 = new float[Frames * 2];
        var tone2 = new float[Frames * 2];
        Deck1().Component.Process(tone1, 2);
        Deck2().Component.Process(tone2, 2);
        float phones1 = (cue1 ? 1f : 0f) * cueGain + Master1 * masterGain;
        float phones2 = (cue2 ? 1f : 0f) * cueGain + Master2 * masterGain;
        var expected = new float[Frames * 4];
        for (int f = 0; f < Frames; f++)
        {
            expected[f * 4] = expected[f * 4 + 1] = tone1[f * 2] * Master1 + tone2[f * 2] * Master2;
            expected[f * 4 + 2] = expected[f * 4 + 3] = tone1[f * 2] * phones1 + tone2[f * 2] * phones2;
        }
        Assert.True(expected.AsSpan().SequenceEqual(buffer), $"wrong mix: knob {knob?.ToString() ?? "untouched"}, MASTER CUE {masterCue}, CUE {cue1}/{cue2}");
    }

    [Fact]
    public void The_first_turn_takes_the_master_off_the_CUE_end_of_a_live_router_with_MASTER_CUE_on()
    {
        var router = _factory.Create(_engine, _device,
            [new ToneSource(_engine, _stereo, MasterTone, Amplitude, 1f, false), new ToneSource(_engine, _stereo, CueTone, Amplitude, 0f, true)],
            true, new NullMasterTap(), null);
        var buffer = new float[Frames * 4];
        router.Process(buffer, 4);
        Assert.InRange(Phones(buffer, MasterTone), -6.1, -5.9);

        router.HeadphoneMix = Knob(0);
        Array.Clear(buffer);
        router.Process(buffer, 4);

        Assert.True(Phones(buffer, MasterTone) < Silent);
        Assert.InRange(Phones(buffer, CueTone), -6.1, -5.9);
        Assert.True(router.MasterCueActive);
    }

    [Fact]
    public void Without_a_knob_position_the_phones_carry_the_cue_side_as_before()
    {
        var router = Unity(_factory.Create(_engine, _device,
            [new ToneSource(_engine, _stereo, MasterTone, Amplitude, 1f, false), new ToneSource(_engine, _stereo, CueTone, Amplitude, 0f, true)],
            false, new NullMasterTap(), null));
        var buffer = new float[Frames * 4];
        router.Process(buffer, 4);

        Assert.InRange(Phones(buffer, CueTone), -6.1, -5.9);
        Assert.True(Phones(buffer, MasterTone) < Silent);
    }

    [Fact]
    public void A_turn_reaches_a_live_router_on_the_next_buffer()
    {
        var router = Unity(_factory.Create(_engine, _device,
            [new ToneSource(_engine, _stereo, MasterTone, Amplitude, 1f, false), new ToneSource(_engine, _stereo, CueTone, Amplitude, 0f, true)],
            false, new NullMasterTap(), Knob(0)));
        var buffer = new float[Frames * 4];
        router.Process(buffer, 4);
        Assert.True(Phones(buffer, MasterTone) < Silent);

        router.HeadphoneMix = Knob(127);
        Array.Clear(buffer);
        router.Process(buffer, 4);

        Assert.True(Phones(buffer, CueTone) < Silent);
        Assert.InRange(Phones(buffer, MasterTone), -6.1, -5.9);
    }
}
