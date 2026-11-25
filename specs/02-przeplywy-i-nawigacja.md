# Przepływy użytkownika i nawigacja

Gotowe grafiki można także oglądać i drukować na stronie [diagramy.html](diagramy.html), bez dodatkowych narzędzi.

Numery S01–S16 odpowiadają katalogowi ekranów specyfikacji i makietom. W diagramach przepływu romb oznacza decyzję, prostokąt czynność, a zaokrąglony węzeł początek/koniec. Diagram nawigacji opisuje widoki, nie operacje serwera.

## 1. Szybka gra offline

![Szybka gra offline](diagramy/01-szybka-gra.svg)

<details>
<summary>Źródło Mermaid — do edycji</summary>

```mermaid
flowchart TD
    A([Uruchomienie]) --> B[Załaduj dane gry — S01]
    B --> C{Dane poprawne?}
    C -->|Nie| ERR[Komunikat błędu i ponowienie lub zamknięcie]
    ERR --> B
    C -->|Tak| D[Menu — wybierz Quick match — S02]
    D --> E[Wybierz rycerza — S03]
    E --> F[Wybierz bota — S04]
    F --> G[Rozegraj mecz — S06]
    G --> H{Mecz zakończony?}
    H -->|Nie| G
    H -->|Tak| I[Zobacz wynik — S08]
    I --> J{Następna akcja?}
    J -->|Play again| G
    J -->|Leave| K([Menu — S02])
```

</details>

Back z wyboru bota wraca do wyboru rycerza, z wyboru rycerza do menu. Esc w meczu otwiera nakładkę S07 i zatrzymuje wyłącznie sesję lokalną. Tryb nie wymaga połączenia ani konta.

## 2. Konto i rozgrywka online

![Konto i rozgrywka online](diagramy/02-konto-i-online.svg)

<details>
<summary>Źródło Mermaid — do edycji</summary>

```mermaid
flowchart TD
    A([Online w menu — S02]) --> B{Aktywna sesja konta?}
    B -->|Tak| L[Lobby — S14]
    B -->|Nie| C[Log in — S11]
    C --> D{Ma konto?}
    D -->|Nie| E[Register — S12]
    E --> F{Formularz i rejestracja poprawne?}
    F -->|Nie| E
    F -->|Tak| G[Wprowadź kod z emaila — S13]
    G --> H{Kod poprawny?}
    H -->|Nie lub wygasł| RES[Popraw kod lub wyślij ponownie]
    RES --> G
    H -->|Tak — konto zalogowane| L
    D -->|Tak| I[Wyślij dane logowania]
    I --> J{Odpowiedź serwera}
    J -->|Błędne dane lub błąd sieci| C
    J -->|Email niepotwierdzony| G
    J -->|Sukces| L
    L --> K[Wybierz rycerza i Ranked lub Casual]
    K --> Q[Oczekiwanie — S15]
    Q --> T{Zdarzenie}
    T -->|Cancel| L
    T -->|Utrata sieci| X[Pokaż błąd i odtwórz stan po połączeniu]
    X --> L
    T -->|MatchFound| M[Mecz — S06]
    M --> N[Wynik serwera — S08]
    N --> L
```

</details>

Brak odpowiedzi i błędy nie mogą pozostawiać przycisku trwale zablokowanego. Podczas wysyłania formularz pozostaje widoczny. Cancel i równoczesne znalezienie meczu rozstrzyga serwer: jeżeli gracz jest już w meczu, aplikacja otwiera ten mecz.

## 3. Prywatny pojedynek

![Prywatny pojedynek](diagramy/03-prywatny-pojedynek.svg)

<details>
<summary>Źródło Mermaid — do edycji</summary>

```mermaid
flowchart TD
    A([Lobby — S14]) --> B{Utwórz czy dołącz?}
    B -->|Utwórz| C[Wybierz rycerza i Create private match]
    C --> D[Wyświetl i skopiuj kod — wariant S15]
    D --> E{Zdarzenie}
    E -->|Cancel| A
    E -->|Kod wygasł| F[Pokaż wygaśnięcie i pozwól utworzyć nowy]
    F --> A
    E -->|Dołączył przeciwnik| M[Mecz — S06]
    B -->|Dołącz| G[Wybierz rycerza, wpisz kod i Join]
    G --> H{Weryfikacja serwera}
    H -->|Kod zły, własny lub nieaktywny| ERR[Komunikat w lobby]
    ERR --> G
    H -->|Sukces — MatchFound| M
    M --> R[Wynik — S08]
    R --> A
```

</details>

Kod: sześć znaków, ważny 10 minut, jednokrotny. Nie tworzy się dodatkowej kolejki rankingowej podczas oczekiwania prywatnego.

## 4. Kampania i zapis postępu

![Kampania i zapis postępu](diagramy/04-kampania.svg)

<details>
<summary>Źródło Mermaid — do edycji</summary>

