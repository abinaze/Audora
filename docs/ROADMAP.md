# Roadmap

What Audora does, what is next, and what we decided not to do. Ideas come from similar apps
(Nahimic, EarTrumpet, FxSound, Voicemeeter, Sonos groups) and from the Windows 11 Shared Audio feature.

## Done

- Play on any number of devices at once, of any mix (Bluetooth, USB, wired, HDMI)
- Master volume tied to the Windows volume bar, per-device volume up to 200%, mute, balance, delay
- Sound profiles: Music, Movie, Communication, Gaming and Smart (picks one for the app you are using)
- Effects: bass, treble, voice clarity, volume stabilizer, 3D surround, stereo width, 10-band equalizer
- Your own saved presets, per device or for all devices
- Groups of devices with their own volume and mute
- Connect and disconnect paired Bluetooth devices from inside Audora
- Tray icon with quick controls, runs in the background, optional start with Windows
- Installer, portable download, release build and website (ready; first release pending)
- Remembers devices, volumes, sound and theme
- Optional Full control mode with a virtual audio cable
- An on/off switch for Audora itself, Restore Windows audio and a safe Start with Windows
- Health page: a read-only scan of Windows audio, Sound Check test tones with the left and right levels Windows measured, and Fix buttons (unmute a device, open the Mono audio setting) that ask first and can be undone
- Noise removal for the sound a device plays (for calls and talk, off by default, set per device)
- A Microphone page to test noise removal on a microphone with a live level meter
- A calls-only mode for noise removal on playback, so music is never touched
- Two voice cleaners, Standard (RNNoise) and Studio (DeepFilterNet3), chosen per device and microphone
- A cleaned microphone for other apps through a virtual cable, with a Windows default microphone takeover that is always given back (a guard program does it within a second if Audora is closed by force)
- A glass look in the style of iPadOS, short text with a small i button for detail, and tests that keep colours and text in the design system
- A safer installer that asks Audora to quit before an upgrade, and a website in the same look

## Next

- Diagnostics, next steps: a microphone check, scan history and a report export, and more repairs (each asks first, checks the result and can be undone)
- More read-only checks: apps using each device, recent Windows audio errors, Bluetooth call mode, microphone privacy
- Volume check for other drivers: if a device is found whose loopback follows the Windows volume, detect it per device (the calibrate command already measures it)

- First public release, a winget package and a code-signed installer
- Per-app volume (like EarTrumpet)
- Measure the delay of the cleaned microphone, and keep its clock in step on very long calls
- Echo cancellation for calls on laptop speakers
- Clean a recording as a page in the app, with the cleaned sound put back into a video
- A hearing profile for each ear, as a comfort setting and not a medical test
- Real window blur on Windows 11, and branded installer pictures

## Later, if there is demand

- Choose which app each profile belongs to in Smart mode
- A read-only look at what a headphone's own noise cancelling offers over Bluetooth, so Audora can switch it only where the maker documents it (Windows has no switch for it)
- Reverb (the engine is ready, the controls are hidden for now)
- Move to NAudio 2.4 (it makes the buffer size read-only, so the engine needs a small change and a listening test)

## Not planned

- In-game sound radar overlays: they need integration with each game.
- Noise cancelling like noise-cancelling headphones, from a laptop microphone and ordinary headphones. See [Noise removal](NOISE.md#what-it-is-not) for why.
- Anything that needs an account, a server or telemetry.

## Good to know

- Nahimic's Sound Sharing and Windows 11 Shared Audio work with two Bluetooth devices. Audora has no such limit.
  How many Bluetooth audio devices play at once is decided by your PC's Bluetooth adapter, usually two to four.
- Windows plays the default device directly. Audora cannot change its sound unless Full control is on.
- Smart mode looks at the name and title of the app in front, on your PC only. Nothing is stored or sent.
