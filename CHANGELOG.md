# Changelog

All notable changes are listed here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses
[Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added
- The scan tells you when a Bluetooth headset offers only its low-quality call profile, or is the Windows default in call mode
- Quality check (command line, `fidelity`): plays quiet noise, lets Audora copy it to a device and reports loudness, tone, gaps and timing differences in plain words
- Audora engine on/off switch (starts off by default), Restore Windows audio, and a safer start with Windows that refuses development builds
- Read-only audio scan (Health page and command line): checks the Windows audio services, sound outputs, microphones, driver status and sound format, and changes nothing
- Sound Check test tones (Health page and command line): left, right, both and a sweep, quiet and stoppable at once
- Repairs, first step: the scan can unmute a muted device and open the Windows Mono audio setting. Each asks first, checks the result and can be undone
- Sound Check now shows the left and right levels Windows measured at the device, with a plain verdict
- The scan notes when Windows Mono audio is on, and Sound Check names the devices a tone is copied to and can turn Audora off for testing
- The log now records when Audora turns on or off, every 15 seconds whether it hears sound while on, and what Sound Check does
- Third-party software notices (THIRD-PARTY-NOTICES.md). The licence and the notices are now inside the installer and the portable zip
- A `calibrate` command in the command-line tool. It measures whether Windows gives Audora the sound before or after the Windows volume
- A `mic` command in the command-line tool. It listens to a microphone with noise removal on, once while you stay quiet and once while you talk, and prints how much the cleaning changed the room noise and your voice. It saves and plays nothing
- `lab record` and `lab bench` commands in the command-line tool. They save a short clip from a microphone to a file you name, and compare noise removal on your own voice and noise clips with numbers. They write only the file you ask for and send nothing. See docs/LAB.md
- A `lab bench-set` command that runs a folder of clean clips and a folder of matching noisy clips, such as a public speech enhancement test set, and prints average results for each engine. See docs/LAB.md
- `lab subset` and `lab compare-set` commands, and a wider RNNoise strength sweep in `lab bench` and `lab bench-set`. They let another engine's cleaned files be scored the same way. See docs/LAB.md
- A `lab exports` command that lists the function names of a native library by reading its file, without loading it, and the results of the first public-dataset benchmark in docs/LAB.md
- A DeepFilterNet3 engine that can load its native library and model from a folder named in AUDORA_DFN_DIR. It is used only by the lab benchmark for now, and the app does not use it or ship it yet
- A Microphone page: pick a microphone, switch noise removal on and press Test to see the level before and after cleaning. Nothing listens until you press Test, and no sound is saved, played or sent. The choices are remembered per microphone
- The Microphone page now says when Windows has the microphone muted, instead of listing guesses, when a test hears only silence
- Cleaned microphone for other apps: while Audora is on, the voice from your microphone is cleaned (Studio or Standard) and sent into a virtual cable such as VB-CABLE, so call and recording apps can use the cable's microphone. It is off until you switch it on
- Cleaned microphone for other apps can make the cable microphone your Windows default microphone while it runs, and puts your own microphone back when it stops, when Audora closes, or at the next start after a crash. A different default that you choose yourself is left alone. It has its own switch
- A small helper, AudoraGuard.exe, runs only while Audora holds the Windows default microphone. If Audora is closed by force or crashes, it puts your own microphone back within a second
- Audora never plays sound on a virtual cable (CABLE Input, CABLE In 16ch). Playing on CABLE In 16ch stopped the cleaned microphone. The Devices page shows a cable as not for sound, and a busy cable is explained in plain words
- The Devices page has a Turn on Full control button on the CABLE Input card. The Sound page no longer offers virtual cables as devices to edit. The Microphone page shows which engine is chosen and says "6 microphones have nothing plugged in" instead of listing every absent headset
- Problems that Audora carries on from are now written to the log, once for each place. The Studio engine frees its memory even if it is not closed properly, and starting a microphone test no longer freezes the window
- Colours that pass contrast checks for text, sliders and keyboard focus in both themes, one set of text sizes and corner radii, style files with names that say what they hold, and a design guide in docs/DESIGN.md
- A new glass look in the style of iPadOS: a floating sidebar, glass cards over a soft coloured backdrop, round switches, sliders and buttons with a pressed state and a keyboard focus ring, one main button style, and large page titles
- Buttons, chips and text fields are rounded rectangles instead of long ovals, and the sidebar shows the whole Audora wordmark
- Shorter, plainer wording on the Microphone, Sound and Groups pages and in Settings, and "page" instead of "tab"
- Every screen now shows one short line of text, with the detail behind a small i button, and a test keeps the text short
- Messages the app builds in code, such as Sound Check and cable notes, are shorter, and a test keeps them short
- A safer installer: it asks Audora to quit the normal way before an upgrade, the uninstall question keeps your settings by default, and it shows version details and needs Windows 10 or newer
- A new website in the same glass look as the app, with short text, Ready and Early labels, and the voice cleaner and cleaned microphone explained
- README, roadmap and the noise guide describe the voice cleaners, the cleaned microphone, the glass look and the installer
- A new README with an animated banner and screenshots, a sliding screenshot gallery and animated sound bars on the website, and a test that checks the links between documents
- Install, safety, troubleshooting, privacy, security, support and contributing guides rewritten with a summary on top, short steps, tables, and the newest features
- A title bar that matches the window, a slimmer top panel, Bluetooth and saved devices that slide sideways, and Settings and Microphone pages in two columns
- Noise removal for what you hear now has three plain choices on each device, Off, During calls and Always, and each device can use the Studio engine. The log says when a call app comes in front or leaves
- Noise removal for the sound a device plays: off by default, set per device, with a Strength slider. It is for calls and talk, not music. See docs/NOISE.md
- Noise removal on a device now works only while a call app is in front, so music is never touched. The device card says Waiting or Cleaning now. A new Only during calls switch turns this off. It is on by default, also for devices saved before
- Fixed noise removal below 100% strength: the original and the cleaned sound were 10 ms out of step, which coloured the sound. They now line up. The real delay of a cleaned device is 20 ms, not 10 ms
- The DeepFilterNet3 engine now reports its own 40 ms delay, so the original and cleaned sound line up below 100% strength too. The library results (+10.6 dB at 100%, +9.3 dB at 85%, about 5 times faster than real time) are in docs/LAB.md
- A Studio engine (DeepFilterNet3) for microphone noise removal, chosen for each microphone on the Microphone page. It uses more of the processor and adds 40 ms. If its files are missing or it cannot start, Standard (RNNoise) is used and the page says why
- The installer and the portable zip include the Studio files in a `studio` folder, with their notice and licence texts. They are checked against pinned SHA256 checksums, and the build stops if one does not match
- Audora now runs on .NET 10, the long-term release that Microsoft still supports. .NET 8 reached the end of its support on 10 November 2026
- Test recording on the Microphone page: the voice of the last test is kept in memory so you can play it back before and after cleaning, and delete it. A new test replaces it, closing Audora deletes it, and nothing is written to disk or sent
- The Microphone page updates its list by itself when you plug a microphone in or out, has a Refresh button and a shortcut to Windows sound settings, and says why a microphone is missing (turned off in Windows, or nothing plugged in)
- A clean command in the command-line tool removes noise from the sound of a recording or a video, for example a screen recording, and writes a new WAV file with the same timing. See docs/CLEAN-RECORDING.md

### Changed
- The website's scroll bar matches the look, and its header stays on top when the window is narrow, down to phone width
- The website's first screen is tighter, so the Download button sits higher, and the README and website show the new Sound and Microphone pages in both looks
- The website follows the system's light or dark setting, shows matching screenshots, and has a sun or moon button to choose; the first screen has one Download button
- New screenshots in the README and on the website, and a redesigned website: a big first screen, then one short story each for Devices, Sound, Voice and Health
- The volume value on a device card no longer hides the word "boost", and the Sound and Settings pages fit a full-height window
- Connecting a Bluetooth device waits a few seconds longer, so a headset that connects late no longer shows "could not connect"
- New Code of Conduct, bug report form, pull request template and website guide
- The dark theme uses dark blue glass, a little lighter than the window, and slightly dimmed white text, which is easier on the eyes
- Bluetooth, saved devices and virtual cables share one dropdown on the Devices page, with one view for each
- Virtual cables are one small dropdown on the Devices page instead of two large cards
- The Microphone test sits on the Your microphone view, right under noise removal, and the microphone you picked is highlighted
- Switching between Studio and Standard during a microphone test starts the test again with the new engine, so you can see and play back the difference
- The Sound page is a little more compact, so the Advanced equalizer fits at the bottom of a full-height window
- Controls no longer draw a blue border after a click or when reached by keyboard
- Settings, About has a Get the latest version button that opens the Audora website, where the newest download is
- Bluetooth and Saved devices are dropdowns on the Devices page, and the advanced equalizer is a dropdown that names what each pitch range does
- Settings is one aligned column of grouped cards, and the Microphone page has two views: Your microphone and Other apps
- The Sound page fits a full-height window, and every page uses the same title, group, row and caption text styles
- Keyboard focus rings sit inside the control, with no dotted Windows box, and slider rings are rounded rectangles instead of ovals
- Clearer, shorter wording across the app
- The log records level checks only when something changes, and once every five minutes otherwise
- Dependabot leaves major versions of System packages alone and groups the rest
- The release script only accepts a new, higher version number, so a released version is never replaced
- Dependabot waits on NAudio minor updates until the engine is checked against them
- The website lists every feature, has a safety section, more questions, sharing tags, a 404 page and a sitemap, and the build checks the pages

### Fixed
- Settings that another program held for a moment, or that held an empty entry, are no longer set aside as damaged, so Audora keeps your devices, groups and sounds. Saved volume, balance and delay outside what the controls allow are brought back into range
- A device muted with the Mute button is unmuted when the Windows default device changes
- The scan describes a muted microphone as not recording
- Quitting Audora gives back the Windows sound that its Mute button muted, and the log now says when Audora mutes or unmutes
- Quitting Audora gives back the Windows mute first, before the slower shutdown steps, and the log says when Audora is closing

## [0.1.0] - 2026-11-08

### Added
- Detection of every Windows audio output, with connection type (Bluetooth, USB, HDMI, wired) and live plug and unplug events
- Audio engine that plays system audio on several devices at once
- Per-device volume, mute, left/right balance and delay
- Automatic recovery when a device disconnects, returns, or the Windows default changes
- Command-line tool for trying and debugging the engine
- Audora logo, brand files and Windows app icon
- Project documentation, contribution guide, issue forms and security policy
- Desktop app with a card per device, master volume linked to the Windows volume bar, volume boost to 200%
- Sound tab with a 10-band equalizer, presets, bass, treble and stereo width for all devices or each device
- Optional Full control mode using a virtual audio cable
- Sound profiles (Music, Movie, Communication, Gaming, Smart) with voice clarity, a volume stabilizer and a 3D surround effect
- Connect and disconnect paired Bluetooth audio devices from the Devices tab
- System tray icon with quick controls, keep running in the background, optional start with Windows
- Windows installer, portable download, automatic release build and a project website
- Saved settings, saved devices, device groups and your own equalizer presets

### Changed
- License changed from MIT to PolyForm Noncommercial 1.0.0: free for personal and noncommercial use, commercial use needs permission
