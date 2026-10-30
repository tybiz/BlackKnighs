# Art for the first test build

Everything needed to **play a full match against a bot** (`LocalMatch`) with real graphics instead of
placeholders. Menus, the Diablo-style character select, VFX and the campaign come later
(see [art-direction.md](art-direction.md)).

## Rules for every file

- **PNG**, no compression artifacts, transparent background unless noted.
- Drawn at the **base resolution 640×360**; never scaled by non-integer factors.
- Only colours from the palette below (keeps the black-and-white look consistent).
- File and folder names: `snake_case`. Knight, enemy and skill files use the **ids from `content/`**
  (e.g. `knights/spyglass/`, `skills/peek.png`), so the game finds art straight from the JSON.
- Several frames of one animation go side by side in one horizontal strip (`*_strip.png`), equal frame width.
- 9-slice images (buttons, panels): keep the corners within the stated margin; the middle is stretched.

## Palette

`black-knights/assets/palette/palette.gpl` (GIMP/Aseprite palette) + `palette.png` (one pixel per colour).
Suggested starting values, adjust freely:

| Name | Hex | Use |
|---|---|---|
| black | `#000000` | Outlines, text, card backs |
| white | `#FFFFFF` | Card frames, light UI |
| stone | `#6B6B73` | Dark grey: table, shadows on light parts |
| ash | `#A9A9B0` | Light grey: details, disabled UI |
| blood | `#B3202A` | Hearts, diamonds, health |
| diamond | `#3FA0D9` | Diamond Knight's merged cards and Merge skill |
| ember | `#E8892B` | Fire, highlights, timers running out |
| gold | `#D9B44A` | Selection, ready skills, the Ace Knight |

## File list

✱ = required for the test build, ○ = nice to have.

### Cards — `assets/cards/` (card size **48×64**)

