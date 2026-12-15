# Lab: testing noise removal with numbers

> **At a glance.** The lab is a set of command-line tools that compare noise removal engines with numbers. They are for testing. The app does not use them, and nothing is sent anywhere.

## Commands

Run them from the project folder with `dotnet run --project tools/Audora.Cli -- lab <command>`.

| Command | What it does |
| --- | --- |
| `record <seconds> <file.wav> "<microphone>"` | Saves a clip of 1 to 60 seconds from a microphone |
| `bench <voice.wav> <noise.wav>` | Mixes your noise into your voice at three levels and runs each engine |
| `bench-set <clean folder> <noisy folder> [clips]` | Scores the engines on a public dataset, up to 60 clips |
| `subset <clean> <noisy> <target> [clips]` | Copies a spread of matching clips into a small folder |
| `compare-set <clean> <noisy> <cleaned noisy> [cleaned clean]` | Scores sound that another program already cleaned, in the same way as `bench-set` |
| `exports <library.dll>` | Lists the function names a native library offers, without loading or running it |

For each engine, `bench` prints the clarity before and after, how much the voice alone changed, how much quieter the noise alone became, and the delay.

Other command-line tools that are not part of the lab: `scan` and `fidelity` are explained in [Health checks](DIAGNOSTICS.md), and `clean` in [Cleaning a recording](CLEAN-RECORDING.md).

## Test with your own voice

1. Record your voice in a quiet room: `lab record 15 lab-voice.wav "microphone name"`.
2. Record the noise you want to remove, without talking: `lab record 15 lab-noise.wav "microphone name"`.
3. Compare: `lab bench lab-voice.wav lab-noise.wav`.

The files hold what your microphone heard. Audora does not send them anywhere, and Git ignores `*.wav` files. Delete them when you are done. Your own recordings are a rough check only.

## Test with a public dataset

For a fair test, use clean speech and the same speech with noise added. We use the Voice Bank + DEMAND test set from the University of Edinburgh (48 kHz, Creative Commons Attribution 4.0): Valentini-Botinhao, C. (2017), "Noisy speech database for training speech enhancement algorithms and TTS models", DOI 10.7488/ds/2117.

1. Download the clean test set and the noisy test set from that page. Unpack each into its own folder, outside the repository.
2. Run `lab bench-set <clean folder> <noisy folder> 60`.

It pairs clips by file name and prints the average clarity before and after cleaning, how well the engine keeps clean speech, the delay and the speed.

## Compare another engine

Use `subset` to make a small folder, so a slower tool runs on just those clips. Then score its output with `compare-set`. This example uses the DeepFilterNet command-line tool. Check its licence and download it only from the official release page.

    dotnet run --project tools/Audora.Cli -- lab subset <clean folder> <noisy folder> <subset folder> 60
    dotnet run --project tools/Audora.Cli -- lab bench-set <subset folder>/clean <subset folder>/noisy
    deep-filter -D -o enhanced-noisy <subset folder>/noisy/*.wav
    deep-filter -D -o enhanced-clean <subset folder>/clean/*.wav
    dotnet run --project tools/Audora.Cli -- lab compare-set <subset folder>/clean <subset folder>/noisy enhanced-noisy enhanced-clean

Both commands print the same kind of numbers, so the engines sit side by side.

To run the DeepFilterNet3 library in the benchmark, put `deepfilter.dll` and `DeepFilterNet3_onnx.tar.gz` in one folder, set `AUDORA_DFN_DIR` to it, and run `lab bench` or `lab bench-set`. A DeepFilterNet3 row then appears next to the RNNoise rows.

## Results so far

Voice Bank + DEMAND test set, 60 clips spread across the set, 145 seconds in all, measured on one PC. **Clarity gain** is the change in SI-SDR against the clean recording (higher is better). **Clean speech kept** is the SI-SDR of the engine's output on the clean clips (higher is better).

| Engine | Clarity gain | Clean speech kept |
| --- | --- | --- |
| RNNoise, strength 100% | +4.6 dB | 15.9 dB |
| RNNoise, strength 85% | +5.2 dB | 17.3 dB |
| RNNoise, strength 70% | +4.9 dB | 19.1 dB |
| RNNoise, strength 55% | +4.1 dB | 21.2 dB |
| RNNoise, strength 40% | +3.1 dB | 24.0 dB |
| DeepFilterNet command-line tool 0.5.4, default model, offline | +10.2 dB | 39.4 dB |
| DeepFilterNet3 library, strength 100% | +10.6 dB | 37.4 dB |
| DeepFilterNet3 library, strength 85% | +9.3 dB | 38.8 dB |

Speed and delay, measured through Audora's own cleaner on one core:

| Engine | Delay | Speed | Processor use |
| --- | --- | --- | --- |
| RNNoise (Standard) | 20 ms | 45 to 70 times faster than real time | Very light |
| DeepFilterNet3 (Studio) | 40 ms | 4 to 5 times faster than real time | About 20 to 25% of one core per sound stream |

Studio is fine for one microphone and heavy for several playback devices. At 85% the cleaned and the original sound line up, and the delay stays at 40 ms.

### What these numbers do not show

- There are only 60 clips.
- SI-SDR is one measure. It is not a listening test.
- Either model may have seen similar speech or noise in training, so the margin on other noises may be smaller.
- The DeepFilterNet command-line tool ran on files.
- The speed numbers come from one PC, not from a call with other programs running.
- These results were measured before the RNNoise.NET 0.1.9 update. Measuring them again is planned. See the [roadmap](ROADMAP.md).