```mermaid
flowchart TD
    A([Campaign — S02]) --> B[Odczytaj lokalny postęp]
    B --> C{Pozostał niewygrany etap?}
    C -->|Nie| Z[Komunikat ukończenia w menu]
    Z --> ZD{Powtórzyć ostatni etap?}
    ZD -->|Nie| END([Menu])
    ZD -->|Tak| E[Wybierz rycerza — S03]
    C -->|Tak| D[Wybierz pierwszy niewygrany etap]
    D --> E
    E --> F[Czytaj fabułę — S05]
    F --> G{Akcja}
    G -->|Continue| F
    G -->|Back| P[Poprzednia strona lub menu]
    G -->|Fight| H[Mecz z botem etapu — S06]
    H --> I{Rezultat}
    I -->|Wygrana| J[Zapisz ID ukończonego etapu]
    J --> SAV{Zapis udany?}
    SAV -->|Nie| FAIL[Komunikat i ponowienie zapisu]
    FAIL --> J
    SAV -->|Tak| R[Wynik — S08]
    I -->|Porażka lub remis| R
    R --> AGAIN{Akcja}
    AGAIN -->|Play again| H
    AGAIN -->|Leave| END
```

</details>

Po powrocie do menu ponowne Campaign wybiera kolejny niewygrany etap. Zapis obejmuje zaliczone etapy. Stan ukończenia oraz obsługa błędu zapisu są częścią ścieżki użytkownika.

## 5. Akcje, pauza i utrata połączenia

![Akcje, pauza i utrata połączenia](diagramy/05-akcje-i-polaczenie.svg)

<details>
<summary>Źródło Mermaid — do edycji</summary>

```mermaid
flowchart TD
    A([Mecz — S06]) --> B{Akcja gracza lub zdarzenie}
    B -->|Dobierz, zagraj, odrzuć, skill, pas| C[Wyślij komendę sesji]
    C --> D{Komenda zaakceptowana?}
    D -->|Nie| E[Pokaż przyczynę, bez zmiany kart]
    E --> A
    D -->|Tak| F[Zaktualizuj widok i cooldowny]
    F --> A
    B -->|Esc, brak wyboru celu| P[Otwórz S07]
    P --> MODE{Tryb sesji}
    MODE -->|Offline| STOP[Zatrzymaj symulację]
    MODE -->|Online| RUN[Gra trwa — pokaż ostrzeżenie]
    STOP --> NEXT{Działanie}
    RUN --> NEXT
    NEXT -->|Resume| A
    NEXT -->|Surrender lub Leave online| CONF[Potwierdzenie poddania]
    CONF --> CH{Decyzja}
    CH -->|Anuluj| P
    CH -->|Potwierdź| FIN[Wyślij poddanie i pokaż wynik lub lobby]
    NEXT -->|Leave offline| MENU([Menu])
    B -->|Rozłączenie online| LOST[Informacja i próba połączenia; mecz trwa]
    LOST --> RET{Powrót przed zużyciem budżetu?}
    RET -->|Tak| SYNC[Odbierz aktualny stan od serwera]
    SYNC --> A
    RET -->|Nie| LOSE[Wynik poddania po przywróceniu łączności]
```

</details>

Esc podczas wyboru celu najpierw anuluje wybór. Limit powrotu to 30 s łącznie na mecz, a nie nowy limit przy każdym rozłączeniu. Gdy serwer utracił mecz po restarcie, aplikacja wyświetla ten stan i wraca do lobby; nie nadaje lokalnie wyniku.

## 6. Diagram nawigacji — mapa widoków

![Diagram nawigacji — mapa widoków](diagramy/06-nawigacja.svg)

<details>
<summary>Źródło Mermaid — do edycji</summary>

```mermaid
flowchart LR
    S01[01 Boot] --> S02[02 Main Menu]
    S02 -->|Quick match lub Campaign| S03[03 Character Select]
    S03 -->|Quick match| S04[04 Opponent Select]
    S04 --> S06[06 Match]
    S03 -->|Campaign| S05[05 Lore Stop]
    S05 -->|Fight| S06
    S02 --> S09[09 Guide]
    S02 --> S10[10 Options]
    S02 -->|Online bez sesji| S11[11 Log In]
    S02 -->|Online z sesją| S14[14 Lobby]
    S11 --> S12[12 Register]
    S12 --> S13[13 Confirm Email]
    S11 -->|Niepotwierdzony email| S13
    S11 -->|Zalogowano| S14
    S13 -->|Potwierdzono| S14
    S14 -->|Ranked, Casual lub host Private| S15[15 Searching / private waiting]
    S15 -->|MatchFound| S06
    S14 -->|Join private, sukces| S06
    S14 --> S16[16 Profile]
    S16 -->|Back| S14
    S16 -->|Log out| S02
    S06 -->|Esc| S07[07 Pause — nakładka]
    S07 -->|Resume| S06
    S06 -->|Koniec meczu| S08[08 Match Result — nakładka]
    S08 -->|Play again offline| S06
    S08 -->|Leave offline| S02
    S08 -->|Powrót online| S14
```

</details>

Powroty pominięte dla czytelności diagramu:

| Widok | Back / Esc |
|---|---|
| 03 | 02 |
| 04 | 03 |
| 05 | Poprzednia strona; na pierwszej 02 |
| 09, 10, 11 | 02; Options wcześniej waliduje adres |
| 12, 13 | 11 |
| 14 | 02 po anulowaniu oczekiwania |
| 15 | Anuluj kolejkę/pokój → 14 |
| 16 | 14 |
| 06 | Anuluj cel lub otwórz 07; bez bezpośredniego wyjścia |
| 07 | Zamknij nakładkę i wróć do 06 |
| 08 | Jawne przyciski wyniku; bez przypadkowego opuszczenia klawiszem akcji z meczu |

Po powrocie fokus trafia do kontrolki otwierającej dany widok, a po zamknięciu nakładki do poprzedniej aktywnej kontrolki. Formularze zachowują niesekretne dane po błędzie; hasła nie są zapisywane na dysku.
