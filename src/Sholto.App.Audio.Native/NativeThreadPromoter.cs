using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Audio.Scheduling;
using Sholto.Data.Logging;

namespace Sholto.App.Audio.Native;

/// <summary><see cref="AudioThreadPromoter"/>'s asking of RealtimeKit, for a thread id published by the engine (that class
/// can only announce the thread it is called on). Same options, same log lines; the thread is not renamed.</summary>
internal sealed class NativeThreadPromoter(
    IThreadScheduling scheduling,
    IRealtimeKit realtimeKit,
    IOptions<AudioPriorityOptions> options,
    ILog log) : INativeThreadPromoter
{
    private readonly IThreadScheduling _scheduling = scheduling;
    private readonly IRealtimeKit _realtimeKit = realtimeKit;
    private readonly AudioPriorityOptions _options = options.Value;
    private readonly ILog _log = log;

    public void Promote(int threadId)
    {
        if (!_options.Enabled || threadId <= 0) return;
        ThreadPool.UnsafeQueueUserWorkItem(_ => Ask(threadId), null);
    }

    private void Ask(int threadId)
    {
        var processId = Environment.ProcessId;
        _scheduling.SetRtTimeLimit(_options.RtTimeLimitMicroseconds);
        var priority = _realtimeKit.TryMakeRealtime(processId, threadId, _options.RealtimePriority);
        if (priority > 0)
        {
            _log.Info($"audio thread {threadId} is real-time (SCHED_RR priority {priority}, via rtkit)");
            return;
        }
        if (_realtimeKit.TryMakeHighPriority(processId, threadId, _options.FallbackNice, out var nice))
        {
            _log.Warn($"audio thread {threadId}: real-time refused, running at nice {nice} (via rtkit)");
            return;
        }
        _log.Warn($"audio thread {threadId} left at normal priority: rtkit is not available");
    }
}
