using System.Diagnostics;
using System.Reflection;
using Sholto.App.Audio;
using Sholto.App.Dsp;
using SoundFlow.Abstracts;
using SoundFlow.Enums;
using SoundFlow.Structs;
using Xunit.Abstractions;

namespace Sholto.App.Audio.Tests;

/// <summary>
/// Smoothers land on their targets and no effect state is left subnormal: the EQ's unity bypass is reached again
/// after a knob returns to unity, and a minute of silence after the EQ, the COLOR filter, the echo and the roll
/// have been working leaves no subnormal float anywhere in their state.
/// </summary>
public sealed class DspHygieneTests(ITestOutputHelper output)
{
    private readonly ITestOutputHelper _output = output;

    private const int Rate = 48000;
    private const int Block = 480;

    private static readonly AudioFormat Format = new() { SampleRate = Rate, Channels = 2, Format = SampleFormat.F32 };

    private static BiquadEq3Band NewEq() => new(null!, Format, new EffectOutputStage(Format));
    private static DjFilter NewFilter() => new(null!, Format, new EffectOutputStage(Format));
    private static EchoEffect NewEcho() => new(null!, Format, new TempoMath(), new EffectOutputStage(Format));
    private static BeatRepeatEffect NewRoll() => new(null!, Format, new TempoMath(), new EffectOutputStage(Format));

    private static float Tone(long frame) => 0.5f * MathF.Sin(2f * MathF.PI * 440f * frame / Rate)
                                           + 0.3f * MathF.Sin(2f * MathF.PI * 60f * frame / Rate)
                                           + 0.1f * MathF.Sin(2f * MathF.PI * 7000f * frame / Rate);

    /// <summary>Runs <paramref name="seconds"/> of the source through the effect in 10 ms stereo blocks.</summary>
    private static void Run(SoundModifier effect, double seconds, Func<long, float> source, ref long cursor)
    {
        var buf = new float[Block * 2];
        long frames = (long)(seconds * Rate);
        for (long done = 0; done < frames; done += Block)
        {
            for (int i = 0; i < Block; i++) buf[i * 2] = buf[i * 2 + 1] = source(cursor + done + i);
            effect.Process(buf, 2);
        }
        cursor += frames;
    }

    [Fact]
    public void A_float_one_pole_heading_for_unity_sticks_short_of_it_without_the_snap()
    {
        // The arithmetic the EQ smoother used before: it never reaches 1, so the unity bypass was never re-entered.
        const float alpha = 0.00045f;
        float g = 0.5f;
        for (int i = 0; i < 10 * Rate; i++) g += (1f - g) * alpha;
        Assert.NotEqual(1f, g);
        Assert.True(1f - g > 1e-5f, $"stuck at {g}");

        float s = 0.5f;
        int steps = 0;
        while (s != 1f && steps < 10 * Rate) { s = s.SmoothToward(1f, alpha); steps++; }
        Assert.Equal(1f, s);
        _output.WriteLine($"plain one-pole sticks at {g:R} (gap {1f - g:E2}); snapped reaches 1.0 after {steps} samples ({steps * 1000.0 / Rate:F0} ms)");
    }

    [Fact]
    public void A_smoother_heading_for_zero_lands_on_zero_not_a_subnormal()
    {
        const float alpha = 0.0041580101f; // the 5 ms ramp at 48 kHz
        float plain = 1f, snapped = 1f;
        for (int i = 0; i < 60 * Rate; i++)
        {
            plain += (0f - plain) * alpha;
            snapped = snapped.SmoothToward(0f, alpha);
        }
        Assert.True(float.IsSubnormal(plain), $"plain one-pole ended on {plain:E3}");
        Assert.Equal(0f, snapped);
    }

    [Fact]
    public void Eq_unity_fast_path_is_re_entered_after_half_to_unity()
    {
        var eq = NewEq();
        long cursor = 0;
        Run(eq, 0.5, Tone, ref cursor);
        Assert.True(IsUntouched(eq, ref cursor), "a fresh EQ at unity passes the input through");

        eq.SetBandGain(0, 0.5f);
        eq.SetBandGain(1, 0.5f);
        eq.SetBandGain(2, 0.5f);
        Run(eq, 1.0, Tone, ref cursor);
        Assert.False(IsUntouched(eq, ref cursor), "at 0.5 the EQ filters");

        eq.SetBandGain(0, 1f);
        eq.SetBandGain(1, 1f);
        eq.SetBandGain(2, 1f);
        Run(eq, 1.0, Tone, ref cursor);
        Assert.True(IsUntouched(eq, ref cursor), "back at unity the bypass is bit-exact again");
    }

