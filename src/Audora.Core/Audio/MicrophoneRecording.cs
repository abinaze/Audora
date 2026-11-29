using System.Globalization;

namespace Audora.Core.Audio;

/// <summary>
/// The voice of one microphone test, kept in memory only: the mono sound as the microphone gave it, and the same
/// sound after cleaning. Nothing is written to disk or sent. It holds a fixed number of seconds at most and ignores
/// anything beyond that. Broken samples are turned into silence and the rest is held between -1 and 1.
/// </summary>
public sealed class MicrophoneRecording
{
    public const int DefaultMaxSeconds = 20;

    private readonly object _gate = new();
    private readonly float[] _original;
    private readonly float[] _cleaned;
    private int _originalCount;
    private int _cleanedCount;
    private bool _cleaningWasOn;

    public MicrophoneRecording(int sampleRate, int maxSeconds = DefaultMaxSeconds)
    {
        if (sampleRate <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sampleRate), "The sample rate must be above zero.");
        }

        if (maxSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxSeconds), "The length must be above zero.");
        }

        SampleRate = sampleRate;
        var capacity = checked(sampleRate * maxSeconds);
        _original = new float[capacity];
        _cleaned = new float[capacity];
    }

    public int SampleRate { get; }

    /// <summary>True until some sound has been added.</summary>
    public bool IsEmpty
    {
        get
        {
            lock (_gate)
            {
                return _originalCount == 0 && _cleanedCount == 0;
            }
        }
    }

    /// <summary>The length of the longer of the two sounds.</summary>
    public TimeSpan Duration
    {
        get
        {
            lock (_gate)
            {
                return TimeSpan.FromSeconds((double)Math.Max(_originalCount, _cleanedCount) / SampleRate);
            }
        }
    }

    /// <summary>True when noise removal was switched on at some point during the test.</summary>
    public bool CleaningWasOn
    {
        get
        {
            lock (_gate)
            {
                return _cleaningWasOn;
            }
        }
    }

    public void MarkCleaningOn()
    {
        lock (_gate)
        {
            _cleaningWasOn = true;
        }
    }

    /// <summary>Adds mono sound as the microphone gave it.</summary>
    public void AppendOriginal(float[] data, int offset, int count)
    {
        lock (_gate)
        {
            Append(_original, ref _originalCount, data, offset, count);
        }
    }

    /// <summary>Adds mono sound after cleaning.</summary>
    public void AppendCleaned(float[] data, int offset, int count)
    {
        lock (_gate)
        {
            Append(_cleaned, ref _cleanedCount, data, offset, count);
        }
    }

    /// <summary>A copy of the sound as the microphone gave it.</summary>
    public float[] OriginalSamples()
    {
        lock (_gate)
        {
            return _original.AsSpan(0, _originalCount).ToArray();
        }
    }

    /// <summary>A copy of the sound after cleaning.</summary>
    public float[] CleanedSamples()
    {
        lock (_gate)
        {
            return _cleaned.AsSpan(0, _cleanedCount).ToArray();
        }
    }

    /// <summary>One plain paragraph about a recording, for the Microphone page.</summary>
    public static string Describe(string? microphone, double seconds, bool cleaningWasOn)
    {
        var name = string.IsNullOrWhiteSpace(microphone) ? "your microphone" : microphone.Trim();
        var rounded = Math.Round(seconds, 1);
        var unit = rounded == 1.0 ? "second" : "seconds";
        var text = $"Last test on {name}: {rounded.ToString("0.#", CultureInfo.InvariantCulture)} {unit}.";
        if (!cleaningWasOn)
        {
            text += " Noise removal was off, so both versions sound the same.";
        }

        return text + " It is kept in memory only and is deleted when you press Delete, start another test or close Audora.";
    }

    private static void Append(float[] target, ref int used, float[]? data, int offset, int count)
    {
        if (data is null || offset < 0 || offset >= data.Length || count <= 0)
        {
            return;
        }

        var room = target.Length - used;
        var take = Math.Min(Math.Min(count, data.Length - offset), room);
        for (var i = 0; i < take; i++)
        {
            var value = data[offset + i];
            target[used + i] = float.IsFinite(value) ? Math.Clamp(value, -1f, 1f) : 0f;
        }

        used += Math.Max(take, 0);
    }
}
