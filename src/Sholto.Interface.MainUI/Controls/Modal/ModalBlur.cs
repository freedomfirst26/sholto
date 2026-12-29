using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Microsoft.Extensions.Options;
using Sholto.Interface.MainUI.Configuration;

namespace Sholto.Interface.MainUI.Controls.Modal;

/// <summary>Frosts the window while a modal is open: puts a <see cref="BlurEffect"/> on the content root that sits
/// under the overlay layer (never on an overlay) and grows its radius over
/// <see cref="ModalBlurOptions.FadeMilliseconds"/>. Removes the effect again when the modal closes.</summary>
public sealed class ModalBlur(IOptions<ModalBlurOptions> options, Control content) : IModalBlur
{
    private const double FrameMilliseconds = 16;

    private readonly Control _content = content;
    private readonly double _target = Math.Max(0, options.Value.BlurRadius);
    private readonly int _fadeMilliseconds = Math.Max(0, options.Value.FadeMilliseconds);
    private readonly Stopwatch _clock = new();
    private DispatcherTimer? _timer;
    private double _from;
    private double _to;

    /// <summary>The blur radius currently on the content.</summary>
    public double Radius { get; private set; }

    public void SetActive(bool active)
    {
        var to = active ? _target : 0;
        if (to == _to && (_timer is not null || Radius == to)) return;
        _to = to;
        if (_fadeMilliseconds == 0 || to == Radius)
        {
            Stop();
            Apply(to);
            return;
        }
        _from = Radius;
        _clock.Restart();
        _timer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(FrameMilliseconds), DispatcherPriority.Render, (_, _) => Step());
        _timer.Start();
    }

    private void Step()
    {
        var t = Math.Min(1, _clock.Elapsed.TotalMilliseconds / _fadeMilliseconds);
        Apply(_from + (_to - _from) * t);
        if (t >= 1) Stop();
    }

    private void Stop()
    {
        _timer?.Stop();
        _timer = null;
    }

    private void Apply(double radius)
    {
        Radius = radius;
        _content.Effect = radius > 0.01 ? new BlurEffect { Radius = radius } : null;
    }
}
