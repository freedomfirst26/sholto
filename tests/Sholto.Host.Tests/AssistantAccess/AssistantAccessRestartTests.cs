using Sholto.App.Analysis.Harmony;
using Sholto.App.Lifecycle;
using Sholto.App.Settings;
using Sholto.App.Storage;
using Sholto.App.Storage.Backup;
using Sholto.App.Storage.Database;
using Sholto.Data.Assistant;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Host.AssistantAccess;
using Sholto.TestSupport.Diagnostics;

namespace Sholto.Host.Tests.AssistantAccess;

/// <summary>The choice across runs, in a real library database in a temp folder.</summary>
public sealed class AssistantAccessRestartTests : IAsyncDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("sar").FullName;
    private readonly RecordingLogFactory _logs = new();

    /// <summary>The save and the late restore finish on their own, so the last connection may still be closing: SQLite then
    /// puts its side files back while the folder is emptied. Tries again until it is quiet.</summary>
    public async ValueTask DisposeAsync()
    {
        for (var left = 100; ; left--)
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try
            {
                Directory.Delete(_folder, recursive: true);
                return;
            }
            catch (IOException) when (left > 0) { await Task.Delay(50); }
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_switch_wins_over_settings_json_after_a_restart(bool settingsJson)
    {
        await RunAsync(settingsJson, expected: settingsJson, turnTo: !settingsJson);

        await RunAsync(settingsJson, expected: !settingsJson, turnTo: null);
    }

    private async Task RunAsync(bool settingsJson, bool expected, bool? turnTo)
    {
        var database = new LibraryDatabase(new SholtoStorage(new DatabaseStackFactory(new KeyFactory(), _logs),
            new SholtoDbContextOptionsFactory(), new LibraryBackup(), new FolderLocation(_folder), _logs), _logs);
        var bus = new DataBus(new ThrowingFailureSink());
        var states = new RecordingHandler<AssistantAccessChanged>();
        bus.Subscribe(states);
        var preference = new SettingPreference(database, SettingsKeys.AssistantAccess);
        using var access = new AssistantAccessSwitch(new ScriptedAdapterFactory(), database,
            new PersistedSwitch(new PersistedChoice(preference, new ImmediateAppThread(), _logs.Create("AssistantAccess"))),
            settingsJson, bus, _logs.Create("AssistantAccess"));
        bus.Register(access);

        access.Start(); // before the database opens, as the app does
        Assert.Equal([new AssistantAccessChanged(expected, null)], states.Received);

        await database.OpenAsync(_ => Task.CompletedTask);
        if (turnTo is not { } on) return;
        bus.Send(new SetAssistantAccess(on, new Origin("test", "settings", "flick")));
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(10));
        while (await preference.GetAsync() is null) await Task.Delay(5, limit.Token);
    }

    private sealed class FolderLocation(string folder) : ILibraryLocation
    {
        private readonly string _folder = folder;

        public string DefaultDbPath() => Path.Combine(_folder, "library.db");
    }
}
