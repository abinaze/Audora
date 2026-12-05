using System.Diagnostics;
using System.Windows.Input;
using System.Windows.Threading;
using Audora.App.Infrastructure;
using Audora.Core.Audio;
using Audora.Core.Cleanup;
using Audora.Core.Devices;
using Audora.Core.Settings;

namespace Audora.App.ViewModels;

/// <summary>
/// Sends the cleaned voice of one microphone into a virtual cable while the switch is on and Audora is on, so other
/// apps can use the cable's microphone. All the slow work (finding the cable, loading Studio, starting and stopping)
/// runs one item at a time on a background thread, so the window never waits. Nothing is saved or sent.
/// </summary>
public sealed class MicrophoneBridgeViewModel : ObservableObject, IDisposable
{
    private readonly record struct Want(bool Enabled, bool EngineOn, string? MicId, string? MicName, string Engine, float Strength, bool SetsDefault);

    private readonly record struct State(
        bool CableFound,
        bool CableBusy,
        bool Running,
        string? Microphone,
        string? Engine,
        string? CableMicrophone,
        string? Error,
        bool HoldsDefault = false,
        string? DefaultError = null);

    private readonly DeviceEnumerator _devices;
    private readonly Dispatcher _ui;
    private readonly List<SavedMicrophone> _saved;
    private readonly object _gate = new();
    private Task _tail = Task.CompletedTask;
    private Want _want;
    private int _queued;
    private int _liveQueued;
    private volatile bool _disposed;

    // Only the background worker touches these.
    private MicrophoneBridge? _bridge;
    private string? _bridgeMicrophone;
    private string? _bridgeCable;
    private string? _stopReason;
    private State _last;
    private readonly DefaultInputGuard _input = new(new WindowsDefaultInput());
    private string? _defaultError;

    // Only the window thread touches these.
    private bool _enabled;
    private bool _engineOn;
    private bool _shown;
    private bool _setsDefault;
    private string _defaultText = "When this runs, Audora makes the cable's microphone your Windows default microphone, so every app uses it. It puts your own microphone back when this stops.";
    private bool _known;
    private string? _micId;
    private string? _micName;
    private State _state;
    private string _text = "Looking for a virtual cable.";

    public MicrophoneBridgeViewModel(DeviceEnumerator devices, Dispatcher ui, List<SavedMicrophone> saved, bool enabled, string? microphoneId, bool setsDefault = true)
    {
        _devices = devices;
        _ui = ui;
        _saved = saved;
        _enabled = enabled;
        _setsDefault = setsDefault;
        Enqueue(RecoverDefaults);
        _micId = string.IsNullOrWhiteSpace(microphoneId) ? null : microphoneId;
        _micName = _micId is null
            ? null
            : saved.FirstOrDefault(s => string.Equals(s.Id, _micId, StringComparison.OrdinalIgnoreCase))?.Name;
        UseSelectedCommand = new RelayCommand(UseSelected, () => CanUseSelected);
        RefreshWant();
    }

    public RelayCommand UseSelectedCommand { get; }

    /// <summary>Opens the page where the free VB-CABLE is downloaded. Set by the main view model.</summary>
    public ICommand? GetCableCommand { get; set; }

    /// <summary>Gives the microphone that is picked on the Microphone page. Set by that page.</summary>
    public Func<(string Id, string Name)?>? SelectedMicrophone { get; set; }

    /// <summary>The switch. It is saved, and it only does something while Audora is on.</summary>
    public bool Enabled
    {
        get => _enabled;
        set
        {
            if (value == _enabled)
            {
                return;
            }

            if (value && _micId is null)
            {
                var selected = SelectedMicrophone?.Invoke();
                if (selected is null)
                {
                    Text = "Pick a microphone above first, then switch this on.";
                    _ui.BeginInvoke(new Action(() => Raise(nameof(Enabled))));
                    return;
                }

                SetMicrophone(selected.Value.Id, selected.Value.Name);
            }

            _enabled = value;
            Raise();
            Log.Info(value ? "The microphone bridge was switched on." : "The microphone bridge was switched off.");
            Rebuild();
            Evaluate();
        }
    }

