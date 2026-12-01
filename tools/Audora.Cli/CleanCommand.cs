using System.Diagnostics;
using System.Globalization;
using Audora.Core.Cleanup;

namespace Audora.Cli;

// clean: removes noise from the sound of an audio file or a video, offline. It reads the first audio track and writes a
// new WAV file next to it. It never replaces a file. Nothing is sent anywhere.
internal static class CleanCommand
{
    public static int Run(string[] args)
    {
        var files = args.Where(a => !a.StartsWith("--", StringComparison.Ordinal)).ToArray();
        if (files.Length == 0)
        {
            Console.WriteLine("Usage: Audora.Cli clean <audio or video file> [output.wav] [--engine=studio|standard] [--strength=0-100]");
            Console.WriteLine("Studio needs deepfilter.dll and DeepFilterNet3_onnx.tar.gz: set AUDORA_DFN_DIR to the folder that holds them.");
            return 1;
        }

        var input = Path.GetFullPath(files[0]);
        if (!File.Exists(input))
        {
            Console.WriteLine($"File not found: {input}");
            return 1;
        }

        var output = files.Length > 1
            ? Path.GetFullPath(files[1])
            : Path.Combine(Path.GetDirectoryName(input) ?? ".", Path.GetFileNameWithoutExtension(input) + "-clean.wav");
        if (File.Exists(output))
        {
            Console.WriteLine($"The output file already exists, so nothing was done: {output}");
            return 1;
        }

        var strength = 100f;
        var strengthText = Option(args, "--strength");
        if (strengthText is not null && !float.TryParse(strengthText, NumberStyles.Float, CultureInfo.InvariantCulture, out strength))
        {
            Console.WriteLine("--strength needs a number from 0 to 100.");
            return 1;
        }

        strength = Math.Clamp(strength, 0f, 100f);
        var (factory, name) = Engine(Option(args, "--engine") ?? "studio");
        Console.WriteLine($"Cleaning with {name}, strength {strength:0}%.");
        Console.WriteLine($"Reading:  {input}");
        Console.WriteLine($"Writing:  {output}");

        var clock = Stopwatch.StartNew();
        try
        {
            var result = RecordingCleaner.CleanFile(input, output, factory, strength / 100f, new ConsoleProgress());
            clock.Stop();
            Console.WriteLine();
            if (result.CleaningFailed)
            {
                Console.WriteLine($"The cleaning stopped part way ({result.Message}), so do not use this file.");
                return 1;
            }

            var speed = clock.Elapsed.TotalSeconds > 0 ? result.Seconds / clock.Elapsed.TotalSeconds : 0;
            Console.WriteLine($"Done: {result.Seconds:0.#} seconds of sound in {clock.Elapsed.TotalSeconds:0.#} seconds ({speed:0.#} times faster than real time).");
            Console.WriteLine($"Saved: {output}");
            return 0;
        }
        catch (NotSupportedException ex)
        {
            Console.WriteLine();
            Console.WriteLine(ex.Message);
            return 1;
        }
        catch (Exception ex)
        {
            Console.WriteLine();
            Console.WriteLine($"Could not clean the file: {ex.Message}");
            return 1;
        }
    }

    private static string? Option(string[] args, string name)
    {
        var prefix = name + "=";
        return args.FirstOrDefault(a => a.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))?[prefix.Length..];
    }

    private static (Func<IFrameDenoiser> Factory, string Name) Engine(string requested)
    {
        if (!string.Equals(requested, "standard", StringComparison.OrdinalIgnoreCase))
        {
            var directory = Environment.GetEnvironmentVariable("AUDORA_DFN_DIR");
            var files = StudioFiles.Locate(string.IsNullOrWhiteSpace(directory) ? StudioFiles.FolderIn(AppContext.BaseDirectory) : directory);
            if (files.HasValue)
            {
                var library = files.Value.Library;
                var model = files.Value.Model;
                return (() => DeepFilterDenoiser.Create(library, model), "Studio (DeepFilterNet3)");
            }

            Console.WriteLine("The Studio files were not found (set AUDORA_DFN_DIR), so Standard (RNNoise) is used.");
        }

        return (() => new RnNoiseDenoiser(), "Standard (RNNoise)");
    }

    private sealed class ConsoleProgress : IProgress<double>
    {
        private int _last = -1;

        public void Report(double value)
        {
            var percent = (int)Math.Round(Math.Clamp(value, 0.0, 1.0) * 100);
            if (percent != _last)
            {
                _last = percent;
                Console.Write($"\rCleaning... {percent}%   ");
            }
        }
    }
}
