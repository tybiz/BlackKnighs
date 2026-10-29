# Art direction

Retro **pixel art**, 2D, mostly black and white with a few functional colours. Simple, but "fancy" enough
to feel knightly: heraldry, gothic lettering, floral ornaments.

## Technical base

- Base resolution **640×360**, integer-scaled (×3 = 1080p, ×4 = 1440p, ×6 = 4K).
- Godot: stretch mode `viewport`, `nearest` texture filtering, pixel snap.
- Cards about **48×64 px**; numbers must be readable at a glance (real-time game).

## Palette

| Colour | Use |
|---|---|
| Black `#000000`, white `#FFFFFF` | Everything by default |
| 1–2 greys | Table, panels, details, dithering |
| Red | Hearts, diamonds, health |
| Diamond blue | Merged cards of the Diamond Knight |
| Warm fire tones | Torches and fire in backgrounds |
| Per-skill accents | Skill icons and their effects |

Shading with **dithering**, no gradients.

## UI

- Buttons: hard **1–2 px drop shadow** (down-right, no blur); pressed state moves onto the shadow.
- Frames: thin double lines, **floral ornaments** in corners and dividers, banners/scrolls for panels.
- Fonts: a **gothic / blackletter pixel font** for titles and names; a plain, very readable pixel font for
  numbers and timers. Commercial-use license required (SIL OFL, CC0 or explicit commercial license).

## Knights

- Each knight has a **coat of arms** (spyglass, diamond, ace…), reused on card backs, banners and portraits.
- In-match sprite: idle, hit, overshoot, win, lose.

## Character select (Diablo 2 style)

Dark hall with an animated fire/torches; knights stand in a semicircle as silhouettes; the selected knight
steps into the light (lit sprite variant), with name, coat of arms, skills and a short description.

## Asset checklist (MVP first)

1. Card template, suit symbols, rank glyphs, card backs (one per custom deck), merged-card variant.
2. Table with hand/table/deck/discard zones, HP bars, timer, cooldown radials, pass indicator, buttons.
3. Coats of arms, knight portraits, skill icons, logo, fonts.
4. Character select hall (fire, silhouettes, lit variants).
5. Rank emblems: Copper, Bronze, Silver, Iron, Steel, Black.
6. VFX: draw/play/discard, merge, peek reveal, round resolution, damage numbers, bust, win/lose.
7. Campaign: dialogue box with portrait, enemy sprites (goblin, beasts, undead, Black Knight, dragon), Black Sword.
