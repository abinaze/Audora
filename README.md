<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="assets/brand/logo-dark.svg">
    <img alt="Audora" src="assets/brand/logo-light.svg" width="280">
  </picture>
</p>

<p align="center">
  <b>Play your Windows audio on many speakers and headphones at once.</b><br>
  Free for personal use. Private by design.
</p>

<p align="center">
  <a href="https://github.com/abinaze/Audora/actions/workflows/build.yml"><img alt="Build" src="https://github.com/abinaze/Audora/actions/workflows/build.yml/badge.svg"></a>
  <img alt="License: PolyForm Noncommercial" src="https://img.shields.io/badge/license-PolyForm%20Noncommercial-blue">
  <img alt="Platform: Windows 10 and 11" src="https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-0078D6">
  <img alt="Status: early development" src="https://img.shields.io/badge/status-early%20development-orange">
</p>

---

## What is Audora?

Windows normally plays sound on one device at a time. Audora lets you choose several
(Bluetooth headphones, USB speakers, wired headphones, HDMI screens) and plays the same
audio on all of them together. Each device gets its own volume, so turning one down
never changes the others.

## Status

**Early development.** The app already works on real hardware.
The installer, the portable download and the website are ready. The first release waits until the app, the website and these documents have been tested on more PCs.

## What works today

- One window with a card for every connected audio device
- Play on as many devices as you like, switch them on and off at any time
- Master volume that follows the Windows volume bar and also controls your other devices
- Per device: volume up to 200%, mute, left/right balance and delay
- Sound page: 10-band equalizer, presets, bass, treble and stereo width, for all devices
  together or for each device on its own, with an Original setting that changes nothing
- Keeps playing when a device disconnects, and brings it back when it returns
- Dark and light themes
- Remembers your devices, volumes, equalizer and theme between runs
- Groups: save the devices you play on together, play them in one click and control the group on its own
- Your own equalizer presets, saved by name
- Sound profiles for Music, Movies, Communication and Gaming, plus Smart, which picks one for the app you are using. Includes voice clarity, a volume stabilizer and a 3D surround effect
- Connect and disconnect your paired Bluetooth headphones and speakers from inside Audora
- A tray icon with quick controls (volume, mute, sound profile, groups), runs in the background, optional start with Windows
- A Health page that scans your Windows audio (services, outputs, microphones, drivers). It only reads and changes nothing. Sound Check plays quiet test tones so you can hear each side and a sweep
- Fix buttons on the Health page can unmute a muted device or open the Mono audio setting. They always ask first and can be undone
- An on/off switch for Audora itself: while off it does nothing to your audio. A Restore Windows audio button puts the default output, volume and mute back. See [docs/SAFETY.md](docs/SAFETY.md)
- Noise removal for voices, per device, off by default and only while a call app is in front, plus a Microphone page to try it on a microphone. It is not headphone noise cancelling and it is not for music. See [docs/NOISE.md](docs/NOISE.md)
- Two voice cleaners, Standard and Studio, for each device and microphone, with Off, During calls or Always for what you hear
- A cleaned microphone for other apps (Early): your voice is cleaned and sent into a free virtual cable (VB-CABLE, installed separately). Audora can make it your Windows default microphone while it runs, and always puts your own microphone back, even after a crash
- A glass look in dark and light, with large titles, round switches and sliders, and a small i button for detail
- A safer installer: it asks a running Audora to quit the normal way before an upgrade, and uninstall keeps your settings unless you agree
- Optional **Full control** mode (with a free virtual audio cable) so the equalizer and
  delay also work on the device that Windows uses by default

## Download

Installer and portable versions for Windows 10 and 11 (64-bit) are published on the
[Releases page](https://github.com/abinaze/Audora/releases/latest) once the first release is out.
Until then you can run Audora from source (below). Install steps are in [docs/INSTALL.md](docs/INSTALL.md).

## Try it

You need Windows 10 or 11, [Git](https://git-scm.com/) and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
git clone https://github.com/abinaze/Audora.git
cd Audora
dotnet run --project src/Audora.App
```

Start some music, then turn on the devices you want to play on. A command-line tool for
developers is in `tools/Audora.Cli`. Having trouble? See [Troubleshooting](docs/TROUBLESHOOTING.md).

## How it works

Windows cannot send one app's sound to two devices by itself. Audora listens to what your
default device is playing and copies it to the other devices you pick. The default device
plays directly, so the others can be a little behind (Bluetooth most of all). Audora's
per-device delay lines them up. More detail in [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Privacy

No account, no telemetry, no cloud, no ads. Audio is never saved to disk or sent anywhere.
The app never uses the internet. The website only asks GitHub for the latest version. Read the short [privacy note](PRIVACY.md).

## Contributing

Bug reports, testing on your own devices, documentation fixes and code are all welcome.
Start with [CONTRIBUTING.md](CONTRIBUTING.md).

## License

Free for personal and other noncommercial use under the [PolyForm Noncommercial License 1.0.0](LICENSE). Selling Audora, or using it in a paid product or service, needs permission from the author. Built with [NAudio](https://github.com/naudio/NAudio).
