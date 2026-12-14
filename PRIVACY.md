# Privacy

> **At a glance.** Audora collects nothing, saves no audio and never uses the internet. Everything stays on your computer.

## The short version

- No accounts, no telemetry, no analytics, no ads.
- Audio is handled in memory only, to play it on your other devices. It is never recorded to disk or sent anywhere.
- The app does not use the internet.
- A small log file stays on your computer. It holds device names and error messages to help fix problems. You can delete it at any time.

If this ever changes, this page changes first.

## What Audora reads, and why

| Feature | What it reads | Where it goes |
| --- | --- | --- |
| Playing on many devices | The sound of your default output, in memory | Your other devices only |
| Device list | The names and state of your sound devices | Stays on your computer |
| Bluetooth | The paired Bluetooth audio devices, from Windows | Stays on your computer |
| Smart profile | The name and window title of the app in front, and whether a fullscreen game runs | Stays on your computer, not stored |
| Voice cleaner "During calls" | The name and window title of the app in front, as Smart does | Stays on your computer, not stored |
| Health scan | Audio services, outputs, microphones, driver status and sound format. Read-only | Stays on your computer |
| Sound Check | Nothing is recorded. Tones are made on your computer. Your answers stay on screen | Not saved |

## The microphone

- **Test.** The Microphone page listens only while you press **Test**, for up to 15 seconds. It shows how loud the sound is. It keeps your voice from the last test in memory, before and after cleaning, so you can play it back. It is deleted when you press **Delete**, start another test or close Audora. It is never written to disk or sent.
- **Cleaned microphone for other apps.** If you turn it on, Audora listens to the microphone you chose for as long as Audora and the switch are on, not only during a test. It cleans your voice in memory and plays it into a virtual cable that you install yourself, so other apps can use the cable's microphone. Nothing is recorded or sent. Windows shows its microphone-in-use indicator. The switch is off until you turn it on.
- **Default microphone.** If **Make it my Windows default microphone** is on, Audora makes the cable's microphone your Windows default while this runs, and puts your own back when it stops, when Audora closes, or at the next start after a forced close. While it holds the default, a small helper named `AudoraGuard.exe` runs and puts your microphone back within a second if Audora crashes.

## Files and settings

- **Settings and log:** `%LOCALAPPDATA%\Audora`. Delete the folder, or answer **Yes** when uninstalling, to remove them.
- **Start with Windows:** one entry in the startup list of your own account (a registry value under `HKEY_CURRENT_USER`). Turning it off removes it.
- **Lab commands:** the command-line tool writes a file only when you run `lab record`, and only the file you name. It holds what your microphone heard. Delete it when you are done. See [Lab](docs/LAB.md).

## The website

The website at abinaze.github.io/Audora has no cookies and no analytics. Its download buttons ask GitHub for the newest version and the file sizes. That request goes to GitHub, not to us. The buttons work without it.

In Settings, the Get the latest version button opens that website in your browser. You press it; Audora itself sends nothing.

## Other software

The virtual cable (VB-CABLE) is separate software from VB-Audio, with its own license. Audora never installs it.