    [Fact]
    public void Eq_crossfades_into_the_bypass_without_a_step()
    {
        var eq = NewEq();
        long cursor = 0;
        eq.SetBandGain(0, 0.5f);
        Run(eq, 1.0, Tone, ref cursor);
        eq.SetBandGain(0, 1f);

        // Sample-to-sample change over the return to unity stays within what the tone itself does.
        float maxTone = 0f, maxOut = 0f, prevIn = Tone(cursor - 1), prevOut = float.NaN;
        var buf = new float[Block * 2];
        for (int b = 0; b < 2 * Rate / Block; b++)
        {
            for (int i = 0; i < Block; i++) buf[i * 2] = buf[i * 2 + 1] = Tone(cursor + i);
            eq.Process(buf, 2);
            for (int i = 0; i < Block; i++)
            {
                float x = Tone(cursor + i);
                maxTone = MathF.Max(maxTone, MathF.Abs(x - prevIn));
                if (!float.IsNaN(prevOut)) maxOut = MathF.Max(maxOut, MathF.Abs(buf[i * 2] - prevOut));
                prevIn = x;
                prevOut = buf[i * 2];
            }
            cursor += Block;
        }
        Assert.True(maxOut < maxTone * 1.5f, $"largest step {maxOut} vs the tone's own {maxTone}");
    }

    private static bool IsUntouched(SoundModifier effect, ref long cursor)
    {
        var buf = new float[Block * 2];
        for (int i = 0; i < Block; i++) buf[i * 2] = buf[i * 2 + 1] = Tone(cursor + i);
        effect.Process(buf, 2);
        bool same = true;
        for (int i = 0; i < Block; i++) same &= buf[i * 2] == Tone(cursor + i);
        cursor += Block;
        return same;
    }

    public static TheoryData<string> Effects => new() { "eq", "filter-lp", "filter-hp", "echo", "roll" };

    [Theory]
    [MemberData(nameof(Effects))]
    public void No_state_stays_subnormal_after_a_minute_of_silence(string name)
    {
        var (effect, release) = Engaged(name);
        long cursor = 0;
        Run(effect, 2.0, Tone, ref cursor);
        release();
        Run(effect, 60.0, _ => 0f, ref cursor);

        var subnormal = SubnormalFields(effect);
        Assert.True(subnormal.Count == 0, $"{name}: subnormal state in {string.Join(", ", subnormal)}");
    }

    /// <summary>Not an assertion: time a 10 ms buffer of silence through each effect after its tail has died
    /// away, for the commit body. Subnormal arithmetic is slow on Intel (and cheaper on recent AMD).</summary>
    [Trait("Category", "Timing")]
    [Theory]
    [MemberData(nameof(Effects))]
    public void Silence_after_a_tail_costs_what_silence_costs(string name)
    {
        var (effect, release) = Engaged(name);
        long cursor = 0;
        Run(effect, 2.0, Tone, ref cursor);
        release();
        Run(effect, 60.0, _ => 0f, ref cursor);

        var sw = Stopwatch.StartNew();
        Run(effect, 10.0, _ => 0f, ref cursor);
        sw.Stop();
        double usPerBuffer = sw.Elapsed.TotalMicroseconds / (10.0 * Rate / Block);
        _output.WriteLine($"{name}: {usPerBuffer:F2} us per 10 ms stereo buffer of silence after the tail");
        Assert.Empty(SubnormalFields(effect));
    }

    private static (SoundModifier Effect, Action Release) Engaged(string name)
    {
        switch (name)
        {
            case "eq":
            {
                var eq = NewEq();
                eq.SetBandGain(0, 0.5f); eq.SetBandGain(1, 1.5f); eq.SetBandGain(2, 0.2f);
                return (eq, () => { });
            }
            case "filter-lp":
            {
                var f = NewFilter();
                f.SetPosition(0.2f);
                return (f, () => { });
            }
            case "filter-hp":
            {
                var f = NewFilter();
                f.SetPosition(0.8f);
                return (f, () => { });
            }
            case "echo":
            {
                var e = NewEcho();
                e.SetEnabled(true);
                return (e, () => e.SetEnabled(false));
            }
            default:
            {
                var r = NewRoll();
                r.SetEnabled(true);
                return (r, () => r.SetEnabled(false));
            }
        }
    }

    /// <summary>Every float field (and float in a float array) reachable from the effect's own objects that is subnormal.</summary>
    private static List<string> SubnormalFields(object root)
    {
        var found = new List<string>();
        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
        Walk(root, root.GetType().Name, found, seen);
        return found;
    }

    private static void Walk(object obj, string path, List<string> found, HashSet<object> seen)
    {
        if (!seen.Add(obj)) return;
        for (var type = obj.GetType(); type is not null && type != typeof(object); type = type.BaseType)
        {
            if (type.Assembly != typeof(DeckEffect).Assembly) continue;
            foreach (var f in type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
            {
                var value = f.GetValue(obj);
                string at = $"{path}.{f.Name}";
                switch (value)
                {
                    case float v when float.IsSubnormal(v): found.Add($"{at}={v:E3}"); break;
                    case float[] a: Check(a, at, found); break;
                    case float[][] aa: for (int i = 0; i < aa.Length; i++) Check(aa[i], $"{at}[{i}]", found); break;
                    case not null when value.GetType().Assembly == typeof(DeckEffect).Assembly && !value.GetType().IsValueType:
                        Walk(value, at, found, seen); break;
                }
            }
        }
    }

    private static void Check(float[] a, string at, List<string> found)
    {
        int count = 0;
        foreach (var v in a) if (float.IsSubnormal(v)) count++;
        if (count > 0) found.Add($"{at} ({count} subnormal)");
    }
}
