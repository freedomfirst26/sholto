using Microsoft.Extensions.Options;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.ScreenTools;
using Sholto.Interface.Mcp.Tests.Doubles;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Tests.ScreenTools;

/// <summary><c>screenshot</c> over a scripted window and store.</summary>
public sealed class ScreenshotToolTests
{
    private readonly ScriptedQueryAsker _asker = new();
    private readonly RecordingToolReplies _replies = new();
    private readonly RecordingScreenshotStore _store = new();
    private readonly ToolHarness _harness = new();
    private readonly ScreenshotTool _tool;

    public ScreenshotToolTests() => _tool = new ScreenshotTool(_asker, _replies, _store, Options.Create(new McpOptions()));

    [Fact]
    public void It_saves_the_picture_and_answers_its_path_and_size()
    {
        Answer(Task.FromResult<WindowPicture?>(new WindowPicture(new byte[] { 7, 8 }, 1280, 800)));

        var result = Take();

        Assert.False(result.IsError);
        Assert.Equal("""{"path":"/shots/1.png","width":1280,"height":800}""", _replies.LastBody);
        Assert.Equal([7, 8], Assert.Single(_store.Saved));
    }

    [Fact]
    public void The_window_is_asked_only_once_the_settle_frames_have_passed()
    {
        var outcome = _tool.Invoke(_harness.Args("{}"));
        Assert.Null(outcome.Result);
        Assert.Empty(_asker.Asked);

        outcome.Ready!();
        outcome.Ready!();

        Assert.IsType<CaptureMainWindow>(Assert.Single(_asker.Asked));
    }

    [Fact]
    public void With_no_window_it_is_an_error_and_nothing_is_saved()
    {
        Assert.True(Take().IsError); // nobody answers the query, as on a bus without a window

        Assert.Equal(["error:Sholto has no window to take a picture of"], _replies.Calls);
        Assert.Empty(_store.Saved);
    }

    [Fact]
    public void A_picture_that_never_comes_is_an_error()
    {
        Answer(new TaskCompletionSource<WindowPicture?>().Task);
        var outcome = _tool.Invoke(_harness.Args("{}"));
        Assert.False(outcome.Ready!());

        Assert.True(_harness.Finish(outcome, ready: false).IsError);

        Assert.Equal(["error:Sholto did not draw the picture within 10 s"], _replies.Calls);
    }

    [Fact]
    public void A_full_disk_is_an_error_that_says_so()
    {
        Answer(Task.FromResult<WindowPicture?>(new WindowPicture(new byte[] { 1 }, 1, 1)));
        _store.Fault = new IOException("No space left on device");

        Assert.True(Take().IsError);

        Assert.Equal(["error:Sholto could not take the screenshot: No space left on device"], _replies.Calls);
    }

    [Fact]
    public void It_is_read_only() => Assert.True(_tool.Descriptor is { Name: "screenshot", ReadOnly: true, Destructive: false });

    private void Answer(Task<WindowPicture?> picture) => _asker.Answers[typeof(CaptureMainWindow)] = picture;

    private ToolResult Take()
    {
        var outcome = _tool.Invoke(_harness.Args("{}"));
        Assert.True(SpinWait.SpinUntil(outcome.Ready!, TimeSpan.FromSeconds(10)));
        return _harness.Finish(outcome);
    }
}
