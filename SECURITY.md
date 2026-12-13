# Security policy

> **At a glance.** Report problems privately through GitHub. Only the latest release gets security fixes.

## Report a vulnerability

Please **do not** open a public issue for a security problem.

1. Open the **Security** tab of this repository.
2. Choose **Report a vulnerability**.
3. Tell us what you found, how to reproduce it and which version you used.

We aim to reply within a week and to fix confirmed problems as quickly as we can. We credit you in the release notes if you like.

## Supported versions

Only the latest release.

## What Audora does on your computer

- It copies your default output's sound, in memory, to play it on other devices. It never saves audio or sends it anywhere.
- If you turn on the cleaned microphone, it listens to the microphone you chose while it is on. See [Privacy](PRIVACY.md).
- It does not connect to the internet, and has no accounts or telemetry.
- It changes Windows audio only when you ask. See [Safety](docs/SAFETY.md).
- It starts a small helper, `AudoraGuard.exe`, only while it holds your default microphone.

## Checking a download

Every release has a `SHA256SUMS.txt` file. The installer is not code-signed yet. See [Install](docs/INSTALL.md#check-your-download-optional).
