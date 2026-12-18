using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Input;
using System.Windows.Threading;
using Audora.App.Infrastructure;
using Audora.Core.Audio;
using Audora.Core.Cleanup;
using Audora.Core.Devices;
using Audora.Core.Settings;

namespace Audora.App.ViewModels;

/// <summary>One microphone you can pick.</summary>
public sealed class MicrophoneChoice : ObservableObject
{
    private bool _isActive;

    public MicrophoneChoice(string id, string name, bool isDefault)
    {
        Id = id;
        Name = name;
        IsDefault = isDefault;
        Label = isDefault ? name + " (default)" : name;
    }

    public string Id { get; }

    public string Name { get; }

    public bool IsDefault { get; }

    public string Label { get; }

    /// <summary>True for the microphone that is picked now. It is highlighted.</summary>
    public bool IsActive
    {
        get => _isActive;
        set => Set(ref _isActive, value);
    }
}

/// <summary>
/// The Microphone page. Nothing listens until you press Test, and a test stops by itself after 15 seconds. The sound
/// is measured, and the voice of the last test is kept in memory so you can play it back and delete it. It is never
/// written to disk or sent. The choices are remembered per microphone.
/// </summary>
public sealed class MicrophoneViewModel : ObservableObject, IDisposable
{
    private const int TestSeconds = 15;
    private const int TickMilliseconds = 200;

    private readonly DeviceEnumerator _devices;
    private readonly Dispatcher _ui;
    private readonly List<SavedMicrophone> _saved;
    private readonly DispatcherTimer _timer;
    private MicrophoneSession? _session;
    private MicrophoneChoice? _selected;
    private bool _noiseRemoval;
    private double _noiseStrength = 100;
    private string _engine = NoiseEngines.Default;
    private string _engineText = string.Empty;
    private readonly RecordingPlayer _player = new();
    private MicrophoneRecording? _recording;
    private string _recordingText = string.Empty;
    private string? _playing;
    private string _unavailableText = string.Empty;
    private bool _applying;
    private bool _testing;
    private bool _starting;
    private bool _cancelStart;
    private int _elapsedMs;
    private float _peak;
    private double _inputSquares;
    private double _outputSquares;
    private int _levelTicks;
    private double _inputBar;
    private double _outputBar;
    private string _inputText = string.Empty;
    private string _outputText = string.Empty;
    private string _status = "Pick a microphone and press Test.";

