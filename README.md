<p align="center">
  <img src="assets/brand/banner.svg" alt="Audora: one sound on every speaker and headphone" width="100%">
</p>

<p align="center">
  <a href="https://github.com/abinaze/Audora/actions/workflows/build.yml"><img alt="Build" src="https://github.com/abinaze/Audora/actions/workflows/build.yml/badge.svg"></a>
  <img alt="Windows 10 and 11" src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6">
  <img alt="License: PolyForm Noncommercial" src="https://img.shields.io/badge/license-PolyForm%20Noncommercial-blue">
  <img alt="Status: early development" src="https://img.shields.io/badge/status-early%20development-orange">
</p>

<p align="center">
  <a href="https://github.com/abinaze/Audora/releases/latest"><b>Download</b></a> ·
  <a href="https://abinaze.github.io/Audora">Website</a> ·
  <a href="docs/INSTALL.md">Install guide</a> ·
  <a href="docs/TROUBLESHOOTING.md">Help</a> ·
  <a href="CHANGELOG.md">Changes</a>
</p>

<table align="center">
  <tr>
    <td width="50%"><img src="assets/screenshots/devices.png" alt="The Audora window in the dark look, with a card for each device"><br><sub align="center"><b>Dark</b></sub></td>
    <td width="50%"><img src="assets/screenshots/devices-light.png" alt="The Audora window in the light look, with a card for each device"><br><sub align="center"><b>Light</b></sub></td>
  </tr>
</table>

## Why Audora

Windows plays sound on one device at a time. Audora plays it on many.

- **Many devices at once.** Bluetooth, USB, wired and HDMI, together.
- **Each with its own sound.** Volume up to 200%, balance, delay and an equalizer for every device.
- **Safe and private.** It starts off, changes Windows only when you ask, and never uses the internet.

## What it does

Ready works well in our tests. Early works, but needs more testing on other PCs.

| Feature | What you get | Status |
| --- | --- | --- |
| Many devices at once | One card per device. Switch each on or off at any time. | Ready |
| Own volume and sound | Volume, mute, balance, delay and a ten-band equalizer per device. | Ready |
| Groups and profiles | Save a set of devices or a sound and use it in one click. | Ready |
| Health check | Scan Windows audio, spot a headset stuck in call mode, and play quiet test tones. Read-only, with undoable fixes. | Ready |
| Voice cleaner | Removes steady noise from voices. Standard or Studio. Off by default. | Ready |
| Cleaned microphone | Sends your cleaned voice to calls and recorders through a free virtual cable. | Early |
| Full control | Shapes the Windows default device too. Needs a free virtual cable. | Ready |
| Tray and startup | Runs quietly in the tray. Optional start with Windows. | Ready |

## Screenshots

Audora has a dark blue glass look and a light look. You switch in Settings. Both have the same layout and the same short words.

### Dark

<table>
  <tr>
    <td width="50%"><img src="assets/screenshots/sound.png" alt="The Sound page in the dark look"><br><sub><b>Sound.</b> Profiles, effects and a ten-band equalizer that names every pitch range.</sub></td>
    <td width="50%"><img src="assets/screenshots/microphone.png" alt="The Microphone page in the dark look"><br><sub><b>Microphone.</b> Pick a microphone, switch Studio or Standard and test it on the same page, then send it to other apps.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="assets/screenshots/health.png" alt="The Health page in the dark look"><br><sub><b>Health.</b> Scan Windows audio. Nothing changes without your approval.</sub></td>
    <td width="50%"><img src="assets/screenshots/groups.png" alt="The Groups page in the dark look"><br><sub><b>Groups.</b> Play a saved set of devices in one click.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="assets/screenshots/settings.png" alt="The Settings page in the dark look"><br><sub><b>Settings.</b> The tray, startup and Full control.</sub></td>
    <td width="50%" valign="top"><br><b>Short words.</b><br>One short line on each page. Detail sits behind the small <b>i</b> button.<br><br><b>Calm controls.</b><br>The parts most people leave alone, such as Bluetooth and the advanced equalizer, sit in dropdowns.</td>
  </tr>
</table>

### Light

