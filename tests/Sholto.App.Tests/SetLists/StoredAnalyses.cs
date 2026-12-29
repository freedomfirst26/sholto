using System.Collections.Concurrent;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Stores;

namespace Sholto.App.Tests.SetLists;

/// <summary>Stored analyses by path. Counts the reads and the writes, and notes how many reads ran at once.</summary>
internal sealed class StoredAnalyses : IBasicAnalysisStore
{
    private int _running;

    public ConcurrentDictionary<string, BasicAnalysis> ByPath { get; } = new();

    public ConcurrentQueue<string> Reads { get; } = new();

    public int Writes { get; private set; }

    public int MostAtOnce { get; private set; }

    /// <summary>How long one read takes.</summary>
    public TimeSpan Takes { get; set; }

    /// <summary>When set, every read throws it.</summary>
    public Exception? Fails { get; set; }

    /// <summary>Runs in the middle of a read.</summary>
    public Action? DuringRead { get; set; }

    public string Name => "stored";

    public async Task<BasicAnalysis?> TryGetAsync(string filePath)
    {
        Reads.Enqueue(filePath);
        lock (Reads) MostAtOnce = Math.Max(MostAtOnce, ++_running);
        try
        {
            if (Takes > TimeSpan.Zero) await Task.Delay(Takes);
            if (Fails is { } failure) throw failure;
            DuringRead?.Invoke();
            return ByPath.GetValueOrDefault(filePath);
        }
        finally
        {
            lock (Reads) _running--;
        }
    }

    public Task PutAsync(string filePath, BasicAnalysis analysis)
    {
        Writes++;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyDictionary<string, double>> GetDetectedBpmsAsync() =>
        Task.FromResult<IReadOnlyDictionary<string, double>>(new Dictionary<string, double>());
}
