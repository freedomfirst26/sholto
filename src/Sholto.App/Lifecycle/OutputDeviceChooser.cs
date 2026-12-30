using Sholto.App.Audio.Output;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Output;
using Sholto.Data.Timing;

namespace Sholto.App.Lifecycle;

/// <summary>See <see cref="IOutputDeviceChooser"/>: lists the output devices, picks or asks for the master
/// device, starts the audio output on it, and handles the menu's device change.</summary>
public sealed class OutputDeviceChooser(
    IAudioOutputEnumerator outputEnumerator,
    IAudioOutput audioOutput,
    IControllerSoundCard controllerSoundCard,
    ISettingPreference outputDevicePreference,
    IAppThread appThread,
    IEventPublisher publisher,
    ILog log) : IOutputDeviceChooser
{
    private readonly IAudioOutputEnumerator _outputEnumerator = outputEnumerator;
    private readonly IAudioOutput _audioOutput = audioOutput;
    private readonly IControllerSoundCard _controllerSoundCard = controllerSoundCard;
    private readonly ISettingPreference _outputDevicePreference = outputDevicePreference;
    private readonly IAppThread _appThread = appThread;
    private readonly IEventPublisher _publisher = publisher;
    private readonly ILog _log = log;

    // The question currently put to the user, if any: completed by the matching Choose command.
    private TaskCompletionSource<string?>? _deviceAnswer;
    // The device master really plays on, from the last route the audio output reported (app thread only). Null until the engine starts.
    private string? _masterDevice;
    // The last device choice in line (app thread only). One at a time, from listing the devices until the answer has been
    // applied: listing takes a while before anything is asked, so the startup sequence and the menu could otherwise overlap.
    private Task _lastChoice = Task.CompletedTask;
    // The menu's latest change (app thread only): a second click while it runs adds nothing.
    private Task _change = Task.CompletedTask;
    // What to route master back to when a device that was unplugged reappears under the same name (a USB
    // replug): the saved wish at the moment of the unplug, or the master device itself when nothing was saved.
    private string? _absentWish;
    private CancellationTokenSource? _watchCts;
    // App shutdown: no watch tick may start a switch after Stop (the audio output is being stopped).
    private volatile bool _stopped;

    public Task StartAudioAsync(Task beforeAsking) => InTurnAsync(() => ChooseAndStartAsync(beforeAsking));

    /// <summary>Joins the line on the app thread, waits for the choice before it, then runs its own.</summary>
    private async Task InTurnAsync(Func<Task> choice)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var before = await _appThread.InvokeAsync(() =>
        {
            var last = _lastChoice;
            _lastChoice = done.Task;
            return last;
        }).ConfigureAwait(false);
        try
        {
            await before.ConfigureAwait(false);
            await choice().ConfigureAwait(false);
        }
        finally { done.SetResult(); }
    }

    private async Task ChooseAndStartAsync(Task beforeAsking)
    {
        // P7: the devices are listed before the database is awaited.
        var allDevices = await Task.Run(() => _outputEnumerator.EnumerateOutputs()).ConfigureAwait(false);
        if (allDevices.Count == 0)
        {
            _log.Warn("No audio output devices found.");
            return;
        }

        // The controller's sound card is offered first: AudioEngine always opens it when it is connected (4ch:
        // master 1-2 + headphone cue 3-4), and choosing it keeps master there instead of re-routing it to
        // speakers. See AudioEngine.Start for the full story.
        var devices = ControllerFirst(allDevices);
        bool controllerCardPresent = devices.Any(d => _controllerSoundCard.Matches(d.Name));
        bool speakersPresent = devices.Any(d => !_controllerSoundCard.Matches(d.Name));

        var savedName = await _outputDevicePreference.GetAsync().ConfigureAwait(false);
        var chosen = devices.FirstOrDefault(d => d.Name == savedName);

        // The controller's card alone is no choice to ask about: master plays on it either way.
        if (chosen is null && speakersPresent)
        {
            // Not while the Folders panel is open: wait for its question to be settled.
            await beforeAsking.ConfigureAwait(false);
            chosen = await RequestDeviceAsync(devices, savedName).ConfigureAwait(false);
        }

        // No speaker chosen (cancelled/none): fine if the controller is here to fall back on (master+cue
        // both play from it, like before this feature). Otherwise there's genuinely nothing to play through.
        if (chosen is null && !controllerCardPresent) return;

        if (chosen is not null)
            await _outputDevicePreference.SetAsync(chosen.Name).ConfigureAwait(false);

        var route = await _audioOutput.StartAsync(chosen?.Name).ConfigureAwait(false);
        await _appThread.InvokeAsync(() => _masterDevice = route.DeviceName).ConfigureAwait(false);
        StartWatching();
    }

    /// <summary>Menu entry point: ask which device master should play through and switch to it. Nothing
    /// happens if the user cancels or picks the device already in use. The controller's card, when connected,
    /// is offered first; if it is the only device connected there is nothing to offer and master stays on it. When the
    /// engine has stopped (a fault, a card pulled out) every device is offered and any choice starts it again. Ignored while a
    /// question is open or the last click is still being handled; while audio is starting it waits its turn.</summary>
    public void Handle(in ChangeOutputDevice command)
    {
        if (_deviceAnswer is not null || !_change.IsCompleted) return;
        _change = ChangeOutputDeviceAsync();
    }

    private async Task ChangeOutputDeviceAsync()
    {
        try { await InTurnAsync(ChooseAndSwitchAsync).ConfigureAwait(false); }
        catch (Exception ex) { _log.Error($"changing the output device failed: {ex.Message}"); }
    }

    private async Task ChooseAndSwitchAsync()
    {
        // The controller's sound card first — see StartAudioAsync's comment.
        var allDevices = await Task.Run(() => _outputEnumerator.EnumerateOutputs()).ConfigureAwait(false);
        var devices = ControllerFirst(allDevices);
        var stopped = _audioOutput.HasStopped;
        if (devices.Count == 0 || (!stopped && !devices.Any(d => !_controllerSoundCard.Matches(d.Name)))) return;

        // Where master really plays (not the saved wish), if it is one of the devices on offer. A failed route
        // leaves it on the controller: then the controller reads as in use and the speakers can be picked again.
        var masterDevice = await _appThread.InvokeAsync(() => _masterDevice).ConfigureAwait(false);
        var currentName = !stopped && devices.Any(d => d.Name == masterDevice) ? masterDevice : null;
        var chosen = await RequestDeviceAsync(devices, currentName).ConfigureAwait(false);
        if (chosen is null || chosen.Name == currentName) return;

        await _outputDevicePreference.SetAsync(chosen.Name).ConfigureAwait(false);
        // The DJ picked a device on purpose: any wish to route back to an unplugged one is dropped.
        _absentWish = null;

        var route = await _audioOutput.SwitchAsync(chosen.Name).ConfigureAwait(false);
        await _appThread.InvokeAsync(() => _masterDevice = route.DeviceName).ConfigureAwait(false);
    }

    public void Handle(in ChooseOutputDevice command)
    {
        var answer = _deviceAnswer;
        if (answer is null) return;
        _deviceAnswer = null;
        answer.TrySetResult(command.Name);
    }

    /// <summary>Stops the device watch (app shutdown).</summary>
    public void Stop()
    {
        _stopped = true;
        var cts = Interlocked.Exchange(ref _watchCts, null);
        cts?.Cancel();
        cts?.Dispose();
    }

    // Watches for the device master plays on being unplugged, and for it coming back under the same name:
    // the saved wish survives the unplug, so a replug routes master back onto it without asking.
    private void StartWatching()
    {
        if (_stopped) return;
        var cts = new CancellationTokenSource();
        var token = cts.Token;
        if (Interlocked.CompareExchange(ref _watchCts, cts, null) is not null)
        {
            cts.Dispose();
            return;
        }
        if (_stopped)
        {
            // Stop may already have taken and disposed it; only clean up if it is still ours.
            if (Interlocked.CompareExchange(ref _watchCts, null, cts) == cts)
            {
                cts.Cancel();
                cts.Dispose();
            }
            return;
        }
        _ = WatchAsync(token);
    }

    private async Task WatchAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested && !_stopped)
            {
                try { await Task.Delay(2000, ct).ConfigureAwait(false); }
                catch (OperationCanceledException) { break; }
                try { await RecheckInTurnAsync(ct).ConfigureAwait(false); }
                catch (Exception ex) { _log.Warn($"output-device watch skipped a tick: {ex.Message}"); }
            }
        }
        catch (Exception ex) { _log.Warn($"output-device watch stopped: {ex.Message}"); }
    }

    private async Task RecheckInTurnAsync(CancellationToken ct)
    {
        if (_stopped || ct.IsCancellationRequested) return;
        // While the device question is open the user's answer routes; don't race it.
        if (await _appThread.InvokeAsync(() => _deviceAnswer is not null).ConfigureAwait(false)) return;
        // Otherwise the watch takes its turn in the line, like every other device choice.
        await InTurnAsync(() => RecheckAsync(ct)).ConfigureAwait(false);
    }

    private async Task RecheckAsync(CancellationToken ct)
    {
        if (_stopped || ct.IsCancellationRequested) return;
        var devices = await Task.Run(() => _outputEnumerator.EnumerateOutputs()).ConfigureAwait(false);
        if (_stopped || ct.IsCancellationRequested) return;
        var masterDevice = await _appThread.InvokeAsync(() => _masterDevice).ConfigureAwait(false);

        // The device master fell back from is back: route master onto it again without asking. Also restart
        // the engine when it went silent because the only device was pulled (the card is back, nothing reopened it).
        if (_absentWish is { } wish && devices.Any(d => d.Name == wish)
            && (masterDevice != wish || _audioOutput.HasStopped))
        {
            if (_stopped || ct.IsCancellationRequested) return;
            var route = await _audioOutput.SwitchAsync(wish).ConfigureAwait(false);
            await _appThread.InvokeAsync(() => _masterDevice = route.DeviceName).ConfigureAwait(false);
            if (route.DeviceName == wish)
            {
                _absentWish = null;
                _log.Info($"output device '{wish}' is back — master routed back onto it");
            }
            return;
        }

        if (masterDevice is null) return;  // nothing routed yet
        if (devices.Any(d => d.Name == masterDevice))
        {
            // Master is where it belongs; a wish that names it is already satisfied.
            if (_absentWish == masterDevice) _absentWish = null;
            // The engine went silent (for example the only device was pulled and is back): start it on
            // master again, even while the wish names a different device that has not returned yet.
            if (_audioOutput.HasStopped)
            {
                if (_stopped || ct.IsCancellationRequested) return;
                var restartRoute = await _audioOutput.SwitchAsync(masterDevice).ConfigureAwait(false);
                // A failed start reports no device; keep master's name so the next tick tries again.
                if (restartRoute.DeviceName is not null)
                    await _appThread.InvokeAsync(() => _masterDevice = restartRoute.DeviceName).ConfigureAwait(false);
            }
            return;
        }

        // The device master plays on is gone: remember what to route back to, then fall back to the system
        // default if there is one; with no device left at all, stay put and keep watching for the replug.
        _absentWish ??= await _outputDevicePreference.GetAsync().ConfigureAwait(false) ?? masterDevice;
        var fallback = devices.FirstOrDefault(d => d.IsDefault)?.Name ?? devices.FirstOrDefault()?.Name;
        if (fallback is null) return;
        if (_stopped || ct.IsCancellationRequested) return;
        var fallbackRoute = await _audioOutput.SwitchAsync(fallback).ConfigureAwait(false);
        // A failed fallback reports no device; keep the old master's name so the next tick tries again.
        if (fallbackRoute.DeviceName is not null)
            await _appThread.InvokeAsync(() => _masterDevice = fallbackRoute.DeviceName).ConfigureAwait(false);
        _log.Warn($"output device '{masterDevice}' disappeared — master fell back to '{fallbackRoute.DeviceName ?? "nothing"}'");
    }

    private async Task<AudioDevice?> RequestDeviceAsync(IReadOnlyList<AudioDevice> devices, string? currentName)
    {
        var choices = devices
            .Select(d => new OutputDeviceChoice(d.Name, d.IsDefault, _controllerSoundCard.Matches(d.Name)))
            .ToList();
        var answer = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        await _appThread.InvokeAsync(() =>
        {
            _deviceAnswer = answer;
            _publisher.Publish(new OutputDeviceNeeded(choices, currentName));
        });
        var name = await answer.Task.ConfigureAwait(false);
        return name is null ? null : devices.FirstOrDefault(d => d.Name == name);
    }

    /// <summary>The devices with the controller's own sound card (if connected) moved to the front, the rest in
    /// the order the system lists them.</summary>
    private List<AudioDevice> ControllerFirst(IReadOnlyList<AudioDevice> devices) =>
        devices.Where(d => _controllerSoundCard.Matches(d.Name)).OrderBy(d => _controllerSoundCard.Rank(d.Name))
            .Concat(devices.Where(d => !_controllerSoundCard.Matches(d.Name)))
            .ToList();
}
