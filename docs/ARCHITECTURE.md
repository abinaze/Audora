# How Audora works

> **At a glance.** Audora listens to what Windows plays on the default output and copies it to the other devices you choose. Each copy has its own volume, sound, delay and optional voice cleaning. Everything runs on your PC.

## The idea

Windows cannot send one app's sound to two devices by itself. Audora:

1. **Listens** to everything playing on the default output (WASAPI loopback capture).
2. **Copies** it to every other device you switch on, each with its own volume, mute, balance, sound and delay.

The default device keeps playing directly, so Audora cannot change its sound. The others play from their own buffers, and Audora's per-device delay lines up devices that have different latency, such as Bluetooth and wired. **Full control** removes the limit with a virtual cable. See below.

## What happens to the sound on one device

| Step | What it does |
| --- | --- |
| Buffer | Holds a short stretch of the copied sound, so small hiccups do not reach the speaker |
| Voice cleaner (optional) | Removes noise from voices. Off by default |
| Equalizer and effects | Bass, treble, voice clarity, volume stabilizer, surround, stereo width and the 10-band equalizer |
| Gain, balance and limiter | The device volume (0 to 200%) times the master volume. A soft limiter catches peaks near full scale |
| Delay | The delay you set for that device |
| Output | A shared-mode WASAPI stream to the device. Windows mixes it with other sound and applies the device's own volume |

## Parts of the engine

| Area | Parts | Job |
| --- | --- | --- |
| Devices | `DeviceEnumerator`, `DefaultDeviceSwitcher`, `AudioRestore`, `VirtualCable` | List outputs and how they connect, change the default output, put it back, and find a virtual cable |
| Playback | `MirrorEngine`, `OutputChannel`, `MirrorPlanner`, `MirrorController` | Capture the source and feed each output. The planner is pure logic. The controller keeps your selection playing when devices come and go |
| Microphone | `MicrophoneSession`, `MicrophoneBridge`, `DefaultInputGuard`, `DefaultInputWatchdog` | Test a microphone, and send a cleaned microphone to other apps through a cable |
| Voice cleaning | `RnNoiseDenoiser`, `DeepFilterDenoiser`, `VoiceCleaner`, `NoiseEngineSelector`, `RecordingCleaner` | The two engines, the fade and mix, the safe fallback, and cleaning a recording offline |
| Health | `AudioScanner`, `ScanEvaluator`, `SoundCheckPlayer`, `SoundCheckGuard`, `UnmuteRepair`, `FidelityAnalysis` | The read-only scan, Sound Check, the one repair, and the Quality check |
| Settings | `SettingsStore` | Saves your choices in one file, written safely |
| Reporting | `AudoraDiagnostics` | Writes a failure that was ignored to the log once per place |

## The engine switch

Audora starts **off**. While it is off nothing runs: no capture, no outputs, no timers and no reaction to device changes. `MirrorController.StartEngine` turns it on and `StopEngine` turns it off. Each time it is turned on, Audora saves a restore point: the default output, its volume and its mute. **Restore Windows audio** puts those back. It finds the device by id first, then by name, and asks before it changes anything.

## Volume

The master slider is the Windows volume of the default output, in both directions. A copied device plays at its own slider times the master volume times its group volume. A muted master counts as zero. Below 100% the slider follows a curve that is gentler at the quiet end.

## Full control

With **Full control** on, the virtual cable's playback side (`CABLE Input`) becomes the Windows default output. Windows plays everything into the cable and Audora plays it on every real device itself, so all of them can have their own sound and voice cleaning. Turning it off gives the default back to the device you used before. Audora never installs a cable. The cable is separate, free software.

## The cleaned microphone for other apps

`MicrophoneBridge` takes your real microphone, cleans it, and plays the cleaned voice into the cable's playback side. Other apps record from the cable's microphone side (`CABLE Output`).

1. The microphone is captured as 32-bit sound.
2. `MicrophoneCleaner` cleans it with the Standard or Studio engine.
3. A 400 ms buffer smooths the delivery.
4. The sound is converted to the cable's sample rate and played into the cable.

If you choose **Make it my Windows default microphone**, `DefaultInputGuard` writes your old defaults to a small file first, then makes the cable's microphone the default for all three Windows roles. `GiveBack` restores only roles that still point at the cable. `AudoraGuard.exe` is a copy of the app that runs with `--guard` and restores the defaults within a second if Audora is closed by force or crashes. One cable cannot carry both Full control and the bridge, so Audora uses a second cable pair when there is one and otherwise waits and says so.

