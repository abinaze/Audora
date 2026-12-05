using System.Collections.ObjectModel;
using Audora.App.Infrastructure;
using Audora.Core.Cleanup;

namespace Audora.App.ViewModels;

/// <summary>The three ways to clean what a device plays, and the choice of Standard or Studio for that device.</summary>
public sealed partial class DeviceViewModel
{
    private string _noiseEngine = NoiseEngines.Standard;
    private RelayCommand? _chooseNoiseMode;
    private RelayCommand? _chooseNoiseEngine;

    public ObservableCollection<ChoiceChip> NoiseModeChoices { get; } = new()
    {
        new ChoiceChip(NoiseMode.Off, NoiseModes.Label(NoiseMode.Off), NoiseModes.Hint(NoiseMode.Off)) { IsActive = true },
        new ChoiceChip(NoiseMode.DuringCalls, NoiseModes.Label(NoiseMode.DuringCalls), NoiseModes.Hint(NoiseMode.DuringCalls)),
        new ChoiceChip(NoiseMode.Always, NoiseModes.Label(NoiseMode.Always), NoiseModes.Hint(NoiseMode.Always)),
    };

    public ObservableCollection<ChoiceChip> NoiseEngineChoices { get; } = new()
    {
        new ChoiceChip(NoiseEngines.Standard, "Standard", NoiseModes.EngineHint(NoiseEngines.Standard)) { IsActive = true },
        new ChoiceChip(NoiseEngines.Studio, "Studio", NoiseModes.EngineHint(NoiseEngines.Studio)),
    };

    public RelayCommand ChooseNoiseModeCommand => _chooseNoiseMode ??= new RelayCommand(
        parameter =>
        {
            if (parameter is NoiseMode mode)
            {
                SetNoiseMode(mode);
            }
        },
        _ => CanUseNoiseRemoval);

    public RelayCommand ChooseNoiseEngineCommand => _chooseNoiseEngine ??= new RelayCommand(
        parameter =>
        {
            if (parameter is string engine)
            {
                SetNoiseEngine(engine);
            }
        },
        _ => CanUseNoiseRemoval);

    /// <summary>When noise removal cleans the sound of this device.</summary>
    public NoiseMode NoiseMode => NoiseModes.From(_noiseRemoval, _noiseOnlyInCalls);

    /// <summary>"Standard" or "Studio".</summary>
    public string NoiseEngine => _noiseEngine;

    public string NoiseModeHint => NoiseModes.Hint(NoiseMode);

    public string NoiseEngineHint => NoiseModes.EngineHint(_noiseEngine);

    /// <summary>The engine and strength rows matter only while noise removal is on.</summary>
    public bool NoiseOptionsVisible => _noiseRemoval && !_isDefault;

    public string NoiseSummary => NoiseUnavailableReason
        ?? (_isDefault
            ? "This is the Windows default device. It plays directly, so Audora cannot clean its sound. Full control mode can."
            : "Cleans voices and steady noise in the sound this device plays. Choose when it works.");

    private void SetNoiseMode(NoiseMode mode)
    {
        if (_isDefault)
        {
            return;
        }

        var removal = NoiseModes.IsOn(mode);
        var onlyInCalls = NoiseModes.OnlyInCalls(mode, _noiseOnlyInCalls);
        if (removal == _noiseRemoval && onlyInCalls == _noiseOnlyInCalls)
        {
            return;
        }

        _applying = true;
        try
        {
            Set(ref _noiseRemoval, removal, nameof(NoiseRemoval));
            Set(ref _noiseOnlyInCalls, onlyInCalls, nameof(NoiseOnlyInCalls));
        }
        finally
        {
            _applying = false;
        }

        RaiseNoiseChoices();
        Log.Info($"Noise removal on {Name} is now set to {NoiseModes.Label(mode)}.");
        PushNoise();
    }

    private void SetNoiseEngine(string engine)
    {
        var wanted = NoiseModes.EngineForOutput(engine);
        if (_isDefault || wanted == _noiseEngine)
        {
            return;
        }

        _noiseEngine = wanted;
        RaiseNoiseChoices();
        Log.Info($"Noise removal on {Name} will use the {wanted} engine.");
        PushNoiseEngine();
    }

    /// <summary>Shows and applies the engine that was saved on disk. Standard needs no call, because it is the plain default.</summary>
    private void RestoreNoiseEngine(string? engine)
    {
        if (engine is not null)
        {
            _noiseEngine = NoiseModes.EngineForOutput(engine);
        }

        RaiseNoiseChoices();
        if (_noiseEngine != NoiseEngines.Standard)
        {
            PushNoiseEngine();
        }
    }

    private void RaiseNoiseChoices()
    {
        var mode = NoiseMode;
        foreach (var chip in NoiseModeChoices)
        {
            chip.IsActive = Equals(chip.Key, mode);
        }

        foreach (var chip in NoiseEngineChoices)
        {
            chip.IsActive = Equals(chip.Key, _noiseEngine);
        }

        Raise(nameof(NoiseMode));
        Raise(nameof(NoiseModeHint));
        Raise(nameof(NoiseOptionsVisible));
        Raise(nameof(NoiseEngine));
        Raise(nameof(NoiseEngineHint));
        Raise(nameof(NoiseStateText));
    }

    // The engine is set before the noise itself, because the output is built with it.
    private void PushNoiseEngine()
    {
        var id = Id;
        var engine = _noiseEngine;
        SerialWorker.Run(() => _controller.SetNoiseEngine(id, engine));
    }
}
