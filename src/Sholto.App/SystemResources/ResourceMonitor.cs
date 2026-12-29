using Microsoft.Extensions.Options;
using Sholto.Data.Health;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;

namespace Sholto.App.SystemResources;

/// <summary>Samples on a background timer (a thread-pool thread: never the audio thread, never the UI thread), keeps
/// the last few readings, and posts a <see cref="ResourcesChanged"/> onto the app thread when the averaged,
/// rounded picture changes. The bus is single-threaded, so only the post crosses threads.</summary>
public sealed class ResourceMonitor(IResourceSampler sampler, IResourceLevelClassifier classifier, IEventPublisher publisher,
    IAppThread appThread, TimeProvider time, IOptions<ResourceOptions> options) : IResourceMonitor
{
    private readonly IResourceSampler _sampler = sampler;
    private readonly IResourceLevelClassifier _classifier = classifier;
    private readonly IEventPublisher _publisher = publisher;
    private readonly IAppThread _appThread = appThread;
    private readonly TimeProvider _time = time;
    private readonly ResourceOptions _options = options.Value;
    private readonly Queue<ResourceSample> _window = new();
    private readonly object _gate = new();
    private ITimer? _timer;
    private ResourcesChanged? _last;

    public void Start()
    {
        if (_timer is not null) return;
        // The first tick primes the CPU delta (no reading), so the dot appears one interval after start.
        _timer = _time.CreateTimer(_ => Tick(), null, _options.SampleInterval, _options.SampleInterval);
    }

    public void Dispose() => _timer?.Dispose();

    private void Tick()
    {        ResourcesChanged next;
        lock (_gate)
        {
            if (_sampler.Sample() is not { } sample) return;
            _window.Enqueue(sample);
            while (_window.Count > Math.Max(1, _options.AverageSamples)) _window.Dequeue();
            double cpu = _window.Average(s => s.CpuPercent);
            double mem = _window.Average(s => s.MemoryUsedPercent);
            next = new ResourcesChanged(_classifier.Classify(cpu, mem), (int)Math.Round(cpu), (int)Math.Round(mem));
            if (_last == next) return;
            _last = next;
        }
        _appThread.Post(() => _publisher.Publish(next));
    }
}
