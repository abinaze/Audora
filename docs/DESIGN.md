# Audora design system

This page is the single place for how Audora looks and how it talks. The checks in
`tests/Audora.Tests/DesignSystemTests.cs` keep the files in step with it.

## Principles

1. **Calm first.** One clear thing to do on each screen. Advanced controls wait behind a quiet button.
2. **Honest.** Say what Audora does and what it cannot do. Never promise headphone-style noise cancelling.
3. **Safe.** Audora starts off and changes Windows audio only when you ask. Every change can be undone.
4. **Readable by everyone.** Text and controls pass the contrast numbers below, and every control works with the keyboard.
5. **Plain words.** Short sentences. One name for one idea.

## One word for one idea

| Say | Not |
| --- | --- |
| Audora on / Audora off | engine on / engine off |
| Play on this device | mirror, enable |
| Windows default | default device |
| Voice cleaner: Standard or Studio | engine (for the cleaner) |
| Noise removal for what you hear | noise removal (alone, on a device) |
| Microphone noise removal | noise removal (alone, on the microphone) |
| Full control | advanced processing |
| Virtual cable | driver, loopback |

## Colour

Colours live in `Themes/Dark.xaml` and `Themes/Light.xaml` and nowhere else. Both files define the same names.

| Name | Use |
| --- | --- |
| `BgBrush`, `SurfaceBrush`, `SurfaceAltBrush` | page, card, raised part of a card |
| `TextBrush`, `MutedBrush` | main text, supporting text |
| `AccentBrush` | filled primary parts, with `OnFillBrush` text |
| `AccentTextBrush` | purple used as text or an icon |
| `DangerFillBrush` | red fills such as the Mute button, with `OnFillBrush` text |
| `OkBrush`, `DangerBrush`, `WarnBrush` | green, red and amber text and icons |
| `TrackBrush` | slider track and switch track |
| `FocusRingBrush` | keyboard focus |

Rules, checked by tests: text 4.5 to 1 or better on every surface, sliders and focus rings 3 to 1 or better.

## Type

Four sizes for text and one for icons: **12** caption, **14** body, **16** lead, **22** page title, and **20** for icons.
Use semibold for emphasis. Never bold or italic.

## Shape

Five corner radii: **3** tracks, **10** controls, **12** tiles, **14** cards, **16** pills. They live in `Themes/Tokens.xaml`.

## Style files

`Dark` and `Light` (colour), `Tokens` (shape), `Brand` (logo and gradient), `Surfaces` (cards, scroll bars, tooltips, navigation),
`Buttons` (buttons and chips), `Inputs` (sliders, switches, search box).

## Still to do

Pressed and focus states on every control, a primary button style, a spacing scale, subtle motion, a clearer navigation rail,
a simpler device card and toolbar, and a shorter microphone page introduction.
