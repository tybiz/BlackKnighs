# Campaign (offline, against bots)

Status: **bots and the offline match host exist in Core; the campaign itself (chapters, map, lore, saves)
is not implemented yet and must be done before release.**

## Decisions

- Short, simple story; lore in small doses (intro text, 1–2 lines before/after duels, a few lore stops).
- **All knights are unlocked from the start** — online and in the campaign. No unlocks.
- The player picks their knight at the start of the campaign.
- **Progress is saved locally** (Godot `user://`), no server involved; the campaign works offline.
- Opponents are bots of **every knight class** plus campaign-only enemies (beasts, undead, bosses).

## Story outline

1. **The tournament** – knights of all orders duel for the right to ride to the Black Castle.
   Opponents: bots of every playable knight.
2. **The road** – the journey to the Black Castle; beasts on the way (goblins and worse).
3. **The Black Castle** – undead garrison.
4. **The Black Knight** – boss duel.
5. **The dragon** – final boss guarding the Black Sword.
6. **The Black Sword** – retrieved; the campaign ends.

Duels can vary through content only: opponent HP, special decks, shorter rounds, faster decay, a different
target, boss-only skills.

## Content layout

| Folder | Contents | Used by |
|---|---|---|
| `content/knights/` | Playable knights | Server and clients |
| `content/enemies/` | Campaign-only opponents (e.g. `goblin`) — same JSON format as knights | Clients only |
| `content/bots/` | Bot profiles: which character, reaction time, play style | Clients only |
| `content/campaign/` | Chapters, duels, lore text — **to do** | Clients only |

## Bots

A bot only sees the same `MatchView` a player sees, so it can't cheat, and its decisions come from its own
seeded RNG, so a local match is replayable like an online one. Profile fields (`content/bots/*.json`):

| Field | Meaning |
|---|---|
| `knight` | Knight or enemy id the bot plays. |
| `reactionMs.min` / `max` | Pause before each action, picked randomly in this range. |
| `standMargin` | Passes once the table total is within this distance of the target (4 → stands at 17 of 21). |
| `mistakePercent` | Chance that an action is a random one instead of the sensible one. |
| `skillPercent` | Chance to use a skill when it would help. |

Skill logic is built in per effect (`PeekOpponentTable`, `MergeCards`); bots ignore skills they don't know.

Offline matches run through `LocalMatch` (Core): `Submit(command)` for the player, `Advance(elapsed)` every
frame, which returns the player's view, events and rejections — the same shapes the server sends.