| | File | Size | Notes |
|---|---|---|---|
| ✱ | `card_front.png` | 48×64 | Empty card face with frame; rank and suit are drawn on top by the game. |
| ✱ | `card_front_merged.png` | 48×64 | Diamond Knight's merged card (diamond-blue frame, no rank). |
| ✱ | `card_back.png` | 48×64 | Default back (opponent's hand and table). |
| ○ | `backs/<knightId>.png` | 48×64 | Back with the knight's coat of arms, e.g. `backs/diamond.png`. Falls back to `card_back.png`. |
| ✱ | `suits/clubs.png`, `diamonds.png`, `hearts.png`, `spades.png` | 9×9 | Small suit symbols (corners). Hearts/diamonds in blood red. |
| ○ | `suits_large/<suit>.png` | 17×17 | Big symbol in the card centre. |
| ✱ | `overlay_selected.png` | 52×68 | Outline around a selected/hovered card (2 px larger on each side). |
| ✱ | `overlay_revealed.png` | 9×9 | Eye marker on opponent cards revealed by Peek. |
| ✱ | `overlay_disabled.png` | 48×64 | Darkening/dither over cards that can't be played right now. |

Ranks (A, 2–10, J, Q, K) and values like `6/16` are rendered with the UI font, so no rank images are needed.

### Table — `assets/table/`

| | File | Size | Notes |
|---|---|---|---|
| ✱ | `table.png` | 640×360 | Background, opaque. Your side at the bottom, opponent at the top. |
| ✱ | `deck.png` | 52×70 | Stack of card backs (draw pile). |
| ✱ | `discard.png` | 52×70 | Discard pile (only a stack + count is shown). |
| ○ | `zone_table.png` | 9-slice, margin 4 | Frame of the play area where cards land. |

### UI — `assets/ui/`

| | File | Size | Notes |
|---|---|---|---|
| ✱ | `button.png` | 9-slice, margin 4 (e.g. 24×16) | Normal state with the hard 1–2 px drop shadow. |
| ✱ | `button_hover.png` | same | |
| ✱ | `button_pressed.png` | same | Face moved onto the shadow. |
| ✱ | `button_disabled.png` | same | ash grey. |
| ✱ | `panel.png` | 9-slice, margin 6 | Generic framed panel (result screen, tooltips). |
| ○ | `ornament_corner.png` | 16×16 | Floral corner, mirrored by the game for all four corners. |
| ✱ | `ornament_vertical.png` | 8 × any height | Vertical ornament between the side columns and the table, tiled vertically (mirrored on the right). Placeholder vine in the repo. |
| ✱ | `hp_frame.png`, `hp_fill.png` | 96×8 | Health bar frame and red fill (fill is cropped by the game). |
| ✱ | `cooldown_overlay.png` | 16×16 | Radial fill over action/skill icons (used as `TextureProgressBar` progress). |
| ✱ | `timer_frame.png` | 48×16 | Frame of the round timer. |
| ✱ | `icons/draw.png`, `discard.png`, `play.png`, `pass.png`, `forfeit.png` | 16×16 | Action button icons. |
| ✱ | `icons/passed_flag.png` | 16×16 | Shown on a player who passed. |
| ○ | `icons/decay.png` | 16×16 | Next to the "+1 card value" decay indicator. |

### Knights and enemies — `assets/knights/<id>/`, `assets/enemies/<id>/`

Ids from `content/knights/*.json` (`spyglass`, `diamond`, `ace`) and `content/enemies/*.json` (`goblin`).

| | File | Size | Notes |
|---|---|---|---|
| ✱ | `portrait.png` | 64×64 | Square, above the player panel (both players) and on the result screen. |
| ✱ | `crest.png` | 32×32 | Coat of arms. Not needed for enemies. |
| ○ | `idle_strip.png` | 4 × 48×64 | Idle animation, 4 frames. |
| ○ | `hit_strip.png` | 3 × 48×64 | Taking damage. |

### Skills and passives — `assets/skills/`

| | File | Size | Notes |
|---|---|---|---|
| ✱ | `peek.png` | 16×16 | Skill id `peek` (Spyglass Knight). |
| ✱ | `merge.png` | 16×16 | Skill id `merge` (Diamond Knight). |
| ✱ | `passive_ace_values.png` | 16×16 | Passive effect `AceValues` (Ace Knight); passives have no id, so the file uses the effect name. |
| ✱ | `passive_extra_value.png` | 16×16 | Passive effect `ExtraValue` (Ace Knight: tens as 9). |

### Fonts — `assets/fonts/`

| | File | Notes |
|---|---|---|
| ✱ | `ui.ttf` | Plain pixel font for numbers, ranks, timers. Must be readable at 8–9 px. |
| ✱ | `title.ttf` | Gothic / blackletter pixel font for names and headings. |
| ✱ | `LICENSE-<font>.txt` | License of each font (must allow commercial use: SIL OFL, CC0 or similar). |

### Other

| | File | Notes |
|---|---|---|
| ○ | `assets/icon.png` (256×256) | App icon, replaces `icon.svg`. |
| ○ | `assets/sfx/` | Card draw/play/discard, pass, hit, win, lose (not art, but needed to feel the game). |

## Directory structure

```text
black-knights/
├── assets/
│   ├── palette/        palette.gpl, palette.png
│   ├── fonts/          ui.ttf, title.ttf, LICENSE-*.txt
│   ├── cards/          card_front.png, card_front_merged.png, card_back.png, overlay_*.png
│   │   ├── backs/      <knightId>.png
│   │   ├── suits/      clubs.png, diamonds.png, hearts.png, spades.png
│   │   └── suits_large/
│   ├── table/          table.png, deck.png, discard.png
│   ├── ui/             button*.png, panel.png, hp_*.png, cooldown_overlay.png, timer_frame.png
│   │   └── icons/      draw.png, discard.png, play.png, pass.png, forfeit.png, passed_flag.png
│   ├── knights/
│   │   ├── spyglass/   portrait.png, crest.png
│   │   ├── diamond/
│   │   └── ace/
│   ├── enemies/
│   │   └── goblin/     portrait.png
│   ├── skills/         peek.png, merge.png, passive_ace_values.png
│   └── sfx/
└── content/            ← generated: copied from ../content on every build, don't edit here
```

The folders already exist (with `.gitkeep`). Paths are also available in code through `AssetPaths`
(`black-knights/scripts/Presentation/AssetPaths.cs`), e.g. `AssetPaths.Portrait("goblin")` resolves to
`res://assets/enemies/goblin/portrait.png`.

## Content in Godot

- `content/` at the repository root is the **only** place to edit rules, knights, enemies and bots.
- Every build of the Godot project copies it to `black-knights/content/` (git-ignored), so it's available
  as `res://content/...` in the editor and in exports.
- Load it with `ContentCatalog.Load(new GodotContentSource())`: the catalog (rules, knights, enemies, bots,
  validation) is Core logic; `GodotContentSource` (`black-knights/scripts/Platform/`) only reads the files.
- When exporting, make sure the JSON files are included: Project → Export → Resources →
  "Filters to export non-resource files": `content/*`.
