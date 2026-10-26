# Black Knights – zasady (stan ustaleń)

Wstępne założenia, będą się zmieniać. Wartości liczbowe (cooldowny, HP, czasy) to placeholdery
w `content/` – balans zmienia się w JSON bez kompilacji.

## Mecz
- 1v1, każdy gracz wybiera rycerza i ma **własną talię**.
- Rycerz określa: HP, limit ręki, mnożniki obrażeń, talię, pasywki i skille.
- Koniec meczu:
  - HP gracza ≤ 0 → przegrywa,
  - obaj zginęliby w tej samej rundzie → obrażenia z przekroczenia wchodzą pierwsze: ginie gracz
    z **większym przekroczeniem**, a drugi nie dostaje obrażeń; równe przekroczenie → **remis**
    (zero zmian rankingu),
  - obaj mają pustą talię i rękę → wygrywa ten z większym HP, równe HP → remis,
  - bezpiecznik: limit rund (`maxRounds`) → rozstrzygnięcie po HP.

## Czas
- Symulacja na stałych tickach (`tickRate`, domyślnie 20/s). Wszystkie czasy z JSON (ms) są
  przeliczane na ticki (zaokrąglenie w górę).
- Komendy w tym samym ticku wykonują się w kolejności dotarcia; kolejność trafia do logu.

## Runda
- Start meczu: każdy dobiera `initialHandSize` (2) kart na rękę.
- Od 2. rundy na starcie rundy każdy dobiera `cardsPerRound` (1) kartę; pełna ręka → karta idzie
  na stos odrzuconych. Pusta talia → nic.
- Runda trwa `roundDurationMs` (20–30 s) albo do momentu, gdy **obaj naprawdę spasują**.
- Akcje: **dobierz**, **odrzuć** (na stos odrzuconych), **zagraj na stół**, **spasuj**, **skill**.
  - Każda akcja (poza pasem) ma własny cooldown i blokuje wszystkie akcje na czas animacji
    (`actionLockMs`). Akcja lub skill może mieć dłuższy globalny cooldown (`globalCooldownMs`),
    ale większość go nie ma.
  - Po pasie gracz nie może nic robić. Pas jest widoczny dla przeciwnika i może chronić przed
    niektórymi skillami (`blockedByOpponentPass`). Fałszywy pas (skill) – widoczny, ale nie prawdziwy.
- Po rundzie: rozliczenie obrażeń, stoły trafiają na stosy odrzuconych, przerwa
  `intermissionMs`, kolejna runda.

## Wartości kart
- 2–10 wg oczek, J/Q/K = 10, As = 1 lub 11 (zawsze najkorzystniej).
- Suma stołu: największa możliwa ≤ 21, a jeśli się nie da – najmniejsze przekroczenie.
- Pasywki mogą zmieniać zbiór wartości (np. rycerz asów: As = 1/2/10/11).
- **Decay:** od rundy `decay.startRound` każda karta ma `+valuePerRound` za każdą kolejną rundę
  (może być ujemne, minimum 0). Cel jest wymuszenie przekroczeń.

## Obrażenia (cel 21, wspólny)
`o` = przekroczenie (suma − 21).

| sytuacja | dostaje A | dostaje B |
|---|---|---|
| obaj ≤ 21, A < B | B − A | 0 |
| A > 21, B ≤ 21 | 2·o(A) | A − B |
| obaj > 21 | o(A) | o(B) |

Przykłady: 23/21 → 4/2, 23/18 → 4/5, 23/25 → 2/4, 22/21 → 2/1, 22/0 → 2/22, 18/20 → 2/0.

Mnożniki rycerza (procenty, wynik zaokrąglany w dół):
- `damageDealtPercent` – obrażenia z porównania zadawane przeciwnikowi,
- `damageTakenPercent` – wszystkie obrażenia otrzymywane,
- `overshootDamagePercent` – obrażenia za własne przekroczenie.

## Widoczność
| informacja | właściciel | przeciwnik |
|---|---|---|
| HP, rycerz, liczba kart na stosie odrzuconych | ✔ | ✔ |
| zawartość stosu odrzuconych | ✘ (tylko skille) | ✘ |
| ręka | ✔ | tylko liczba kart |
| stół | ✔ (+ suma) | tylko liczba kart + karty odkryte skillem |
| liczba kart w talii | ✔ | ✘ (trzeba liczyć samemu) |
| cooldowny | ✔ | ✘ |
| pas | ✔ | widoczny pas |

## Rycerze (MVP)
- **Spyglass Knight** – standardowa talia, skill „Podgląd” (odkrywa losową kartę ze stołu przeciwnika, raz na rundę, blokowany pasem przeciwnika).
- **Diamentowy Rycerz** – talia z samych karo (2 kopie), skill „Złączenie” (łączy 2 karty z ręki w jedną o sumie wartości i wkłada ją w losowe miejsce talii).
- **Rycerz Asów** – standardowa talia, pasywka: As = 1/2/10/11.
