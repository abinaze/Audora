# Audora design system

How Audora looks and how it talks, in one place. The checks in `tests/Audora.Tests/DesignSystemTests.cs`
keep the style files in step with this page.

## Look

Audora is made of glass. A deep blue backdrop carries two soft glows, purple at the top left and blue at the bottom right.
In the dark theme, cards, the sidebar and the bars are dark blue glass, a little lighter than the window, with a light edge on top. The white text is slightly dimmed, which is easier on tired eyes.
Round shapes, large titles, one main action per screen. The light theme is see-through white over a pale backdrop.
The website wears the same two looks. It follows the visitor's system setting, has a sun or moon button to choose, and shows a dark or a light picture of each page to match.

## Principles

1. **Calm first.** One clear thing to do on each screen. Advanced controls wait behind a quiet button.
2. **Honest.** Say what Audora does and what it cannot do. Never promise headphone-style noise cancelling.
3. **Safe.** Audora starts off and changes Windows audio only when you ask. Every change can be undone.
4. **Readable by everyone.** Text and controls pass the contrast numbers below, and every control shows keyboard focus.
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

## Writing the words

Based on the Windows app writing guide and Nielsen Norman Group research on how people read screens.

1. **Say the least that works.** People scan. A label is one to three words. A hint under it is one short sentence.
2. **One short line on screen, the detail one hover away.** Put extra detail behind the small i button. Never hide the only copy of something important.
3. **Sentence case everywhere.** Capitalise the first word and names, nothing else. Buttons start with a verb: Turn on, Save, Restore.
4. **Full stop only on full sentences.** No full stop on labels, buttons or titles.
5. **Say it the way you would say it out loud.** Simple words, and no repeating the heading in the sentence under it.
6. **Say what failed and what to do next.** Never send people to a log.

Limits, checked by tests: a hint or label at most 20 words, a tooltip at most 30, an i button at most 45.

## Colour

Colours live in `Themes/Dark.xaml` and `Themes/Light.xaml`, both with the same names, and in `Themes/Brand.xaml` for the logo and gradients.

| Name | Use |
| --- | --- |
| `BackdropBrush`, `GlowPurpleBrush`, `GlowBlueBrush` | the window and the glows behind the glass |
| `SurfaceBrush`, `SurfaceAltBrush`, `GlassEdgeBrush` | glass, raised glass, and its light edge |
| `HoverBrush`, `PressedBrush` | buttons while the pointer is over or down |
| `TextBrush`, `MutedBrush` | main text, supporting text |
| `AccentBrush`, `AccentSoftBrush`, `AccentTextBrush` | the accent as a fill, as a tint, as text or an icon |
| `PrimaryGradientBrush` | the one main button, the switch when on, the chosen chip |
| `DangerFillBrush`, `OnFillBrush` | red fills, and white text on any fill |
| `OkBrush`, `DangerBrush`, `WarnBrush` | green, red and amber text and icons |
| `TrackBrush`, `FocusRingBrush` | slider and switch track, keyboard focus |

Rules, checked by tests over the plain backdrop and over its strongest glow: text 4.5 to 1 or better, sliders and focus rings 3 to 1 or better,
white text 4.5 to 1 or better on every filled button.

## Type

**12** caption, **14** body, **16** lead, **28** title, and **20** for icons. Semibold for emphasis, never bold or italic.
Use the styles from `Themes/Typography.xaml`: `TitleText` for the page title, `SubtitleText` for the line under it, `GroupLabel` above a group of cards,
`LeadText` for a card heading, `RowTitle` for the name of a row, `CaptionText` for its explanation and `ValueText` for a value on the right.

## Shape

Seven corner radii in `Themes/Tokens.xaml`: **3** tracks, **12** fields, **16** tiles, **24** cards, **100** round ends, **8** switches and **5** switch knobs.
Buttons, chips, switches and the search box are rounded rectangles, never ovals.

## Controls

`PrimaryButton` is the one main action on a screen. `AudoraButton` is the quiet glass button, `GhostButton` sits inside a glass bar,
`DangerButton` removes things. Switches, sliders and chips follow the same round, white-knob style. Controls draw no focus border: no dotted Windows box, and no blue ring after a click. A pressed control shrinks a little, and the chosen one is filled with the accent.
`SegmentButton` switches between two views of one page. `AudoraExpander` is a card that opens and closes; use it for the parts most people leave alone, such as Bluetooth and the advanced equalizer.

## Page layout

Every page has the same order: `TitleText`, one `SubtitleText` line, then groups. A group is a `GroupLabel` above one glass card. Rows inside a card have a `RowTitle`,
an optional `CaptionText`, the control on the right, and a `RowDivider` between rows. Pages that hold settings are one column, at most 920 wide. A page should fit a full-height window without scrolling.

## Style files

`Dark` and `Light` (colour), `Brand` (logo and gradients), `Tokens` (shape and shadow), `Typography` (text styles),
`Surfaces` (glass cards, scroll bars, tooltips, sidebar items), `Buttons`, `Inputs` (sliders, switch, search box, text field).

## Still to do

Motion (a switch knob that slides, a fade on hover), real window blur on Windows 11, a shorter microphone page introduction,
and a spacing scale.
