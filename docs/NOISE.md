# Noise removal

> **At a glance.** Noise removal cleans **voices**. It takes fans, hum and hiss out of the sound of a call or your microphone. It is off until you turn it on, it runs on your PC, and it is not noise cancelling like AirPods.

## Turn it on

For the sound you hear on a device:

1. Turn Audora on and switch the device on.
2. On the device card, press **Sound settings**.
3. Under **Noise removal**, choose **During calls** (recommended) or **Always**.
4. Pick an engine and set **Strength**. Lower strength mixes in more of the original sound.

For your own microphone:

1. Open **Microphone**, then **Your microphone**. Pick the microphone.
2. Switch **Noise removal** on and choose an engine and strength.
3. Press **Test microphone** below. It listens for up to 15 seconds and shows the level before and after. Change noise removal or strength while it listens to see the effect. Picking another engine starts the test again.

## Choose a mode

| Mode | When it cleans | Use it for |
| --- | --- | --- |
| Off | Never | Music, films, everything else |
| During calls | Only while a call app is in front: Teams, Zoom, Meet, Discord, Skype, Webex, Slack, WhatsApp or Telegram | Calls and lectures. Music is never touched |
| Always | All the time | A device that only plays voices |

To tell which app is in front, Audora reads its name and window title on this computer. Nothing is stored or sent. Cleaning starts or stops after two matching checks, about 4 seconds apart, so a quick look at another window changes nothing.

## Choose an engine

| Engine | Made with | Delay | Processor use | Best for |
| --- | --- | --- | --- | --- |
| Standard | RNNoise | 20 ms | Very light | Weaker PCs, many devices |
| Studio | DeepFilterNet3 | 40 ms | About 20% of one core for a microphone, about 40% for stereo sound | The cleanest result |

If the Studio files are missing or fail, Audora uses Standard once and says so in the log. It never mixes the two engines.

## What it is not

It is **not** noise cancelling like AirPods or noise-cancelling headphones, and Audora does not claim to be.

Those headphones cancel the sound around you before it reaches your ear. They need a microphone at the ear and a chip that answers within about a millisecond. A PC cannot do that:

- A laptop microphone is far from your ear, so it hears something different from what your ear hears.
- Bluetooth adds well over 100 milliseconds. Wired sound on Windows adds several milliseconds at best.
- The research we read shows at most a narrow low hum, and only with special set-ups. We found no proof it works on an ordinary PC.

If your headphones have their own noise cancelling, use their button or app. Windows has no switch for it.

## How well it works

We measured on 60 speech clips with noise (Voice Bank and DEMAND), at 85% strength. The score is the gain in clarity.

| Engine | Gain | Delay |
| --- | --- | --- |
| Standard | about +5.2 dB | 20 ms |
| Studio | about +9.3 dB | 40 ms |

These numbers were measured before the RNNoise.NET 0.1.9 update. On a USB microphone, speech passed through within about 0.2 dB, and hiss and sudden non-speech sounds dropped by 13 to 37 dB. Background talk or music may change little, because the model treats them like speech. Your results depend on your room and microphone. The method is in [Lab](LAB.md).

## Music sounds dull

That is expected. The model keeps speech and removes the rest, and music is not speech. Keep noise removal **Off** for songs, or use **During calls**.

## Send the cleaned voice to other apps

The **Other apps** view on the Microphone page sends your cleaned voice to Teams, Zoom or a screen recorder. It needs a virtual cable that you install yourself. Audora finds the cable but never installs it.

1. Install the free VB-CABLE from vb-audio.com/Cable and restart Windows.
2. On the Microphone page, pick your real microphone. Open **Other apps** and switch on **Cleaned microphone for other apps**. Audora must be on.
3. In your call app, choose the cable's microphone, **CABLE Output**, as the microphone. Skip this step if **Make it my Windows default microphone** is on.

While it runs:

- Your voice is always cleaned, with the engine and strength saved for that microphone.
- Turn off noise suppression in the call app, and Voice Focus or Audio enhancements for the microphone in Windows, so the voice is not cleaned twice.
- The cleaned voice arrives a little later. We estimate 0.1 to 0.2 seconds with Studio. It has not been measured yet.
- One cable cannot carry Full control and the cleaned microphone at once, so Audora waits and says so. A second cable, such as VB-CABLE A+B, lets both run.

### The default microphone

By default Audora makes the cable's microphone your Windows default microphone while this runs, for all three Windows roles. Your own microphone is written down first and put back:

- when the cleaned microphone stops, when Audora turns off or closes, or at the next start if Audora was closed by force;
- within a second by `AudoraGuard.exe`, a small helper that runs while Audora holds the default and notices if Audora crashes or is ended.

If you choose a different default microphone yourself in the meantime, Audora leaves your choice alone. Turn off **Make it my Windows default microphone** to pick the cable in each app instead.

## Limits

- A cleaned device plays about 20 ms later with Standard and 40 ms with Studio. Use **Delay** to line it up with the others.
- A device whose sound is not 48 kHz has a short gap when you switch noise removal on or off.
- Surround sound (more than two channels) is not supported.
- The Windows default device plays directly, so Audora cannot clean it, unless Full control is on.
- If the cleaner fails for any reason, it switches itself off and the sound passes through.
- If the microphone meter stays empty, the microphone may be muted in Windows or blocked in Settings, Privacy and security, Microphone. Audora changes neither.
- Your voice from the last test is kept in memory so you can play it back. **Delete**, a new test or closing Audora removes it. It is never written to disk or sent.
