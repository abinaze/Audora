# Health checks

> **At a glance.** The Health page finds audio problems without changing anything. **Scan** reads your setup. **Sound Check** plays a quiet tone and measures it. A fix is offered only for a problem that was found, and only after you approve it.

## What you can use

| Tool | What it does | Changes anything? |
| --- | --- | --- |
| Scan | Checks Windows audio services, outputs, microphones, drivers, sound format, enhancements and Windows Mono audio, and a Bluetooth headset that offers only its call profile | No. It also works while Audora is off |
| Sound Check | Plays a short, quiet tone on one device and reports what Windows measured | No. It never changes the volume |
| Fix | Unmutes one device, or opens the Windows Mono audio page | Only after you approve, one device at a time |
| Quality check | A command-line test of whether Audora passes sound to a device unchanged | No |

## Run a scan

1. Open **Health**, then **Scan** and press **Scan now**.
2. Read each line. **OK** means fine. **NOTE** is information. **WARNING** is a problem worth fixing.
3. If a line has a **Fix** button, read what it will do and press it only if you agree. Audora checks the result and offers **Undo**.

Old devices that Windows keeps on record show as notes. Audora does not remove them.

## Run a Sound Check

1. Open **Health**, then **Sound Check**.
2. Pick the **Output device**.
3. Press **Left side**, **Right side**, **Both sides** or **Sweep**.
4. Answer the question on screen. **Stop** ends a tone at once.

The tone is quiet and is made on your PC. If the Windows volume is above 50% you choose **Play anyway**, and above 80% it never plays. Audora never changes your volume. Your answers stay on screen and are not saved.

A result describes what Windows measured and what you heard. It cannot prove a speaker is healthy, because the signal is read before the speaker.

## Run the Quality check

Use it when a device sounds different through Audora than without it. It needs the source code. See [Troubleshooting](TROUBLESHOOTING.md#a-device-sounds-worse-through-audora) for the steps and how to read the verdict.

## Rules

- A scan never changes a setting.
- Every fix asks first, changes one thing on one device, checks the result afterwards and can be undone.
- Tests use shared mode only, never exclusive mode, and never jump to a loud level.
- Nothing is uploaded and no account is needed.
- The microphone test keeps the voice of the last test in memory only, until you delete it or close Audora.
- Audora says "problem found" for a detection and "repair confirmed" only after a check passes again.
- Software cannot repair a damaged speaker, a broken cable, a faulty USB port or defective Bluetooth hardware.

## For developers

### Built and planned

| Stage | Contents | State |
| --- | --- | --- |
| Scan | Windows audio services, outputs, microphones, drivers, sound format, enhancements, Mono audio, muted devices | Built |
| Sound Check | Left, right, both, sweep, level measured at the device | Built |
| Repair | Unmute a device. Open the Mono audio setting | Built |
| Repair, later | Restart one device's driver, change a device's enhancements, restore the default device, restart the Windows audio service | Not built. Each needs a snapshot, approval and administrator rights at the moment it runs |
| History | A local list with before and after | Not built |

Repairs go from least to most disruptive: correct a format, restore the default device, change one device's enhancements, restart one device's driver, restart the Windows audio service last, because it cuts all sound. Administrator rights are asked for only when an action needs them.

### Adopted from the research

- **Level meter at the device.** Windows reports the peak level of each channel, so Sound Check shows what it measured on the left and right.
- **Microphone privacy.** When Windows blocks the microphone it still opens the stream but feeds zeros. An all-zero recording is reported as "possibly blocked by Windows privacy", not as a broken microphone.
- **Bluetooth call mode.** Using the microphone can make Windows switch headphones to the lower-quality call profile. Audora only explains it.
- **Honest wording at the hardware boundary:** the software sent the signal, but the sound that comes out cannot be verified.

### Not adopted

- Disabling a Bluetooth headset profile automatically. It can switch the headset microphone off for good.
- Event tracing (ETW) for system delays. It needs administrator rights and heavy parsing. For crackle from system delays, the free LatencyMon tool is the pointer.
- Proving a speaker or microphone is healthy from a digital level or spectrum alone.
- Repair recipes that could not be verified, such as a global registry flag that "disables enhancements".

### Possible later

- An optional **Acoustic check** that plays a tone and listens with the microphone for 3 seconds, saving nothing. It is the only way software can check what a speaker produces.
- A read-only list of apps that use each device, with per-app volume.
- A read-only look at recent audio errors in the Windows event log. Whether a standard user can read that log has to be tested first.

### Verified findings

| Topic | Finding |
| --- | --- |
| Windows volume and loopback | The `calibrate` command plays one quiet tone (peak 0.100) and compares the loopback peak with the Windows volume. A USB output read 0.100 at 22% and at 42%. The Realtek speakers read 0.124 at 30% and 0.118 at 49%. Neither follows the Windows volume, so Audora gets the sound before the volume and the master volume is applied once. The Realtek peak is a little above the tone, which points to sound processing in the driver. Other drivers may differ. If a device seems far too quiet, run `calibrate` on it and send the RESULT line. |
| Windows Mono audio | Stored as AccessibilityMonoMixState under HKCU\Software\Microsoft\Multimedia\Audio. The scan reads it. A one-sided tone then measures half on both sides in the capture, while the device meter shows one side only. |
| Muted devices | Audora's Mute button mutes the default device. If the default changes, Audora unmutes the device it muted. |
| Quality check | On a Bluetooth headphone with a 48 kHz output, the copy matched the original exactly: same loudness, tone and timing, no gaps. So Audora's path adds no change there. |
