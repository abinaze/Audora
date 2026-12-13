# How Audora treats your Windows audio

> **At a glance.** Audora is off until you turn it on. When it is on, it changes Windows audio only when you ask, and one button puts everything back.

## When Audora is off

Nothing happens. It does not listen, copy, watch devices or change a setting. Windows audio works as usual. Audora starts **off** every time, unless you choose **Turn Audora on when it starts** in Settings.

## When Audora is on

It plays your sound on the devices you switched on. It changes Windows only when you ask:

| You do this | What changes in Windows |
| --- | --- |
| Move the master volume or press **Mute** | The volume or mute of your default output |
| **Mute all** or **Unmute all** | The mute of the default output |
| **Make Windows default**, or **Full control** | The default output (not the calls device) |
| Turn on **Cleaned microphone for other apps** with **Make it my Windows default microphone** on | The default microphone, for all three Windows roles. Your own microphone is written down first and put back when this stops |
| **Connect** or **Disconnect** a Bluetooth device | That device's audio connection |
| **Start with Windows** | One entry in your own Windows startup list |
| **Unmute** on the Health page, after you approve it | The Windows mute of that one device |

Audora never changes sample rates or sound enhancements, never takes exclusive control of a device, never disables a device and never installs a driver.

## Put things back

- **Restore Windows audio** (Settings) turns Audora off and puts back the default output, its volume and mute from when you last turned Audora on. It asks first.
- **Quitting** Audora, or turning it off, gives back the sound that its Mute button muted.
- If you press Mute and Windows then changes the default output, Audora unmutes the old device it muted.
- The **default microphone** is given back when the cleaned microphone stops, when Audora turns off or quits, and at the next start if Audora was closed by force. A small helper, `AudoraGuard.exe`, puts it back within a second if Audora crashes or is ended.

## Health page and Sound Check

The scan only reads. It changes nothing and works while Audora is off.

Sound Check plays a quiet tone and never changes the Windows volume. If the Windows volume is above 50% you choose **Play anyway**, and above 80% it never plays. The answers you give stay on screen and are not saved.

A **Fix** button asks first, changes one thing on one device, checks the result and offers **Undo**. **Open Settings** only opens the Windows Mono audio page. Audora does not change that setting.

## Voice cleaner

It is off by default and set for each device. It changes only the copy of the sound that Audora plays, never the Windows default device's sound, a Windows setting or the volume. If it fails, it switches itself off and the sound passes through. See [Noise](NOISE.md).

The Microphone page listens only while you press **Test**, for at most 15 seconds. The cleaned microphone listens while Audora is on and its switch is on, and Windows shows its microphone indicator.

## Start with Windows

It works only from the installed or portable version. A copy that runs from a source folder is refused, and Audora removes a leftover startup entry that points at one.

## If your sound is wrong

Turn Audora off first. If the problem stays, it is in Windows or the driver. See [Troubleshooting](TROUBLESHOOTING.md#my-sound-sounds-wrong-or-stopped).
