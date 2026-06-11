# StudyDuck — Asset Placeholders

All asset folders below require art files before shipping.
The game runs without them (all UI is code-built with emoji fallbacks).

## Required Assets

### `assets/icons/`
- `duck_icon.png` — 256×256 app icon (duck face)
- `duck_icon_512.png` — 512×512 for stores

### `assets/ducks/`
Duck sprite sheets (AnimatedSprite2D) per stage:
- `duck_baby.png` + `duck_baby.json`
- `duck_young.png`
- `duck_teen.png`
- `duck_adult.png`
- `duck_legendary.png`

Each sheet should have frames for:
- `idle` (4 frames, loop)
- `happy` (8 frames, once)
- `sleeping` (4 frames, loop)
- `studying` (6 frames, loop)
- `level_up` (12 frames, once)

Recommended size: 128×128px per frame, 4 columns.

### `assets/sounds/`

| File | Description |
|---|---|
| `click.wav` | Short soft click (UI button) |
| `success.wav` | Warm chime (session complete) |
| `level_up.wav` | Celebratory fanfare (duck evolves) |
| `duck_happy.wav` | Quack sound (duck interaction) |
| `duck_quack.wav` | Standard quack |
| `timer_tick.wav` | Soft tick (every minute) |
| `complete.wav` | Longer success sound |
| `error.wav` | Soft error ding |
| `music_ambient.ogg` | Looping cozy background music |
| `music_study.ogg` | Focus music for study sessions |
| `music_celebrate.ogg` | Short celebration jingle |

### `assets/animations/`
- `confetti.png` — Particle sprite sheet for level-up effect
- `sparkle.png` — XP gain sparkle particle

### `assets/ui/`
- `card_bg.png` — Optional: textured card background
- `progress_fill.png` — Optional: textured XP bar fill

## Free Resource Recommendations
- **Sounds**: [Freesound.org](https://freesound.org) (CC0 license)
- **Music**: [OpenGameArt.org](https://opengameart.org) (CC0/CC-BY)
- **Duck Sprites**: Commission or use [itch.io asset packs](https://itch.io/game-assets)
- **Icons**: [Kenney.nl](https://kenney.nl/assets) (CC0)

## Quick Start (Emoji Mode)
The app ships fully functional using emoji as duck visuals.
No art assets are required to run and test the full MVP.
