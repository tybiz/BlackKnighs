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
- From round 2, each player draws `cardsPerRound` (1) card into their hand at round start; with a full
  hand the card goes to the discard pile. Empty deck → nothing.
- A round lasts `roundDurationMs` (20–30 s) or until **both players really pass**.
- Actions: **draw** (into the hand, up to the hand limit), **discard** (to the discard pile),
  **play to table**, **pass**, **skill**.
  - **Discard has a long cooldown (7.5 s)**, so you can't cycle draw → discard to dig through the deck
    for good cards.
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

## Suit effects and armor
Every card on a player's table counts, also when busting. All effects of both tables apply at once
when the round resolves (`suitEffects` in the rules):

| suit | per card |
|---|---|
| ♦ diamonds | +1 armor for the owner |
| ♣ clubs | −2 armor for the opponent |
| ♠ spades | 1 damage to the opponent |
| ♥ hearts | heals the owner 1 HP (up to max HP) |

A merged card carries the suits of all cards it was made from (e.g. ♦+♠+♦: +2 armor and 1 damage).

Order: armor = max(0, armor + own ♦ − opponent's ♣) → damage (table + ♠, after multipliers) is absorbed
by armor first → HP = min(max HP, HP − rest + ♥). Armor left over carries to the next round.
Armor shows as a grey `+N` next to HP and is visible to both players.

## Decks
`suitShares` sets per suit what share (0–100 %) of its 12 non-ace cards a deck holds; cards are cut from the
top (K, Q, J, 10…) and the ace always stays. E.g. 50 % = A, 2–7; 25 % = A, 2–4. `copies` repeats the whole deck.

## Visibility
| information | owner | opponent |
|---|---|---|
| HP, armor, knight, discard pile card count | ✔ | ✔ |
| discard pile contents | ✘ (skills only) | ✘ |
| hand | ✔ | card count only |
| table | ✔ (+ total) | card count + cards revealed by skills |
| deck card count | ✔ | ✘ (has to be tracked manually) |
| cooldowns | ✔ | ✘ |
| pass | ✔ | visible pass |

## Knights (MVP)
- **Spyglass Knight** – 30 HP, deck ♠ 100 %, ♣ 100 %, ♥ 25 % (30 cards), skill "Peek" (reveals a random card from the opponent's table, once per round, blocked by the opponent's pass).
- **Diamond Knight** – 30 HP, deck ♦ 100 %, ♠ 50 %, 2 copies (40 cards), skill "Merge" (combines any 2 hand cards into one with every summed value and puts it at a random position in the deck; the merged card keeps the suits of both cards and applies all their effects).
- **Ace Knight** – 25 HP, full deck (52 cards), passives: Ace = 1/2/10/11; 10, J, Q, K may also count as 9.
