# Noise removal

Plain answers about what Audora's noise removal does, and what it does not.

## What it is

Noise removal cleans the **voices** in the sound a device plays. It uses RNNoise, a small model that keeps
speech and treats everything else as noise. It runs on your PC. Nothing is saved or sent.

- It is **off** by default. You switch it on for one device at a time, on the device card under Fine tune.
- Strength mixes the cleaned sound with the original. Lower it if voices sound thin.
- Use it for calls, talks and lectures that have a steady hum or fan under the voice.

## What it is not

It is **not** noise cancelling like AirPods or noise-cancelling headphones, and Audora does not claim to be.

Those headphones cancel the sound around you before it reaches your ear. They need a microphone at the ear and a
chip that answers in a fraction of a millisecond. A PC and ordinary headphones cannot do that:

- A laptop microphone is far from your ear, so it hears something different from what your ear hears.
- Bluetooth adds well over 100 milliseconds. Wired sound on Windows adds several milliseconds at best.
  The cancelling sound has to arrive within about a millisecond or two, or it makes the noise worse.
- The research we read points to a narrow low hum at best, and only with special set-ups. We found no proof of
  it working on an ordinary PC, so Audora does not offer it.

If your headphones have their own noise cancelling, use their button or app. Windows has no switch for it.

## Only during calls

By default, noise removal on a device works only while a call app is in front (Teams, Zoom, Meet, Discord, Skype,
Webex, Slack, WhatsApp or Telegram). The rest of the time the sound plays untouched, so music is never changed.
The device card says "Waiting" or "Cleaning now". Switch **Only during calls** off to clean all the time, but music
will sound dull.

To tell which app is in front, Audora reads its name and window title on this computer, as Smart mode does.
Nothing is stored or sent. Cleaning starts or stops after two checks in a row agree, about 4 seconds, so a quick
glance at another window does not change it.

## Music

With noise removal on, music can sound dull, parts can cut out and the sound can get quieter. This is how RNNoise
works: it keeps speech and removes the rest, and music is not speech. Keep it **off** for songs.

## How well it works

In the lab, on 60 speech clips with noise (Voice Bank and DEMAND), the gain in clarity was about +5.2 dB for Standard and about +9.3 dB for Studio, both at 85% strength. Studio adds 40 ms and Standard 20 ms. These numbers were measured before the RNNoise.NET 0.1.9 update. Results on your own microphone depend on the room and the microphone. The details are in [LAB.md](LAB.md).

## Good to know

- A cleaned device plays about 20 ms later. Use the Delay setting to line it up with the others.
- A device whose sound is not 48 kHz gets a short gap when you switch noise removal on or off.
- Surround sound (more than two channels) is not supported.
- The default Windows device plays directly, so Audora cannot clean it.
- If the cleaner fails for any reason, it switches itself off and the sound passes through untouched.

## Microphone

The Microphone page tries noise removal on a microphone. Pick one, switch noise removal on and press Test. It
listens for 15 seconds, shows the level before and after cleaning, and says how much quieter the sound became.
Nothing listens until you press Test. Your voice from the last test is kept in memory, so you can play it back before and after cleaning and hear what noise removal did. Press Delete to remove it. A new test replaces it, and closing Audora deletes it. It is never written to disk or sent.

In our tests with a USB microphone, speech passed through within about 0.2 dB, while hiss and some sudden
non-speech sounds dropped by 13 to 37 dB. Background talk or music may show little change, because the model
treats them like speech.

If the meter stays empty, the microphone may be muted in Windows or blocked in Settings, Privacy and security,
Microphone. Audora does not change either.

## Cleaned microphone for other apps

The Microphone page can send your cleaned voice to other apps, such as Teams, Zoom or a screen recorder. It needs a virtual cable that you install yourself. Audora finds the cable but never installs it.

1. Install the free VB-CABLE from vb-audio.com/Cable and restart Windows.
2. On the Microphone page, pick your real microphone and switch on Cleaned microphone for other apps. Audora must be on.
3. In your call or recording app, choose the cable's microphone (named CABLE Output) as the microphone.

By default Audora also makes the cable microphone your Windows default microphone while this runs, for all three Windows roles, so apps that use the default microphone get the cleaned voice without any setting. Your own microphone is written down first and put back when the bridge stops, when Audora turns off or closes, or at the next start if Audora was closed by force. While Audora holds the default microphone, a small helper named AudoraGuard.exe runs and puts it back within a second if Audora is closed by force or crashes. If you pick a different default microphone yourself in the meantime, Audora leaves your choice alone. Turn off Make it my Windows default microphone to choose the cable microphone in each app instead.

While it is on, the voice is always cleaned, with the engine and strength saved for that microphone. Turn off noise suppression inside the call app, and Voice Focus or Audio enhancements for that microphone in Windows, so the voice is not cleaned twice. The cleaned voice arrives a little later than the original, probably about 0.1 to 0.2 seconds with Studio. That is an estimate and has not been measured yet.

Full control mode uses the same cable for system sound. One cable cannot do both jobs, so Audora waits and says so. A second cable, such as VB-CABLE A+B from VB-Audio, lets both run.

## Cleaning what you hear

Each playback device that Audora copies sound to has its own Noise removal choice: Off, During calls or Always.

- During calls cleans only while a call app is in front, so music is never touched.
- Always cleans everything the device plays, music included. Songs and videos can sound dull or thin.

Each device can also use the Standard engine (light on the processor, adds 20 ms) or the Studio engine (the cleanest). For stereo sound, Studio uses about 40% of one processor core per device and adds 40 ms, so use it only on the devices that need it. If the Studio files are missing or fail, Audora uses Standard and says so in the log. Strength sets how much of the cleaned sound is mixed in.

The Windows default device plays directly, so Audora cannot clean it. Full control mode can.
