# Roadmap

> **At a glance.** What Audora does today, what is next, what may come later and what we decided not to build. Ideas come from similar apps (Nahimic, EarTrumpet, FxSound, Voicemeeter, Sonos groups) and from the Windows 11 Shared Audio feature.

## Done

| Area | What exists |
| --- | --- |
| Playback | Any number of devices at once, of any mix (Bluetooth, USB, wired, HDMI). Master volume tied to the Windows volume. Per-device volume up to 200%, mute, balance and delay. Groups of devices with their own volume and mute. Optional Full control with a virtual cable |
| Sound | Profiles (Music, Movie, Communication, Gaming and Smart, which picks one for the app in front). Bass, treble, voice clarity, volume stabilizer, 3D surround, stereo width and a 10-band equalizer that names each pitch range. Your own presets, per device or for all |
| Voice | Noise removal for what you hear, off by default and set per device: Off, During calls or Always. Two engines: Standard (RNNoise) and Studio (DeepFilterNet3). A Microphone page with a test and playback before and after. A cleaned microphone for other apps through a virtual cable, with a Windows default microphone takeover that is always given back |
| Bluetooth | Connect and disconnect paired devices from inside Audora |
| Health | A read-only scan, Sound Check tones with the levels Windows measured, Fix buttons that ask first and can be undone, and a command-line Quality check |
| Safety | An on/off switch for Audora, Restore Windows audio, a guard program for the default microphone, and a safe Start with Windows |
| App | A dark-blue glass look in the style of iPadOS, short text with a small i button for detail, dropdowns for the parts most people leave alone, and tests that keep colours, text and focus tidy |
| Release | An installer that asks Audora to quit before an upgrade, a portable zip, a website in the same look, and a Get the latest version button. The first release is pending |

## Next

| Work | Why |
| --- | --- |
| Find out why some devices sound worse through Audora | Reported on one device. The Quality check already cleared one Bluetooth headphone, so the next step is the device that has the problem |
| Retake the screenshots and add installer pictures | The current ones show an old state |
| Branded installer pictures and a dark installer on Inno Setup 6.6 | The installer should feel as polished as the app |
| Motion and an animated logo | Small, careful animation, and it respects reduced motion |
| Settings migration check and tests for the view models | Old settings files must always load |
| Measure the delay of the cleaned microphone, and keep its clock in step on very long calls | Today it is an estimate |
| Measure RNNoise.NET 0.1.9 again, and consider a default strength of 85% | The lab numbers predate the update |
| Release candidate test on a new Windows account, then the first public release | See the [release guide](RELEASING.md) and the [going public checklist](LAUNCH-CHECKLIST.md) |
| More health checks: a microphone check, scan history, a report export, apps using each device, recent Windows audio errors | Each repair asks first, checks the result and can be undone |
| A volume check for other drivers | If a device's loopback follows the Windows volume, detect it per device. The `calibrate` command already measures it |
| A code-signed installer and a winget package | Removes the SmartScreen warning over time |

## Later, if there is demand

- Per-app volume, like EarTrumpet.
- Clean a recording as a page in the app, with the cleaned sound put back into a video.
- Echo cancellation for calls on laptop speakers.
- A hearing profile for each ear, as a comfort setting and not a medical test.
- Real window blur on Windows 11.
- Choose which app each profile belongs to in Smart mode.
- A read-only look at what a headphone's own noise cancelling offers over Bluetooth, so Audora can switch it only where the maker documents it. Windows has no switch for it.
- Reverb. The engine is ready and the controls are hidden for now.
- Move to NAudio 2.4. It makes the buffer size read-only, so the engine needs a small change and a listening test.

## Not planned

- In-game sound radar overlays. They need integration with each game.
- Noise cancelling like noise-cancelling headphones, from a laptop microphone and ordinary headphones. See [Noise removal](NOISE.md#what-it-is-not) for why.
- Our own audio driver. It needs a Microsoft partner account and a certificate, and a mistake can crash Windows. The free VB-CABLE stays a separate download.
- Anything that needs an account, a server or telemetry.

## Good to know

- Nahimic's Sound Sharing and Windows 11 Shared Audio work with two Bluetooth devices. Audora has no such limit. How many Bluetooth audio devices play at once is decided by your PC's Bluetooth adapter, usually two to four.
- Windows plays the default device directly. Audora cannot change its sound unless Full control is on.
- Smart mode looks at the name and title of the app in front, on your PC only. Nothing is stored or sent.
