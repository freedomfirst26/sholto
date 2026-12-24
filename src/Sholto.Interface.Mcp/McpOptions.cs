namespace Sholto.Interface.Mcp;

/// <summary>Tunables of the MCP adapter: where it listens, how long a call may wait, and its limits.</summary>
public sealed class McpOptions
{
    /// <summary>The Unix socket to listen on. Empty: the endpoint does not start. The Host always fills it.</summary>
    public string SocketPath { get; set; } = "";

    /// <summary>Frame ticks before a reply reads the snapshot.</summary>
    public int SettleFrames { get; set; } = 2;

    /// <summary>How long play and pause wait for the deck to follow (the vinyl brake takes a moment).</summary>
    public double PlayWaitSeconds { get; set; } = 3;

    /// <summary>How long a seek waits for the playhead to land.</summary>
    public double SeekWaitSeconds { get; set; } = 1;

    /// <summary>How long saving a memory cue or a loop waits for the library to give it its id.</summary>
    public double CueSaveWaitSeconds { get; set; } = 2;

    /// <summary>How long a load waits for the track to be ready to play.</summary>
    public double LoadWaitSeconds { get; set; } = 30;

    /// <summary>How long a library search waits for its rows.</summary>
    public double SearchWaitSeconds { get; set; } = 10;

    /// <summary>The hard limit on any one call, measured off the app thread.</summary>
    public double CallCeilingSeconds { get; set; } = 45;

    /// <summary>How long a client may stay connected without sending its request.</summary>
    public double ReadTimeoutSeconds { get; set; } = 5;

    /// <summary>The longest request line accepted, in bytes.</summary>
    public int MaxRequestBytes { get; set; } = 1 << 20;

    /// <summary>Library search rows returned when the caller names no limit.</summary>
    public int SearchLimit { get; set; } = 10;

    /// <summary>The most library search rows a caller may ask for.</summary>
    public int SearchLimitMax { get; set; } = 50;

    /// <summary>How close the playhead must be to the asked time for a seek to count as landed.</summary>
    public double SeekToleranceSeconds { get; set; } = 0.05;

    /// <summary>How close the deck's BPM must be to the asked one for a tempo change to count as taken.</summary>
    public double TempoToleranceBpm { get; set; } = 0.05;

    /// <summary>The most songs one get_song_details call may ask for.</summary>
    public int MaxSongDetails { get; set; } = 10;

    /// <summary>The most songs one analyze_songs call may start.</summary>
    public int MaxAnalyzeSongs { get; set; } = 50;

    /// <summary>The most songs save_set_list accepts.</summary>
    public int MaxSetSongs { get; set; } = 100;

    /// <summary>How long a set list tool waits for its answer.</summary>
    public double SetListWaitSeconds { get; set; } = 20;

    /// <summary>The folder screenshots are saved in, beside the socket.</summary>
    public string ScreenshotFolder { get; set; } = "screenshots";

    /// <summary>What every screenshot's file name starts with; only files named so are cleared away.</summary>
    public string ScreenshotPrefix { get; set; } = "sholto-";

    /// <summary>How many screenshots are kept; older ones are deleted. The newest always stays.</summary>
    public int ScreenshotsKept { get; set; } = 10;

    /// <summary>How long a screenshot waits for the window to be drawn and the file written.</summary>
    public double ScreenshotWaitSeconds { get; set; } = 10;
}