<table>
  <tr>
    <td width="50%"><img src="assets/screenshots/sound-light.png" alt="The Sound page in the light look"><br><sub><b>Sound.</b> The same controls on a pale glass backdrop.</sub></td>
    <td width="50%"><img src="assets/screenshots/health-light.png" alt="The Health page in the light look"><br><sub><b>Health.</b> Readable in daylight.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="assets/screenshots/groups-light.png" alt="The Groups page in the light look"><br><sub><b>Groups.</b> A saved group playing on three devices.</sub></td>
    <td width="50%"><img src="assets/screenshots/settings-light.png" alt="The Settings page in the light look"><br><sub><b>Settings.</b> Switch between the two looks here.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="assets/screenshots/microphone-light.png" alt="The Microphone page in the light look"><br><sub><b>Microphone.</b> Test the cleaned voice and compare the two engines.</sub></td>
    <td width="50%" valign="top"><br><b>The website too.</b><br>It follows your system setting and has a sun or moon button to choose.</td>
  </tr>
</table>

## Get Audora

You need Windows 10 (1809 or newer) or Windows 11, 64-bit. Nothing else to install.

1. Open the [Releases page](https://github.com/abinaze/Audora/releases/latest) once the first release is out.
2. Download `Audora-Setup.exe` (installer) or `Audora-Portable.zip` (unzip and run).
3. If Windows says "unknown publisher", choose **More info**, then **Run anyway**. The installer is not signed yet.

Until then, you can run it from source (see [Build from source](#build-from-source)). Steps and checksums are in the [install guide](docs/INSTALL.md).

## Quick start

1. Start some music in any app.
2. Open Audora and turn **Audora on**.
3. Switch on the devices you want to play on.
4. Set the volume for each one. Use **Sound** to shape it.

## Safe by design

- **Off by default.** Audora does nothing to your audio until you turn it on.
- **Only when you ask.** Volume, mute and the default device change only when you press something.
- **One button back.** **Restore Windows audio** puts your default device, volume and mute back.
- **Private.** No account, no tracking, no cloud. Audio is never saved or sent. The app never uses the internet; the website only asks GitHub for the latest version.

Read exactly what Audora can change in the [safety guide](docs/SAFETY.md) and the [privacy note](PRIVACY.md).

## The voice cleaner

Standard (RNNoise) is light and adds 20 ms. Studio (DeepFilterNet3) is the cleanest in our lab tests and adds 40 ms. Both are for voices, not music. This is **not** noise cancelling for headphones; a PC cannot do that. Details and numbers are in the [noise guide](docs/NOISE.md).

## Good to know

| Limit | Why |
| --- | --- |
| The Windows default device plays directly. | Turn on **Full control** (with a free virtual cable) to shape it. |
| Bluetooth devices can sound a little late. | Use the per-device delay to line them up. |
| Some protected audio cannot be copied. | Windows blocks it. |
| Voice cleaning works on stereo at most. | More channels are not supported. |

## Documentation

| Guide | What is in it |
| --- | --- |
| [Install](docs/INSTALL.md) | Installer, portable zip and checking your download |
| [Safety](docs/SAFETY.md) | What Audora changes in Windows, and how to undo it |
| [Noise](docs/NOISE.md) | The voice cleaners and the cleaned microphone |
| [Health checks](docs/DIAGNOSTICS.md) | The scan, Sound Check, fixes and the Quality check |
| [Troubleshooting](docs/TROUBLESHOOTING.md) | When something sounds wrong |
| [Architecture](docs/ARCHITECTURE.md) | How it is built |
| [Design](docs/DESIGN.md) | Colours, type, shapes and how we write |
| [Lab](docs/LAB.md) and [Clean a recording](docs/CLEAN-RECORDING.md) | Measuring noise removal, and cleaning a recording |
| [Roadmap](docs/ROADMAP.md) | What is done and what is next |
| [Releasing](docs/RELEASING.md) and [Going public](docs/LAUNCH-CHECKLIST.md) | For maintainers |
| [Privacy](PRIVACY.md), [Security](SECURITY.md), [Support](SUPPORT.md) | Policies and how to get help |

## Build from source

You need Windows 10 or 11, [Git](https://git-scm.com/) and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
git clone https://github.com/abinaze/Audora.git
cd Audora
dotnet run --project src/Audora.App
```

Run the checks with `bash scripts/validate.sh`. A command-line tool for developers is in `tools/Audora.Cli`.

## Contributing

Bug reports, testing on your own devices, documentation fixes and code are all welcome. Start with [CONTRIBUTING.md](CONTRIBUTING.md).

## License

Free for personal and other noncommercial use under the [PolyForm Noncommercial License 1.0.0](LICENSE). Selling Audora, or using it in a paid product or service, needs permission from the author. Built with [NAudio](https://github.com/naudio/NAudio), RNNoise and DeepFilterNet. See the [third-party notices](THIRD-PARTY-NOTICES.md).
