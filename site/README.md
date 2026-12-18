# Audora website

A small static site: plain HTML, CSS and JavaScript. `bash scripts/build-site.sh` builds it into `_site/`. The **Website** workflow publishes it with GitHub Pages. Start it by hand from the Actions tab.

```bash
bash scripts/build-site.sh
bash scripts/preview-site.sh
```

## How it is built

- `index.html` is a template. The build puts the logo shapes (read from `assets/brand`) into it.
- The pages use no outside fonts or scripts. The only request the site makes is to GitHub's public API, for the latest release.
- The build also writes `404.html`, `robots.txt` and `sitemap.xml`, then checks the pages: no placeholder left, every `#link` has a target, nothing loads from another site, and the structured data is valid.

## Pictures

`assets/screenshots/` holds six pages in two looks: `devices.png`, `sound.png`, `groups.png`, `microphone.png`, `health.png` and `settings.png` (dark), and the same names with `-light` before `.png`. Each is 1600 pixels wide. The page shows the one that matches the visitor's system, and the sun or moon button in the header lets them choose. `devices` is the big picture in the first screen. Each of the next four tells one story: Devices, Sound, Voice and Health. Groups and Settings sit under "And the rest". Replace a file and build again. The build stops if one is missing.

## Light and dark

`style.css` holds the colours as variables. The dark look is the default, the light look follows the system setting, and `theme.js` lets the visitor choose by hand. The choice is kept in the browser's local storage, never in a cookie, and never sent anywhere. Each screenshot is two plain images, one dark and one light. The style sheet shows the one that fits the look, and the hidden one is lazy, so the browser does not download it.

## Download buttons

The buttons always point at the latest release (`Audora-Setup.exe` and `Audora-Portable.zip`).

## The site address

It comes from `SITE_URL` (default `https://abinaze.github.io/Audora`). Set it when the site is served from another address, for example `SITE_URL=https://example.com bash scripts/build-site.sh`.

## Preview

`bash scripts/preview-site.sh` builds the site for this computer and shows it at `http://localhost:8080`. It needs Node.js. Use it instead of opening the file, because the pages carry a content policy.

## Keep it honest

The feature cards carry a **Ready** or **Early** label. Change a label when a feature changes, so the site never promises more than the app does. The text stays short, in the same plain words as the app.
