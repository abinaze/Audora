# Install Audora

> **At a glance.** Download the installer or the portable zip, run it, and turn Audora on. Windows 10 (1809 or newer) or Windows 11, 64-bit. Nothing else to install.

## Choose a version

| | Installer | Portable |
| --- | --- | --- |
| File | `Audora-Setup.exe` | `Audora-Portable.zip` |
| Best for | Most people | A USB stick, or trying Audora first |
| Administrator rights | Not needed, unless you install for all users | Not needed |
| Start with Windows | Optional, in setup | Optional, in Settings |
| Adds to Windows | A Start menu entry and an uninstaller | Nothing |

Get both from the [Releases page](https://github.com/abinaze/Audora/releases/latest).

## Install

1. Run `Audora-Setup.exe`.
2. If Windows says "Windows protected your PC", choose **More info**, then **Run anyway**. The installer is not signed yet.
3. Follow the steps. You can add a desktop shortcut and choose whether Audora starts with Windows.
4. Open Audora. It starts **off**. Turn it on when you are ready.

## Run the portable version

1. Unzip `Audora-Portable.zip` anywhere.
2. Run `Audora.exe`.

## Update

Run the new installer over the old one. It asks the running Audora to quit the normal way, so Windows sound and the microphone are handed back, and then installs. Your settings stay.

## Check your download (optional)

Every release has a `SHA256SUMS.txt` file. In PowerShell, run:

```powershell
Get-FileHash .\Audora-Setup.exe -Algorithm SHA256
```

The result should match the line for that file.

## Uninstall

- **Installed:** Windows **Settings**, **Apps**, **Audora**, **Uninstall**. It asks whether to delete your settings too. The answer starts as **No**.
- **Portable:** right-click the tray icon, choose **Quit**, then delete the folder.

Your settings and log are in `%LOCALAPPDATA%\Audora`.

## Optional: a virtual cable

Two features need a free virtual audio cable: **Full control** and **Cleaned microphone**. Install **VB-CABLE** from [vb-audio.com/Cable](https://vb-audio.com/Cable/). It is separate software with its own license, and Audora never installs it for you. Installing it needs administrator rights and a restart.

## Build it yourself

See [Build from source](../README.md#build-from-source) in the README.

## Next steps

[Safety](SAFETY.md) · [Troubleshooting](TROUBLESHOOTING.md) · [Privacy](../PRIVACY.md)