    /// <summary>The microphone the bridge listens to, or null.</summary>
    public string? MicrophoneId => _micId;

    public string MicrophoneText => _micId is null
        ? "No microphone is chosen yet."
        : "Microphone: " + (_micName ?? "your microphone");

    public string Text
    {
        get => _text;
        private set => Set(ref _text, value);
    }

    /// <summary>Make the cable's microphone the Windows default microphone while the bridge runs, and put the old one back after.</summary>
    public bool SetsDefault
    {
        get => _setsDefault;
        set
        {
            if (value == _setsDefault)
            {
                return;
            }

            _setsDefault = value;
            Raise();
            Log.Info(value
                ? "The cleaned microphone will become the Windows default microphone while it runs."
                : "The cleaned microphone will no longer change the Windows default microphone.");
            RebuildDefault();
            Evaluate();
        }
    }

    public string DefaultText
    {
        get => _defaultText;
        private set => Set(ref _defaultText, value);
    }

    /// <summary>True when no virtual cable was found, so the download button is shown.</summary>
    public bool CableMissing => _known && !_state.CableFound;

    /// <summary>True when the microphone picked on the page is not the one the bridge uses.</summary>
    public bool CanUseSelected
    {
        get
        {
            var selected = SelectedMicrophone?.Invoke();
            return selected is not null && !string.Equals(selected.Value.Id, _micId, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>Audora was turned on or off.</summary>
    public void SetEngine(bool on)
    {
        if (_engineOn == on)
        {
            return;
        }

        _engineOn = on;
        Evaluate();
    }

    /// <summary>The Microphone page was shown or refreshed.</summary>
    public void Shown()
    {
        _shown = true;
        Evaluate();
    }

    /// <summary>Called from any thread when Windows says a device changed.</summary>
    public void OnDevicesChanged()
    {
        if (_disposed)
        {
            return;
        }

        _ui.BeginInvoke(new Action(() =>
        {
            if (_enabled || _shown)
            {
                Evaluate();
            }
        }));
    }

    /// <summary>The choice of microphone on the page changed, so the button that copies it may need to show.</summary>
    public void SelectionChanged()
    {
        Raise(nameof(CanUseSelected));
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>The engine or strength saved for a microphone changed.</summary>
    public void SettingsChanged(string microphoneId)
    {
        if (_disposed || !string.Equals(microphoneId, _micId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        RefreshWant();
        if (Interlocked.Exchange(ref _liveQueued, 1) == 0)
        {
            Enqueue(ApplyLive);
        }
    }

    /// <summary>Looks at everything again and starts, stops or restarts the bridge as needed.</summary>
    public void Evaluate()
    {
        if (_disposed)
        {
            return;
        }

        RefreshWant();
        if (Interlocked.Exchange(ref _queued, 1) == 0)
        {
            Enqueue(Reconcile);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Task tail;
        lock (_gate)
        {
            _tail = _tail.ContinueWith(_ => StopBridge(), TaskScheduler.Default);
            tail = _tail;
        }

        try
        {
            tail.Wait(TimeSpan.FromSeconds(3));
        }
        catch (Exception ex)
        {
            Log.Error("Stopping the microphone bridge failed", ex);
        }
    }

    // ---------- window thread ----------

    private void UseSelected()
    {
        var selected = SelectedMicrophone?.Invoke();
        if (selected is null)
        {
            return;
        }

        SetMicrophone(selected.Value.Id, selected.Value.Name);
        SelectionChanged();
        Log.Info("The microphone bridge now uses " + selected.Value.Name + ".");
        Rebuild();
        Evaluate();
    }

    private void SetMicrophone(string id, string name)
    {
        _micId = id;
        _micName = name;
        Raise(nameof(MicrophoneId));
        Raise(nameof(MicrophoneText));
    }

    private void RefreshWant()
    {
        var record = _micId is null
            ? null
            : _saved.FirstOrDefault(s => string.Equals(s.Id, _micId, StringComparison.OrdinalIgnoreCase));
        var engine = NoiseEngines.Normalize(record?.NoiseEngine);
        var strength = record is null ? 1f : (float)Math.Clamp(record.NoiseStrength / 100.0, 0.0, 1.0);
        lock (_gate)
        {
            _want = new Want(_enabled, _engineOn, _micId, _micName, engine, strength, _setsDefault);
        }
    }

    private void RebuildDefault()
    {
        DefaultText = _state.DefaultError
            ?? (_state.HoldsDefault
                ? "Windows now uses the cable's microphone as your default microphone. Audora puts your own microphone back when this stops."
                : _setsDefault
                    ? "When this runs, Audora makes the cable's microphone your Windows default microphone, so every app uses it. It puts your own microphone back when this stops."
                    : "Your Windows default microphone is not changed. Choose the cable's microphone in each app.");
    }

    private void Apply(State state)
    {
        if (_disposed)
        {
            return;
        }

        _known = true;
        _state = state;
        if (state.Microphone is not null && state.Microphone != _micName)
        {
            _micName = state.Microphone;
            Raise(nameof(MicrophoneText));
        }

        Rebuild();
    }

    private void Rebuild()
    {
        Text = _known
            ? BridgeText.Describe(
                _state.CableFound,
                _state.CableBusy,
                _enabled,
                _engineOn,
                _state.Running,
                _state.Microphone ?? _micName,
                _state.Engine,
                _state.CableMicrophone,
                _state.Error)
            : "Looking for a virtual cable.";
        Raise(nameof(CableMissing));
        RebuildDefault();
    }

    // ---------- background worker ----------

    private void Enqueue(Action action)
    {
        lock (_gate)
        {
            _tail = _tail.ContinueWith(_ =>
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    Log.Error("The microphone bridge task failed", ex);
                }
            }, TaskScheduler.Default);
        }
    }

    private void Publish(State state) => _ui.BeginInvoke(new Action(() => Apply(state)));

    private void ApplyLive()
    {
        Interlocked.Exchange(ref _liveQueued, 0);
        if (_disposed)
        {
            return;
        }

        Want want;
        lock (_gate)
        {
            want = _want;
        }

        var bridge = _bridge;
        if (bridge is null)
        {
            return;
        }

        if (bridge.IsRunning && bridge.Engine == want.Engine)
        {
            bridge.Strength = want.Strength;
            return;
        }

        if (Interlocked.Exchange(ref _queued, 1) == 0)
        {
            Enqueue(Reconcile);
        }
    }

    private void Reconcile()
    {
        Interlocked.Exchange(ref _queued, 0);
        if (_disposed)
        {
            StopBridge();
            return;
        }

        Want want;
        lock (_gate)
        {
            want = _want;
        }

        IReadOnlyList<AudioDeviceInfo> render;
        IReadOnlyList<AudioDeviceInfo> capture;
        try
        {
            render = _devices.GetActiveRenderDevices();
            capture = _devices.GetCaptureDevices();
        }
        catch (Exception ex)
        {
            Log.Error("The microphone bridge could not list the audio devices", ex);
            return;
        }

        var pairs = VirtualCable.FindPairs(render, capture);
        var defaultOutput = render.FirstOrDefault(d => d.IsDefault)?.Id;
        var cable = VirtualCable.Choose(pairs, defaultOutput);
        var run = want.Enabled && want.EngineOn && want.MicId is not null;
        var microphone = want.MicId is null
            ? null
            : capture.FirstOrDefault(d => d.Status == DeviceStatus.Active
                && string.Equals(d.Id, want.MicId, StringComparison.OrdinalIgnoreCase));

        string? error = null;
        if (run && cable is not null && microphone is not null)
        {
            error = EnsureRunning(want, microphone.Name, cable);
        }
        else
        {
            StopBridge();
            if (run && cable is not null)
            {
                error = (want.MicName ?? "The microphone") + " is not connected. The bridge starts again when it is back.";
            }
        }

        if (!run)
        {
            _stopReason = null;
        }

        error ??= run ? _stopReason : null;

        SyncDefault(want, cable, run && microphone is not null && _bridge is { IsRunning: true });

        var bridge = _bridge;
        var running = bridge is { IsRunning: true };
        var state = new State(
            pairs.Count > 0,
            pairs.Count > 0 && cable is null,
            running,
            microphone?.Name,
            running ? bridge?.ActiveEngine : null,
            cable?.CaptureName,
            error,
            _input.IsHolding,
            _defaultError);
        _last = state;
        Publish(state);
    }

    // Runs on the worker. The default microphone is held only while the bridge really runs and the switch is on.
    private void SyncDefault(Want want, CablePair? cable, bool running)
    {
        if (running && want.SetsDefault && cable is not null)
        {
            var held = _input.IsHolding;
            _defaultError = _input.TakeOver(cable.CaptureId, want.MicId);
            if (!held && _input.IsHolding)
            {
                Log.Info($"The Windows default microphone is now {cable.CaptureName}. Audora puts the old one back when this stops.");
                var guardNote = GuardLauncher.Start();
                if (guardNote is not null)
                {
                    Log.Info(guardNote);
                }
            }

            if (_defaultError is not null)
            {
                Log.Info(_defaultError);
            }

            return;
        }

        _defaultError = null;
        var message = _input.GiveBack();
        if (message is not null)
        {
            Log.Info(message);
        }
    }

    // Runs once at start. If an earlier run ended without giving the microphone back, it goes back now.
    private void RecoverDefaults()
    {
        var message = _input.GiveBack();
        if (message is not null)
        {
            Log.Info("Audora found a default microphone left over from an earlier run. " + message);
        }
    }

    private string? EnsureRunning(Want want, string microphoneName, CablePair cable)
    {
        var current = _bridge;
        if (current is { IsRunning: true }
            && string.Equals(_bridgeMicrophone, want.MicId, StringComparison.OrdinalIgnoreCase)
            && string.Equals(_bridgeCable, cable.RenderId, StringComparison.OrdinalIgnoreCase)
            && current.Engine == want.Engine)
        {
            current.Strength = want.Strength;
            return null;
        }

        StopBridge(false);
        var bridge = new MicrophoneBridge(want.MicId!, cable.RenderId)
        {
            Engine = want.Engine,
            Strength = want.Strength,
        };

        var watch = Stopwatch.StartNew();
        var error = bridge.Start();
        watch.Stop();
        if (error is not null)
        {
            bridge.Dispose();
            Log.Info("The microphone bridge could not start: " + error);
            return error;
        }

        bridge.Stopped += reason => OnBridgeStopped(bridge, reason);
        _bridge = bridge;
        _bridgeMicrophone = want.MicId;
        _bridgeCable = cable.RenderId;
        _stopReason = null;
        Log.Info($"The microphone bridge started: {microphoneName} goes into {cable.Pair} with the {bridge.ActiveEngine} engine, ready in {watch.ElapsedMilliseconds} ms.");
        if (bridge.EngineNote is not null)
        {
            Log.Info(bridge.EngineNote);
        }

        return null;
    }

    private void OnBridgeStopped(MicrophoneBridge bridge, string reason)
    {
        Enqueue(() =>
        {
            if (!ReferenceEquals(_bridge, bridge))
            {
                return;
            }

            StopBridge();
            _stopReason = reason;
            Log.Info("The microphone bridge stopped by itself: " + reason);
            var state = _last with { Running = false, Engine = null, Error = reason, HoldsDefault = _input.IsHolding };
            _last = state;
            Publish(state);
        });
    }

    private void StopBridge(bool giveBack = true)
    {
        StopBridgeCore();
        if (giveBack)
        {
            var message = _input.GiveBack();
            if (message is not null)
            {
                Log.Info(message);
            }
        }
    }

    private void StopBridgeCore()
    {
        var bridge = _bridge;
        _bridge = null;
        _bridgeMicrophone = null;
        _bridgeCable = null;
        if (bridge is null)
        {
            return;
        }

        try
        {
            bridge.Dispose();
        }
        catch (Exception ex)
        {
            Log.Error("Stopping the microphone bridge failed", ex);
        }

        Log.Info("The microphone bridge stopped.");
    }
}
