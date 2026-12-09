# Art prompts for ChatGPT

Paste the **style brief** first, then one sprite prompt at a time. Attach the matching mock from
`Assets/Art/UI/` so it can see the shape and size.

ChatGPT makes images at 1024x1024, 1024x1536 or 1536x1024 only. Each prompt names the closest
one. The game needs the exact size in the table, so the result has to be resized and cropped
afterwards, then saved over the mock with the same file name.

## Style brief (send first)

> I'm making art for a casual mobile puzzle game where you drop colourful jelly blocks onto a
> board. Style: bright, glossy, chunky casual-mobile UI, soft bevels, a gentle top highlight,
> rounded corners, slight drop shadow. Dark navy theme. Use this palette:
> background #262633, panels #38364F, panel edges #4A4766, accent blue #2B8CFA, red #FF4A2E,
> green #6BF21C, yellow #FCDE26, purple #A34DFA, orange #FF8F1A. Text on buttons will be added by
> the game, so **draw no text, letters or numbers** on anything. Unless I say otherwise, use a
> **transparent background** and fill the canvas edge to edge with the object (no empty margin),
> because the game shows each image at its exact size. Keep every image in this same style.

## Sprite prompts

| File | Final size | Ask ChatGPT for | Prompt |
|---|---|---|---|
| `SplashBackground.png` | 1080x1920 | 1024x1536, no transparency | Full-screen portrait background for the loading screen: dark navy (#262633) with soft, out-of-focus glossy jelly cubes in the game colours floating near the edges and corners, calm and dark in the middle where the logo and loading bar go. |
| `MenuBackground.png` | 1080x1920 | 1024x1536, no transparency | Full-screen portrait background for the main menu, same world as the loading screen: dark navy, subtle rounded-tile pattern, a few soft glossy jelly cubes around the edges, darker and quiet in the middle. |
| `LevelPathPanel.png` | 640x940 | 1024x1536 | A tall rounded panel (corner radius about 6% of width), fill #38364F with a slightly lighter 4 px edge #4A4766 and a soft inner shadow. Plain inside: level buttons sit on top of it. |
| `LevelNode.png` | 200x200 | 1024x1024 | A square level button, rounded corners, glossy light cream face with a soft bevel and a thicker darker bottom edge, like a chunky candy button. Plain face: the level number is drawn on top. |
| `PlayButton.png` | 640x200 | 1536x1024 | A wide pill-shaped play button, glossy green (#6BF21C to a deeper green), thick darker bottom lip, white top highlight. Plain face: the label is drawn on top. |
| `HintButton.png` | 640x200 | 1536x1024 | Same chunky pill as the play button (orange rim, thick darker bottom lip, white top highlight) with a glossy purple (#A34DFA) face and a small white lightbulb on the left. Rest of the face plain. |
| `FreshTrayButton.png` | 640x200 | 1536x1024 | Same chunky pill as the play button with a glossy blue (#2B8CFA) face and two small white circular arrows (refresh) on the left. Rest of the face plain. |
| `SettingsButton.png` | 220x110 | 1536x1024 | A small rounded rectangle button, glossy panel colour #38364F with a lighter edge and a small white gear icon on the left half. Right half plain. |
| `BackButton.png` | 220x110 | 1536x1024 | Same button style as the settings button, with a small white left-pointing arrow on the left half. Right half plain. |
| `LoadingBarFrame.png` | 900x90 | 1536x1024 | A long thin rounded loading-bar track (about 10:1), dark inset #1E1D2F with a lighter rim #4A4766. Empty inside. |
| `LoadingBarFill.png` | 880x70 | 1536x1024 | The loading bar's fill: a long thin rounded bar (about 12:1), glossy **white to light grey** (the game tints it blue), with a top highlight stripe. |
| `ResultBannerWin.png` | 900x220 | 1536x1024 | A celebratory ribbon banner, glossy yellow-gold with darker folded ribbon ends, a few small sparkles. Plain centre: the title is drawn on top. |
| `ResultBannerLose.png` | 900x220 | 1536x1024 | The same ribbon banner shape in muted blue-grey, no sparkles. Plain centre. |
| `ResultMascotWin.png` | 560x560 | 1024x1024 | A cute happy glossy jelly cube character with a simple face, cheering, little sparkles around it. Original character, centred. |
| `ResultMascotLose.png` | 560x560 | 1024x1024 | The same jelly cube character looking sad and a bit squished, a small sweat drop. Centred. |
| `ResultPrimaryButton.png` | 560x180 | 1536x1024 | Big glossy pill button in blue #2B8CFA with a darker bottom lip and a white top highlight. Plain face. |
| `ResultMenuButton.png` | 380x130 | 1536x1024 | Smaller pill button, glossy panel colour #38364F with a lighter rim. Plain face. |
| `SettingsCard.png` | 860x1000 | 1024x1024 | A rounded popup card: fill #38364F, 6 px lighter rim #4A4766, soft shadow, a slightly darker header strip across the top 15%. Plain inside. |
| `SettingsToggle.png` | 240x120 | 1536x1024 | A pill-shaped switch body, glossy **white to light grey** (the game tints it green or grey), soft bevel. Plain face. |
| `SettingsCloseButton.png` | 440x150 | 1536x1024 | A pill button, glossy red #FF4A2E with a darker bottom lip. Plain face. |

## After generating

- **Crop and resize:** crop away any empty margin, then resize to the final size. If you send me
  the files, I can crop, resize and drop them in.
- **Tinted sprites:** `LoadingBarFill` and `SettingsToggle` must stay white or grey, because the
  game tints them. For full-colour art, set the tint to white: the bar fill's Image colour in
  `BootScene`, and On/Off colours on `SettingsPanel.prefab`.
- **Text:** the game draws all button text, which is dark brown by default. On dark or
  saturated buttons, change the text colour to white in the scene or prefab.
