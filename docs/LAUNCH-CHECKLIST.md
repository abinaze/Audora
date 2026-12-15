# Going public checklist

> **At a glance.** Use this when you decide to make the repository public. Work from top to bottom. Nothing here is rushed: go public only when the app, the website and the documents are all ready.

## Before you flip the switch

**The product**

- [ ] The [release candidate test](RELEASING.md#release-candidate-test) passed on a new Windows account.
- [ ] The screenshots in `assets/screenshots/` are retaken with a real volume (about 60%), nothing muted and nothing covering the window.
- [ ] The website looks right in dark, light and on a phone, and its maturity labels (**Ready** and **Early**) match what works.

**The repository**

- [ ] `LICENSE` is the one you want (PolyForm Noncommercial: free for personal use, commercial use needs permission).
- [ ] The [Git history](https://github.com/abinaze/Audora/commits/main) holds nothing private: no passwords, tokens or personal paths, and no email address you want to keep private. If an early commit shows an old email address, decide what to do about it first.
- [ ] `README.md`, `PRIVACY.md`, `SECURITY.md` and `docs/` say what you want them to.
- [ ] `THIRD-PARTY-NOTICES.md` matches the licence text of each project it lists.
- [ ] `bash scripts/studio.sh` passes, so `third-party/studio.sha256` still matches the DeepFilterNet files. The installer's `studio` folder holds the library, the model, `NOTICE` and both licence texts.
- [ ] Open Dependabot pull requests are reviewed, not merged blindly. Keep the `System.*` packages on the .NET 10 line and NAudio on 2.2.1.

**The installer**

- [ ] You decided about code signing. Without it, SmartScreen warns, and the website and README say so.

## Switch it on

- [ ] Settings → General → Danger Zone → **Change visibility → Make public**.
- [ ] Settings → General → Social preview → upload `assets/brand/social-preview.png`.
- [ ] Settings → Pages → Source: **GitHub Actions**, then run the **Website** workflow from the Actions tab.
- [ ] Settings → Code security → turn on **Private vulnerability reporting**.
- [ ] Settings → General → Features: Discussions on, Wikis off.
- [ ] Run `bash scripts/release.sh <new version>` to publish the first public release. The number must be higher than v0.1.0.
- [ ] Check the website's download buttons and the **Get the latest version** button in the app, and set the website address in the repository's **About** box.

## Later

- Code-sign the installer, to reduce the SmartScreen warning over time.
- Add Audora to winget so people can install it with one command.