## Voice cleaning

Noise removal cleans voices. It is a voice tool, not noise cancelling like noise-cancelling headphones. See [Noise removal](NOISE.md).

| Engine | Made with | Delay | Notes |
| --- | --- | --- | --- |
| Standard | RNNoise through a native library that comes with the app | 20 ms | Light on the processor |
| Studio | DeepFilterNet3 through a native library and model that come with the installer | 40 ms | The cleanest. About 20% of one core per stream |

- Both work on 48 kHz sound. A device with another rate gets a conversion to 48 kHz and back, so switching it on or off rebuilds that output.
- `VoiceCleaner` fades in and out over 30 ms, mixes by Strength and passes the sound through if the cleaner fails.
- `NoiseEngineSelector` tries Studio, falls back to Standard once with a plain sentence, and never mixes the engines after Studio started.
- **During calls** uses a gate that reads the app in front every 2 seconds and needs two checks in a row to agree. It runs only while Audora is on.
- The Studio files are checked against pinned checksums when they are fetched for a build.

## Health: scan, Sound Check and repairs

The Health page works with Audora off and never changes a setting by itself. The details and the reasons are in [Health checks](DIAGNOSTICS.md).

- **Scan** reads the Windows audio services, outputs, microphones, driver status, sound format, the enhancements flag, Windows Mono audio and the mute state. `ScanEvaluator` holds plain rules that turn those facts into findings, so the rules can be tested without a sound card.
- **Sound Check** plays a quiet tone in shared mode, with a fade in and out, and reads the left and right peak at the device. `ChannelCheck` turns the levels into a verdict. `SoundCheckGuard` refuses to play when the Windows volume is high.
- **Repairs** work on one device, ask first, check the result and can be undone.
- **Quality check** (command line) plays quiet noise, records the original and the copy with loopback, and compares loudness, tone, gaps and timing.

## The app

The desktop app is WPF with the model-view-viewmodel pattern.

- `MainWindow` is the shell: a floating glass sidebar, a slim master panel, the pages (Devices, Groups, Sound, Microphone, Health, Settings) and a card shown while Audora is off.
- View models do the work. Slow work runs on one background chain, one item at a time, so the window never waits. A bridge that fails does not retry in a loop. It retries when a device changes or you act.
- The look comes from a small design system: colours, sizes, radii and text styles in `Themes`, with tests that keep them in step. See [Design](DESIGN.md).

## Where things are saved

| What | Where |
| --- | --- |
| Settings | `%LOCALAPPDATA%\Audora\settings.json`, replaced in one step so a crash cannot leave half a file. A file that cannot be read as settings is kept as `settings.json.bad`. A file that is only busy is tried again and never moved |
| Default microphone note | `%LOCALAPPDATA%\Audora\input-restore.json`, only while Audora holds the default microphone |
| Log | `%LOCALAPPDATA%\Audora\logs\audora.log`, rotated at 1 MB |
| Start with Windows | One entry in your own Windows startup list |

The installer asks a running Audora to quit through a named event before an upgrade, and uses a named mutex to see when it has stopped. The app allows one copy at a time.

## Folders

| Project | Purpose |
| --- | --- |
| `src/Audora.Core` | The engine, with no user interface |
| `src/Audora.App` | The desktop app (WPF) |
| `tests/Audora.Tests` | Unit tests, and checks that keep the design, installer and documents in step |
| `tools/Audora.Cli` | Command-line tool for testing the engine and the lab |
| `tools/Audora.IconGen` | Builds the app icon from the logo |
| `installer`, `scripts` | The Inno Setup script and the build and release scripts |
| `site` | The website |

## Known limits

- The default device itself cannot be delayed or cleaned without Full control. To line up a slow device, make it the default and delay the others.
- Bluetooth delay varies by device, so lining up is manual for now.
- The copy has no clock-drift correction. A device whose clock differs from the source can slowly fill or drain its buffer on very long sessions. The Quality check shows it.
- Some copy-protected audio cannot be captured.
- Surround sound (more than two channels) is not supported for voice cleaning.
- Audora assumes the default output gives it the sound before the Windows volume, so the master volume is applied once. That is what we measured on a Realtek output and a USB output. If another driver gives the sound after the volume, other devices play quieter than expected at a low master volume. Run `calibrate` on that output and send the RESULT line.