    public MicrophoneViewModel(DeviceEnumerator devices, Dispatcher ui, List<SavedMicrophone> saved, MicrophoneBridgeViewModel? bridge = null)
    {
        _devices = devices;
        _ui = ui;
        _saved = saved;
        Bridge = bridge;
        if (bridge is not null)
        {
            bridge.SelectedMicrophone = SelectedForBridge;
            bridge.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(MicrophoneBridgeViewModel.Enabled))
                {
                    Raise(nameof(ShowNoiseOptions));
                }
            };
        }
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        _timer.Tick += (_, _) => OnTick();

        ChooseCommand = new RelayCommand(p =>
        {
            if (p is MicrophoneChoice choice)
            {
                Select(choice);
            }
        });
        TestCommand = new RelayCommand(ToggleTest, () => _selected is not null);
        PlayBeforeCommand = new RelayCommand(() => PlayRecording(false), () => _recording is not null);
        PlayAfterCommand = new RelayCommand(() => PlayRecording(true), () => _recording is not null);
        DeleteRecordingCommand = new RelayCommand(DeleteRecording, () => _recording is not null);
        _player.Finished += () => _ui.BeginInvoke(new Action(OnPlaybackFinished));
        RefreshCommand = new RelayCommand(Refresh);
        OpenSoundSettingsCommand = new RelayCommand(OpenSoundSettings);
        ChooseEngineCommand = new RelayCommand(
            p =>
            {
                if (p is string engine)
                {
                    NoiseEngine = engine;
                }
            },
            _ => CanChangeEngine);
    }

    public ObservableCollection<MicrophoneChoice> Microphones { get; } = new();

    /// <summary>The card that sends the cleaned microphone to other apps.</summary>
    public MicrophoneBridgeViewModel? Bridge { get; }

    /// <summary>The Strength and Engine rows matter when noise removal is on for the test, or when the bridge is on.</summary>
    public bool ShowNoiseOptions => _noiseRemoval || (Bridge?.Enabled ?? false);

    public RelayCommand ChooseCommand { get; }

    public RelayCommand TestCommand { get; }

    public RelayCommand ChooseEngineCommand { get; }

    /// <summary>The two engines as buttons. The chosen one is highlighted.</summary>
    public ObservableCollection<ChoiceChip> EngineChoices { get; } = new()
    {
        new ChoiceChip(NoiseEngines.Studio, "Studio", "DeepFilterNet3. Cleanest in our tests. Uses more of the processor.") { IsActive = true },
        new ChoiceChip(NoiseEngines.Standard, "Standard", "RNNoise. Light on the processor."),
    };

    public RelayCommand PlayBeforeCommand { get; }

    public RelayCommand PlayAfterCommand { get; }

    public RelayCommand DeleteRecordingCommand { get; }

    public RelayCommand RefreshCommand { get; }

    public RelayCommand OpenSoundSettingsCommand { get; }

    public bool HasMicrophones => Microphones.Count > 0;

    public bool HasNoMicrophones => Microphones.Count == 0;

    public bool HasSelection => _selected is not null;

    public string SelectedText => _selected is null ? "No microphone selected." : "Selected: " + _selected.Name;

    public bool IsTesting => _testing;

    public string TestButtonText => _testing ? "Stop test" : "Test microphone";

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public double InputBar
    {
        get => _inputBar;
        private set => Set(ref _inputBar, value);
    }

    public double OutputBar
    {
        get => _outputBar;
        private set => Set(ref _outputBar, value);
    }

    public string InputText
    {
        get => _inputText;
        private set => Set(ref _inputText, value);
    }

    public string OutputText
    {
        get => _outputText;
        private set => Set(ref _outputText, value);
    }

    /// <summary>Removes steady background noise from this microphone's voice during the test. Off until switched on.</summary>
    public bool NoiseRemoval
    {
        get => _noiseRemoval;
        set
        {
            if (Set(ref _noiseRemoval, value) && !_applying)
            {
                Remember();
                Raise(nameof(ShowNoiseOptions));
                if (_session is not null)
                {
                    _session.NoiseRemoval = value;
                    UpdateEngineText();
                }
            }
        }
    }

    /// <summary>0 keeps the original sound, 100 plays only the cleaned sound.</summary>
    public double NoiseStrength
    {
        get => _noiseStrength;
        set
        {
            if (Set(ref _noiseStrength, Math.Clamp(Math.Round(value), 0, 100)) && !_applying)
            {
                Remember();
                if (_session is not null)
                {
                    _session.Strength = (float)(_noiseStrength / 100.0);
                }
            }
        }
    }

    /// <summary>"Studio" or "Standard", saved with the microphone. Changing it during a test starts the test again with the new engine.</summary>
    public string NoiseEngine
    {
        get => _engine;
        set
        {
            var engine = NoiseEngines.Normalize(value);
            if (_starting || !Set(ref _engine, engine))
            {
                return;
            }

            if (!_applying)
            {
                Remember();
            }

            // A running test uses one engine, so a new engine means a new test.
            if (_testing && !_applying)
            {
                EndTest(false);
                StartTest();
            }

            UpdateEngineText();
        }
    }

    /// <summary>The engine can be changed at any time, also while a test is running.</summary>
    public bool CanChangeEngine => _selected is not null;

    /// <summary>A plain sentence about the engine in use, or why Standard is used instead.</summary>
    public string EngineText
    {
        get => _engineText;
        private set => Set(ref _engineText, value);
    }

    /// <summary>True when the voice of the last test is kept in memory.</summary>
    public bool HasRecording => _recording is not null;

    /// <summary>A plain paragraph about the kept recording.</summary>
    public string RecordingText
    {
        get => _recordingText;
        private set => Set(ref _recordingText, value);
    }

    public string PlayBeforeText => _playing == "Before" ? "Stop" : "Play before cleaning";

    public string PlayAfterText => _playing == "After" ? "Stop" : "Play after cleaning";

    /// <summary>Microphones Windows knows but cannot use now, and why. Audora does not change these.</summary>
    public string UnavailableText
    {
        get => _unavailableText;
        private set
        {
            if (Set(ref _unavailableText, value))
            {
                Raise(nameof(HasUnavailable));
            }
        }
    }

    public bool HasUnavailable => _unavailableText.Length > 0;

    /// <summary>Lists the microphones that are connected now. Called when the page is shown.</summary>
    public void Refresh()
    {
        if (_testing)
        {
            return;
        }

        List<AudioDeviceInfo> active;
        var unavailable = new List<AudioDeviceInfo>();
        try
        {
            var all = _devices.GetCaptureDevices();
            active = all.Where(d => d.Status == DeviceStatus.Active && !VirtualCable.IsCableMicrophone(d.Name)).ToList();
            unavailable = all.Where(d => (d.Status is DeviceStatus.Disabled or DeviceStatus.Unplugged) && !VirtualCable.IsCableMicrophone(d.Name)).ToList();
        }
        catch (Exception ex)
        {
            Log.Error("Could not list microphones", ex);
            active = new List<AudioDeviceInfo>();
        }

        Microphones.Clear();
        foreach (var info in active)
        {
            Microphones.Add(new MicrophoneChoice(info.Id, info.Name, info.IsDefault));
        }

        UnavailableText = MicrophoneList.DescribeUnavailable(unavailable);

        var keep = _selected is null ? null : Microphones.FirstOrDefault(m => m.Id == _selected.Id);
        Select(keep ?? Microphones.FirstOrDefault(m => m.IsDefault) ?? Microphones.FirstOrDefault());
        Raise(nameof(HasMicrophones));
        Raise(nameof(HasNoMicrophones));
        Bridge?.Shown();
    }

    /// <summary>Stops a running test. Safe to call at any time.</summary>
    public void StopTest()
    {
        _cancelStart = _starting;
        EndTest(true);
    }

    public void Dispose()
    {
        EndTest(false);
        _cancelStart = _starting;
        _player.Dispose();
    }

    private void Select(MicrophoneChoice? choice)
    {
        if (_testing)
        {
            Status = "Stop the test to pick another microphone.";
            return;
        }

        _selected = choice;
        foreach (var microphone in Microphones)
        {
            microphone.IsActive = ReferenceEquals(microphone, choice);
        }

        _applying = true;
        try
        {
            var record = choice is null
                ? null
                : _saved.FirstOrDefault(s => string.Equals(s.Id, choice.Id, StringComparison.OrdinalIgnoreCase));
            Set(ref _noiseRemoval, record?.NoiseRemoval ?? false, nameof(NoiseRemoval));
            Set(ref _noiseStrength, record?.NoiseStrength ?? 100, nameof(NoiseStrength));
            Set(ref _engine, NoiseEngines.Normalize(record?.NoiseEngine), nameof(NoiseEngine));
        }
        finally
        {
            _applying = false;
        }

        Raise(nameof(SelectedText));
        Raise(nameof(CanChangeEngine));
        UpdateEngineText();
        Raise(nameof(HasSelection));
        Raise(nameof(ShowNoiseOptions));
        Bridge?.SelectionChanged();
        CommandManager.InvalidateRequerySuggested();
    }

    private (string Id, string Name)? SelectedForBridge() => _selected is null ? null : (_selected.Id, _selected.Name);

    private void Remember()
    {
        if (_selected is null)
        {
            return;
        }

        var record = _saved.FirstOrDefault(s => string.Equals(s.Id, _selected.Id, StringComparison.OrdinalIgnoreCase));
        if (record is null)
        {
            record = new SavedMicrophone { Id = _selected.Id };
            _saved.Add(record);
        }

        record.Name = _selected.Name;
        record.LastSeenUtc = DateTime.UtcNow;
        record.NoiseRemoval = _noiseRemoval;
        record.NoiseStrength = _noiseStrength;
        record.NoiseEngine = _engine;
        Bridge?.SettingsChanged(_selected.Id);
    }

    private void ToggleTest()
    {
        if (_testing)
        {
            EndTest(true);
        }
        else
        {
            StartTest();
        }
    }

    private async void StartTest()
    {
        var selected = _selected;
        if (selected is null || _starting)
        {
            return;
        }

        _starting = true;
        _cancelStart = false;
        Status = "Starting the microphone.";
        var session = new MicrophoneSession(selected.Id)
        {
            NoiseRemoval = _noiseRemoval,
            Strength = (float)(_noiseStrength / 100.0),
            Engine = _engine,
            RecordVoice = true,
        };

        // Studio loads its model while it starts, so the start runs off the window thread.
        var watch = System.Diagnostics.Stopwatch.StartNew();
        string? error;
        try
        {
            error = await Task.Run(session.Start);
        }
        catch (Exception ex)
        {
            error = "The microphone could not start: " + ex.Message.Trim();
        }

        watch.Stop();
        _starting = false;
        if (error is not null || _cancelStart)
        {
            session.Dispose();
            if (error is not null)
            {
                Status = error;
            }

            return;
        }

        session.Stopped += OnSessionStopped;
        StopPlayback();
        ClearRecording();
        _session = session;
        _elapsedMs = 0;
        _peak = 0f;
        _inputSquares = 0;
        _outputSquares = 0;
        _levelTicks = 0;
        _testing = true;
        Status = NoiseRemovalNote(session) ?? $"Listening for {TestSeconds} seconds. Speak, or make the noise you want to remove.";
        _timer.Start();
        Log.Info($"Microphone test started on {selected.Name} with the {session.ActiveEngine} engine, ready in {watch.ElapsedMilliseconds} ms.");
        if (session.EngineNote is not null)
        {
            Log.Info(session.EngineNote);
        }

        UpdateEngineText();
        RaiseTestState();
    }

    private static string? NoiseRemovalNote(MicrophoneSession session) =>
        session.NoiseRemovalFailed ? "Noise removal could not start: " + session.NoiseRemovalReason : null;

    private void OnTick()
    {
        var session = _session;
        if (session is null)
        {
            return;
        }

        var levels = session.TakeLevels();
        InputBar = MicrophoneMeter.Bar(levels.InputRms);
        OutputBar = MicrophoneMeter.Bar(levels.OutputRms);
        InputText = MicrophoneMeter.Db(levels.InputRms).ToString("0") + " dB";
        OutputText = MicrophoneMeter.Db(levels.OutputRms).ToString("0") + " dB";

        if (levels.InputPeak > _peak)
        {
            _peak = levels.InputPeak;
        }

        _inputSquares += (double)levels.InputRms * levels.InputRms;
        _outputSquares += (double)levels.OutputRms * levels.OutputRms;
        _levelTicks++;
        _elapsedMs += TickMilliseconds;

        if (_elapsedMs >= TestSeconds * 1000)
        {
            EndTest(true);
        }
    }

    private void OnSessionStopped(string? message)
    {
        var session = _session;
        _ui.BeginInvoke(new Action(() =>
        {
            if (session is null || !ReferenceEquals(_session, session))
            {
                return;
            }

            EndTest(false);
            Status = message ?? "The microphone stopped.";
        }));
    }

    private void EndTest(bool summarize)
    {
        if (!_testing)
        {
            return;
        }

        _timer.Stop();
        var session = _session;
        _session = null;
        _testing = false;
        if (session is not null)
        {
            session.Stopped -= OnSessionStopped;
            session.Dispose();
        }

        InputBar = 0;
        OutputBar = 0;
        InputText = string.Empty;
        OutputText = string.Empty;

        if (summarize && _levelTicks > 0)
        {
            var inputRms = (float)Math.Sqrt(_inputSquares / _levelTicks);
            var outputRms = (float)Math.Sqrt(_outputSquares / _levelTicks);
            var verdict = MicrophoneCheck.Judge(_peak);
            bool? mutedInWindows = verdict == MicrophoneVerdict.Silent && _selected is not null
                ? EndpointVolume.GetMuted(_selected.Id)
                : null;
            var level = MicrophoneLevelText.Describe(verdict, mutedInWindows);
            Status = _noiseRemoval
                ? level + " " + MicrophoneMeter.ChangeText(inputRms, outputRms)
                : level + " Switch noise removal on to see how much it removes.";
        }
        else
        {
            Status = "Test stopped.";
        }

        KeepRecording(session);

        Log.Info("Microphone test finished.");
        RaiseTestState();
    }

    private void KeepRecording(MicrophoneSession? session)
    {
        var recording = session?.Recording;
        if (recording is null || recording.Duration < TimeSpan.FromMilliseconds(500))
        {
            return;
        }

        _recording = recording;
        RecordingText = MicrophoneRecording.Describe(_selected?.Name, recording.Duration.TotalSeconds, recording.CleaningWasOn);
        RaiseRecordingState();
    }

    private void ClearRecording()
    {
        if (_recording is null)
        {
            return;
        }

        _recording = null;
        RecordingText = string.Empty;
        RaiseRecordingState();
    }

    private void PlayRecording(bool cleaned)
    {
        var recording = _recording;
        if (recording is null)
        {
            return;
        }

        var which = cleaned ? "After" : "Before";
        if (_playing == which)
        {
            StopPlayback();
            return;
        }

        StopPlayback();
        var samples = cleaned ? recording.CleanedSamples() : recording.OriginalSamples();
        var error = _player.Play(samples, recording.SampleRate);
        if (error is not null)
        {
            Status = error;
            return;
        }

        _playing = which;
        RaiseRecordingState();
    }

    private void StopPlayback()
    {
        _player.Stop();
        if (_playing is not null)
        {
            _playing = null;
            RaiseRecordingState();
        }
    }

    private void OnPlaybackFinished()
    {
        if (_playing is not null)
        {
            _playing = null;
            RaiseRecordingState();
        }
    }

    private void DeleteRecording()
    {
        StopPlayback();
        ClearRecording();
        Status = "The recording was deleted.";
    }

    private void RaiseRecordingState()
    {
        Raise(nameof(HasRecording));
        Raise(nameof(PlayBeforeText));
        Raise(nameof(PlayAfterText));
        CommandManager.InvalidateRequerySuggested();
    }

    private void OpenSoundSettings()
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:sound") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Log.Error("Could not open Windows sound settings", ex);
        }
    }

    private void UpdateEngineText()
    {
        var note = _session?.EngineNote ?? NoiseEngineSelector.ForMicrophone(_engine, AppContext.BaseDirectory).FallbackReason;
        EngineText = NoiseEngines.Describe(_engine, note);
        foreach (var chip in EngineChoices)
        {
            chip.IsActive = string.Equals(chip.Key as string, _engine, StringComparison.OrdinalIgnoreCase);
        }
    }

    private void RaiseTestState()
    {
        Raise(nameof(IsTesting));
        Raise(nameof(TestButtonText));
        Raise(nameof(CanChangeEngine));
        CommandManager.InvalidateRequerySuggested();
    }
}
