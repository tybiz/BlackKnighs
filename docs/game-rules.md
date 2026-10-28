# Black Knights – rules (current agreements)

Early assumptions, expected to change. Numeric values (cooldowns, HP, durations) are placeholders
in `content/`; balance is tuned in JSON without recompiling.

## Match
- 1v1. Each player picks a knight and has **their own deck**.
- A knight defines: HP, hand limit, damage multipliers, deck, passives and skills.
- The match ends when:
  - a player's HP drops to ≤ 0 → that player loses,
  - both would die in the same round → overshoot damage lands first: the player with the
    **bigger overshoot** dies and the other takes no damage; equal overshoot → **draw**
    (no rating change),
  - both players have an empty deck and hand → higher HP wins, equal HP → draw,
  - safety limit: round cap (`maxRounds`) → decided by HP,
  - a player forfeits (surrender, or ran out of reconnect time online) → the other wins;
    both in the same tick → draw.

## Time
- The simulation runs on fixed ticks (`tickRate`, 20/s by default). All JSON durations (ms) are
  converted to ticks (rounded up).
- Commands in the same tick execute in arrival order; that order is recorded in the log.

## Round
- Match start: each player draws `initialHandSize` (2) cards into their hand.
- From round 2, each player draws `cardsPerRound` (1) card at round start; with a full hand the
  card goes to the discard pile. Empty deck → nothing.
- A round lasts `roundDurationMs` (20–30 s) or until **both players really pass**.
- Actions: **draw**, **discard** (to the discard pile), **play to table**, **pass**, **skill**.
  - Every action except pass has its own cooldown and locks all actions for the animation time
    (`actionLockMs`). An action or skill may have a longer global cooldown (`globalCooldownMs`),
    but most don't.
  - After passing a player can't do anything. A pass is visible to the opponent and may protect
    against some skills (`blockedByOpponentPass`). Fake pass (skill): visible, but not real.
- After the round: damage is resolved, tables go to the discard piles, an intermission of
  `intermissionMs`, then the next round.

## Card values
- 2–10 by pips, J/Q/K = 10, Ace = 1 or 11 (always the most favourable).
- Table total: the highest possible ≤ 21, otherwise the smallest overshoot.
- Passives can change the set of values (e.g. Ace Knight: Ace = 1/2/10/11).
- **Decay:** from round `decay.startRound`, every card gets `+valuePerRound` for each further round
  (can be negative, minimum 0). The goal is to force overshoots.

## Damage (target 21, shared)
`o` = overshoot (total − 21).

| situation | A takes | B takes |
|---|---|---|
| both ≤ 21, A < B | B − A | 0 |
| A > 21, B ≤ 21 | 2·o(A) | A − B |
| both > 21 | o(A) | o(B) |

Examples: 23/21 → 4/2, 23/18 → 4/5, 23/25 → 2/4, 22/21 → 2/1, 22/0 → 2/22, 18/20 → 2/0.

Knight multipliers (percent, result rounded down):
- `damageDealtPercent` – comparison damage dealt to the opponent,
- `damageTakenPercent` – all damage received,
- `overshootDamagePercent` – damage for the knight's own overshoot.

## Visibility
| information | owner | opponent |
|---|---|---|
| HP, knight, discard pile card count | ✔ | ✔ |
| discard pile contents | ✘ (skills only) | ✘ |
| hand | ✔ | card count only |
| table | ✔ (+ total) | card count + cards revealed by skills |
| deck card count | ✔ | ✘ (has to be tracked manually) |
| cooldowns | ✔ | ✘ |
| pass | ✔ | visible pass |

## Knights (MVP)
- **Spyglass Knight** – standard deck, skill "Peek" (reveals a random card from the opponent's table, once per round, blocked by the opponent's pass).
- **Diamond Knight** – diamonds-only deck (2 copies), skill "Merge" (combines 2 hand cards into one with the summed value and puts it at a random position in the deck).
- **Ace Knight** – standard deck, passive: Ace = 1/2/10/11.
