using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Interface.Mcp.SetListTools;
using Sholto.Interface.Mcp.Tests.Doubles;

namespace Sholto.Interface.Mcp.Tests.SetListTools;

/// <summary>Each write gets its own answer, and nothing else does.</summary>
public sealed class SetListRepliesTests
{
    private readonly RecordingFailureSink _failures = new();
    private readonly ManualTimeProvider _time = new();
    private readonly DataBus _bus;
    private readonly SetListReplies _replies;

    public SetListRepliesTests()
    {
        _bus = new DataBus(_failures);
        _replies = new SetListReplies(_bus, Options.Create(new McpOptions()), _time);
    }

    [Fact]
    public async Task Two_waits_each_get_their_own_answer()
    {
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        var first = _replies.Expect(a);
        var second = _replies.Expect(b);

        Answer(b, SetListWriteResult.Stale);
        Assert.False(first.IsCompleted);
        Answer(a, SetListWriteResult.Deleted);

        Assert.Equal(SetListWriteResult.Deleted, (await first).Result);
        Assert.Equal(SetListWriteResult.Stale, (await second).Result);
    }

    [Fact]
    public void An_unknown_request_id_is_ignored()
    {
        var wait = _replies.Expect(Guid.NewGuid());

        Answer(Guid.NewGuid(), SetListWriteResult.Saved);

        Assert.False(wait.IsCompleted);
        Assert.Empty(_failures.Failures);
    }

    [Fact]
    public void An_abandoned_wait_is_dropped_at_the_next_write()
    {
        var abandoned = Guid.NewGuid();
        var old = _replies.Expect(abandoned);
        _time.Advance(TimeSpan.FromSeconds(21));

        var fresh = _replies.Expect(Guid.NewGuid());

        Assert.True(old.IsCanceled);
        Assert.False(fresh.IsCompleted);
        Answer(abandoned, SetListWriteResult.Saved);
        Assert.Empty(_failures.Failures);
    }

    [Fact]
    public void A_wait_still_in_time_is_kept()
    {
        var wait = _replies.Expect(Guid.NewGuid());
        _time.Advance(TimeSpan.FromSeconds(19));

        _replies.Expect(Guid.NewGuid());

        Assert.False(wait.IsCompleted);
    }

    private void Answer(Guid id, SetListWriteResult result) => _bus.Publish(new SetListWriteFinished(id, result, "", null));
}
