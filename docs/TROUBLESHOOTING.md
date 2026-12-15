# Troubleshooting

> **At a glance.** Find your problem in the table, then try the steps. If your sound is wrong and you do not know why, start with [My sound sounds wrong or stopped](#my-sound-sounds-wrong-or-stopped).

| Problem | Go to |
| --- | --- |
| A device is missing from the list | [Device not in the list](#my-device-is-not-in-the-list) |
| No sound on an extra device | [No sound on an extra device](#there-is-no-sound-on-one-of-the-extra-devices) |
| One device sounds late | [Echo or delay](#the-bluetooth-device-sounds-late-an-echo) |
| Other devices get too quiet | [Quiet devices](#other-devices-get-too-quiet-when-i-lower-the-windows-volume) |
| A cable shows "Not for sound" | [Virtual cable cards](#a-cable-card-says-not-for-sound) |
| The cleaned microphone is silent in a call | [Cleaned microphone](#the-cleaned-microphone-is-silent-in-my-call-app) |
| Voice cleaning does nothing, or music sounds dull | [Voice cleaner](#the-voice-cleaner-does-nothing-or-music-sounds-dull) |
| Left and right play on both sides | [Mono audio](#left-and-right-play-on-both-sides) |
| A device plays no sound | [Muted device](#a-device-plays-no-sound) |
| Everything sounds wrong | [Start here](#my-sound-sounds-wrong-or-stopped) |
| A device sounds worse through Audora | [Run the Quality check](#a-device-sounds-worse-through-audora) |
| A Bluetooth headset sounds thin or mono | [Check the call profile](#a-bluetooth-headset-sounds-thin-or-mono) |

## My device is not in the list

- Turn the device on. For Bluetooth, check that Windows shows it as connected.
- In Windows Sound settings, check that the device is **enabled**.
- Run `dotnet run --project tools/Audora.Cli -- list --all` to see every device Windows knows, including disconnected ones.

## There is no sound on one of the extra devices

- Play your music on the Windows **default** output. Audora copies what that device plays.
- Check the device's own volume in Windows. Audora's slider works on top of it.
- Run `dotnet run --project tools/Audora.Cli -- probe` while music plays. If the "captured" number grows, capture works and the problem is with the target device.

## The Bluetooth device sounds late (an echo)

Bluetooth always adds delay, and the default device plays instantly. For the best result, make your slowest device (usually Bluetooth) the Windows default, then add delay to the faster devices until they line up.

## Other devices get too quiet when I lower the Windows volume

Audora gets the sound before the Windows volume and applies your master volume once. That is exact on the outputs we measured. If the other devices drop much more than the default one, check their own sliders and their Windows volume. Then close Audora, set your default output to 50% or less, and run `dotnet run --project tools/Audora.Cli -- calibrate`. Send us the `RESULT` line.

## Bluetooth headphones show up twice

Windows creates two entries for each Bluetooth headset: **Headphones** (stereo music, the one you want) and **Headset ... Hands-Free** (phone calls, mono and low quality). Choose **Headphones**.

## "Capture stopped" or error 0x88890004

Windows reset the audio device, for example when it was unplugged or the default output changed. Audora restarts capture and your devices by itself. If it keeps happening, run `dotnet run --project tools/Audora.Cli -- list` and tell us what you see.

## A cable card says "Not for sound"

That is on purpose. The virtual cable is used for **Full control** and for the **Cleaned microphone**, and playing sound into it would stop them. Switch on your real speakers and headphones instead. If you see the error `0x8889000A`, another app or device is using the cable. Close it and try again.

## The cleaned microphone is silent in my call app

1. On the Microphone page, check that **Cleaned microphone for other apps** is on and a microphone is chosen.
2. In your call app, choose the **cable's microphone** (named CABLE Output).
3. Check that your real microphone is not muted in Windows. Run **Test microphone**. If it shows only silence, Windows has it muted or blocked in Privacy settings.
4. Turn off noise suppression inside the call app and Voice Focus in Windows, so your voice is not cleaned twice.
5. If the card says Full control already uses your only cable, turn Full control off, or add a second cable.

## The voice cleaner does nothing, or music sounds dull

- On a device card, **Sound settings** has the choice **Off**, **During calls** or **Always**. During calls works only while a call app (Teams, Zoom, Meet, Discord and similar) is in front. The card says "Waiting" or "Cleaning now".
- The cleaner keeps voices and removes the rest, so music sounds dull. Use **Off** for music.
- See [Noise](NOISE.md).

## Left and right play on both sides

Open **Health**, then **Scan now**. If it says "Windows Mono audio is on", turn it off in Windows **Settings**, **Accessibility**, **Audio**. Then run Sound Check on the device. Left and right should measure on separate sides.

## A device plays no sound

Open **Health**, then **Scan now**. A muted device is listed with an **Unmute** button. Sound Check also refuses to play on a muted device and says so.

## A Bluetooth headset sounds thin or mono

A Bluetooth headset has two ways to play. The stereo profile is for music and videos. The call profile, named **Hands-Free**, is for calls: it is mono and sounds thin. Windows uses the call profile while any app uses the headset microphone, and some headsets offer only the call profile when they connect badly.

1. **Look at the Windows output list.** Open Settings, System, Sound, and look at the outputs. If you see only an entry named **Headset (your headset Hands-Free)**, Windows is using the call profile. If a **Headphones** or **Stereo** entry for the same headset is listed, choose that one.
2. **Close apps that use the headset microphone.** That means call apps, browser tabs that show a microphone icon, and voice recorders. Windows usually switches back to stereo a few seconds later.
3. **Do not pick the headset microphone in Audora** on the Microphone page unless you need it. Using it keeps the call profile on.
4. **Connect it again.** Switch the headset off and on, or remove it and add it again in Settings, Bluetooth and devices.
5. **Run a scan.** Health, Scan now says when a headset offers only the call profile, or when the call profile is the default.

Audora cannot switch the profile for you, and Windows has no setting for it.

## A device sounds worse through Audora

The Quality check compares what Windows plays with the copy Audora sends to a device. It shows if Audora changes the sound. It needs the source code, because it is a command-line tool.

1. **Close Audora.** Pause any other sound.
2. **Lower the Windows volume** of the default output and of the device to 50% or less. The check plays quiet noise for 12 seconds.
3. **Run it.** In Git Bash, in the Audora folder: `dotnet run -c Release --project tools/Audora.Cli -- fidelity "part of the device name"`.
4. **Read the verdict.** It checks loudness, tone, gaps and timing.

| The check says | What it means |
|---|---|
| Audora passes the sound on cleanly | The difference comes after Windows: the device, its driver, Windows enhancements or Bluetooth. |
| Loudness differs | The device volume in Audora or the Master volume is not at 100%. This is the most common cause. |
| A pitch range is quieter | Sound settings or the equalizer change the tone, or the device loses that range. |
| Gaps or timing change | The device clock and the source clock differ, which causes crackles. |

The check cannot hear what happens after Windows, so it cannot judge the Bluetooth link or the speaker.

## My sound sounds wrong or stopped

Try these in order. Stop when it is fixed.

1. **Turn Audora off** with the switch at the top (or right-click the tray icon, **Turn Audora off**). If the sound is fine now, tell us what Audora was doing.
2. **Make sure no old copy is running.** Right-click the tray icon, **Quit Audora**. In Task Manager, look for `Audora`.
3. **Check Windows.** Settings, System, Sound: the right output is selected, its volume is up and it is not muted.
4. **Run the Windows fixer.** Settings, System, Sound, **Troubleshoot common sound problems**.
5. **Try without enhancements.** In Sound settings, open your device, then **Audio enhancements**. Switch them off and test.
6. **Restart the Windows audio services.** Open PowerShell as administrator and run: `Restart-Service Audiosrv -Force; Restart-Service AudioEndpointBuilder -Force`. Sound stops for a second and comes back.
7. **Restart the driver.** Device Manager, Sound, video and game controllers, right-click your device, **Disable device**, then **Enable device**. If it still fails, install the newest audio driver from your PC maker.
8. **Restore from Audora.** Settings, **Restore Windows audio**, puts back the default output, volume and mute.

Software cannot repair a damaged speaker or a broken cable.

## My microphone did not come back

Audora puts your microphone back when the cleaned microphone stops, when Audora turns off or quits, and within a second if it is closed by force. If it still does not, open Audora once and turn it off, or choose your microphone in Windows **Settings**, **System**, **Sound**.

## Report a bug

Include your Windows version and the devices involved. These two commands help:

```bash
dotnet run --project tools/Audora.Cli -- list --all
dotnet run --project tools/Audora.Cli -- dump
```

Remove any device names you would rather not share before you paste. The log is at `%LOCALAPPDATA%\Audora\logs\audora.log` (paste that into the Explorer address bar). Attach its last 40 lines.
