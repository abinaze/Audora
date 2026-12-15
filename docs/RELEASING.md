# Making a release

> **At a glance.** For maintainers. A release builds the installer and the portable zip on your computer for testing, then GitHub builds and publishes the real ones from a version tag. Every release gets a new, higher version number.

## One time

Install [Inno Setup 6](https://jrsoftware.org/isinfo.php) to build the installer on your own computer: `winget install --id JRSoftware.InnoSetup -e`. The packaging script finds it in the usual places, including a per-user install. GitHub installs it itself when it builds a release.

Inno Setup 6.6 or newer also gives the installer a dark look. Older versions work and use the normal look.

## Try the build on your computer

1. Quit Audora first (right-click its tray icon, **Quit Audora**), or the build cannot replace its files.
2. Run `bash scripts/package.sh`. It runs the tests, then creates three files in `artifacts/`.
3. Add `SKIP_VALIDATE=1` in front to skip the tests when you only want to check the installer: `SKIP_VALIDATE=1 bash scripts/package.sh`.

| File | What it is |
| --- | --- |
| `Audora-Setup.exe` | The installer |
| `Audora-Portable.zip` | Unzip anywhere and run `Audora.exe` |
| `SHA256SUMS.txt` | Checksums, so people can check the files |

Install it and run it before every release.

## Release candidate test

Do this on a new Windows account, with the build from `bash scripts/package.sh`.

| Check | What you should see |
| --- | --- |
| Installing | SmartScreen warns, because the installer is not signed yet. Choose **More info**, then **Run anyway** |
| First start | Audora starts **off** and changes nothing in Windows |
| Turn on | Turning Audora on plays on the devices you pick. **Restore Windows audio** asks before it changes anything |
| Mute, then Quit | Windows is unmuted afterwards |
| Close the window | Audora keeps running in the tray, if that setting is on |
| Health | The scan and Sound Check run |
| Start with Windows | The startup entry points at the installed copy |
| Files | `LICENSE.txt`, `THIRD-PARTY-NOTICES.txt`, the `studio` folder and `AudoraGuard.exe` are in the install folder |
| Portable zip | Unzip it somewhere else and run it |
| Upgrade | Installing a newer version over an older one asks the running Audora to quit, keeps your settings and starts the new one |
| Cleaned microphone | With a virtual cable installed, the default microphone is taken and given back from an installed copy. The install folder cannot be written to, so this checks the guard program |
| Uninstall | Removes the startup entry and the folder. The question about deleting settings is **No** by default |

## Publish a release

1. Put what changed under `## [Unreleased]` in `CHANGELOG.md`.
2. Update the version in `Directory.Build.props`, the README and this guide if they name it.
3. Run `bash scripts/release.sh 1.0.0`, with your new number. It runs the tests, sets the version, dates the changelog entry, creates the tag and asks before pushing.
4. GitHub builds and publishes the files. Watch it in the **Actions** tab. The website's download buttons follow the newest release.
5. Open the release page and check the files and their checksums.

The release notes are the changelog section for that version, followed by the download list.

## Versions

Audora uses [semantic versioning](https://semver.org): `MAJOR.MINOR.PATCH`. While the major number is 0 the app is still young and things may change.

## Old versions stay as they are

Every release is a new version number. A released version is never replaced or tagged again. `scripts/release.sh` refuses a number that is not higher than the newest tag, and GitHub refuses a second release for the same tag. Installing a newer Audora over an older one updates it and keeps your settings.
