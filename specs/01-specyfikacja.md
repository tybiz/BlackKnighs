# Black Knights — zakres i wymagania

## 1. Cel i odbiorcy

Black Knights to desktopowa gra karciana 1 na 1, inspirowana blackjackiem i osadzona w świecie średniowiecznych rycerzy. Gracze jednocześnie dobierają, zagrywają i odrzucają karty, używają umiejętności oraz pasują. Celem jest pokonanie przeciwnika przez utratę jego punktów zdrowia. Wynik rundy zależy od wartości kart względem celu 21, kolorów kart i właściwości rycerza.

Gra oferuje trening z botami bez konta, krótką kampanię offline oraz rozgrywkę online: rankingową, nierankingową i prywatną. Główny odbiorca to gracz komputerowy korzystający z myszy i klawiatury. Referencyjna platforma odbioru: Windows, Godot 4.6 z C#; interfejs 16:9, minimum 1280×720. Wersja mobilna i przeglądarkowa nie należą do zakresu.

## 2. Zakres realizacji

**Zakres podstawowy** obejmuje 16 widoków z tabeli w sekcji 5, trzech grywalnych rycerzy, szybką grę z botem, liniową kampanię opartą na danych, konto online, lobby, matchmaking, prywatny pojedynek, profil i ostatnie 20 meczów, ustawienia oraz instrukcję gry. Wszystkie postacie są dostępne od początku.

Realizacja wykorzystuje rozdzielone warstwy logiki gry, komunikacji, backendu i prezentacji. Zakres funkcjonalny oraz warunki odbioru określono poniżej.

| Obszar | Zakres |
|---|---|
| Szybka gra, konto, lobby, mecz, profil, ustawienia | Pełne ścieżki użytkownika opisane wymaganiami F01–F15 |
| Kampania | Liniowy wybór etapu, fabuła, pojedynek z botem, lokalny zapis i komunikat ukończenia; epizod „Ambush on the road” z goblinem |
| Rozbudowa kampanii | Kolejne rozdziały definiowane przez dane; pełna sześcioczęściowa historia poza zakresem podstawowym |
| Powtórki i obserwowanie | Obsługa w warstwie bibliotek i backendu; osobne ekrany poza zakresem podstawowym |
| Odzyskiwanie hasła, edycja/usunięcie konta | Obsługa przez API; dodatkowe formularze poza zakresem 16 widoków |
| Mapa kampanii, ekwipunek, płatności, czat, rankingi globalne | Poza zakresem podstawowym |

Zakres obejmuje również potwierdzenie opuszczenia aktywnego meczu online, stan zakończenia kampanii, obsługę błędu zapisu postępu, czytelne komunikaty oraz ponowne wysłanie kodu potwierdzającego. Funkcje te wykorzystują formularze i nakładki wskazane w katalogu ekranów.

## 3. Reguły i dane rozgrywki

### 3.1. Przebieg meczu

Każdy gracz ma własną talię, rękę, stół, stos odrzuconych kart, HP i pancerz. Na początku otrzymuje dwie karty na rękę; od drugiej rundy otrzymuje jedną dodatkową. Karta otrzymana przy pełnej ręce trafia do odrzuconych. Dobranie na żądanie przy pełnej ręce jest odrzucane.

Runda kończy się po upływie czasu lub rzeczywistym pasie obu graczy. Po pasie nie można podejmować dalszych akcji w tej rundzie. Pierwszy pas skraca pozostały czas proporcjonalnie: `ceil(100 × pozostałe_ticki / 420)` ticków przy domyślnych ustawieniach. Przy połowie czasu daje to 2,5 s. Widoczny pas udawany nie jest rzeczywistym pasem. Po rozliczeniu stoły są opróżniane do stosów odrzuconych; pozostała ręka przechodzi dalej.

Mecz kończy się przy HP ≤ 0, wyczerpaniu obu talii i rąk, limicie rund lub poddaniu. Przy wyczerpaniu kart i limicie wygrywa większe HP; równość oznacza remis. Szczególny przypadek równoczesnej śmierci rozlicza Core: większe przekroczenie celu przegrywa pierwsze, równe przekroczenie daje remis. Jednoczesne poddanie w tym samym ticku daje remis.

### 3.2. Wartości referencyjne

Źródło: [default.json](../BlackKnighs/content/rules/default.json). Parametry pozostają konfigurowalne, nie mogą być zaszyte w UI.

| Parametr | Wartość |
|---|---|
| Częstotliwość symulacji / cel / limit rund | 20 ticków/s / 21 / 50 |
| Runda / przerwa | 21 s / 3 s |
| Parametr skrócenia czasu po pasie | 5 s, skalowane pozostałą częścią rundy |
| Blokada po akcji | 400 ms; dłuższa, jeżeli akcja ma większy globalny cooldown |
| Cooldown dobierania / zagrywania / odrzucania | 1,2 s / 1 s / 5 s |
| Narastanie wartości kart | Od rundy 6: +1; runda 7: +2 itd. |

Karty 2–10 mają wartość nominalną, J/Q/K = 10, A = 1 lub 11. Core wybiera najwyższą możliwą sumę ≤ 21, a jeśli to niemożliwe — najmniejsze przekroczenie. Pasywy mogą zmieniać dostępne wartości. Dla gracza A i B podstawowe obrażenia przed efektami i mnożnikami wynoszą:

| Sytuacja | Obrażenia A | Obrażenia B |
|---|---|---|
| A ≤ B ≤ 21 | B − A | 0 |
| A > 21, B ≤ 21 | 2 × (A − 21) | A − B |
| A > 21, B > 21 | A − 21 | B − 21 |

Dla odwrotnej kolejności graczy stosuje się regułę symetryczną; równe sumy ≤ 21 dają zero obrażeń bazowych. Przykłady: 18/20 → 2/0; 23/21 → 4/2; 23/25 → 2/4.

Każda karta na stole wnosi efekt: ♦ +1 pancerza właścicielowi, ♣ −2 pancerza przeciwnikowi, ♠ 1 obrażenie przeciwnikowi, ♥ 1 leczenia właścicielowi. Najpierw aktualizuje się pancerz (minimum 0), następnie pochłania on obrażenia, potem rozlicza się HP i leczenie do maksimum. Niewykorzystany pancerz zostaje na kolejną rundę. Karty połączone zachowują wszystkie kolory składowe. Mnożniki obrażeń pochodzą z definicji rycerza, z zaokrągleniem w dół.

| Rycerz | HP / limit ręki | Wyróżnik |
|---|---|---|
| Spyglass | 30 / 4 | Peek: losowa karta stołu przeciwnika, raz na rundę; blokowane jego pasem |
| Diamond | 30 / 4 | Merge: dwie karty z ręki łączone i umieszczane losowo w talii; cooldown 4 s |
| Ace | 25 / 4 | As = 1/2/10/11; 10/J/Q/K mogą dodatkowo liczyć się jako 9 |

Talie i umiejętności definiuje [content/knights](../BlackKnighs/content/knights); UI przedstawia parametry z danych.

### 3.3. Informacje ukryte

Obaj gracze widzą postacie, HP, pancerz, liczbę kart ręki i stołu przeciwnika, liczbę odrzuconych kart oraz sygnał pasu. Właściciel widzi własną rękę, stół i jego sumę, licznik własnej talii oraz własne cooldowny. Karty i suma stołu przeciwnika pozostają ukryte poza kartami ujawnionymi umiejętnością. Zawartość stosu odrzuconych jest niedostępna bez odpowiedniej umiejętności. Dane niedozwolone nie mogą być przesyłane w widoku przeciwnika.

## 4. Wymagania funkcjonalne

| ID | Wymaganie i warunek poprawnego działania |
|---|---|
| F01 | Boot ładuje zawartość i próbuje przywrócić konto; niedostępny serwer nie blokuje gry offline. Błąd zawartości daje czytelny komunikat. |
| F02 | Quick match prowadzi przez wybór rycerza i bota do meczu; Back wraca bez uruchamiania sesji. Play again powtarza zestawienie. |
| F03 | Campaign otwiera pierwszy niewygrany epizod, wybór rycerza i fabułę. Zwycięstwo zapisuje ID epizodu lokalnie; porażka/remis nie zaliczają etapu. Po wszystkich etapach komunikat ukończenia i możliwość powtórzenia ostatniego. |
| F04 | Rejestracja: username 2–16 znaków, poprawny email, silne hasło zgodne z walidatorem serwera, zgodne powtórzenie hasła. Błędy przy polach; brak podwójnego wysłania. |
| F05 | Potwierdzenie emaila: sześciocyfrowy kod, przejęty adres email, błąd niepoprawnego/wygasłego kodu. Resend confirmation korzysta z istniejącego endpointu i respektuje limity serwera. Sukces otwiera lobby z sesją. |
| F06 | Logowanie: błędne dane pozostawiają formularz; niepotwierdzony email otwiera potwierdzenie. Wylogowanie usuwa lokalną sesję i wraca do menu. |
| F07 | Lobby pokazuje połączenie, rycerza i tryby Ranked/Casual. Oczekiwanie pokazuje czas oraz Cancel. Mecz startuje wyłącznie po komunikacie serwera, nie po lokalnym timerze. |
| F08 | Private: utworzenie wyświetla i kopiuje kod; dołączenie przyjmuje kod bez rozróżniania wielkości liter. Kod ma 6 znaków i ważność 10 min. Obsłużyć kod zły, wygasły, zużyty i własny. |
| F09 | Tylko jeden stan naraz: kolejka, oczekiwanie prywatne lub aktywny mecz. Cancel/Back zwalnia oczekiwanie po stronie serwera. Przy wyścigu Cancel–MatchFound obowiązuje rzeczywisty stan serwera. |
| F10 | Mecz pozwala dobrać, zagrać, odrzucić, spasować i użyć dostępnych umiejętności. Pokazuje cooldown, wybrane karty, niedostępność i przyczynę odrzucenia. UI nie rozlicza samodzielnie wyniku online. |
| F11 | Esc anuluje wybieranie celu, następnie otwiera menu meczu. Offline zatrzymuje symulację; online wyświetla informację, że gra trwa. Poddanie lub wyjście z aktywnego meczu online wymaga potwierdzenia skutku. |
| F12 | Po rozłączeniu próba powrotu do tego samego meczu; limit 30 s łącznie na gracza w meczu, liczony podczas braku jego wszystkich połączeń. Przekroczenie oznacza poddanie. UI pokazuje utratę łączności i stan próby. |
| F13 | Wynik: Win/Loss/Draw, przyczyna, ranking przed/po i ranga tylko gdy dotyczą meczu. Offline Play again, online Back to lobby. Brak ratingu nie jest prezentowany jako zero. |
| F14 | Profil: nazwa, ranga, rating, rankingowe W/L/D i liczba wszystkich meczów, ostatnie 20 wyników. W/L/D nie muszą sumować się do liczby wszystkich meczów. Pusta historia i błąd pobierania mają własne komunikaty. |
| F15 | Options: fullscreen, głośność główna i adres serwera http(s). Zmiany zapisywane lokalnie; zły URL blokuje zapis adresu. Zmiana serwera usuwa sesję poprzedniego serwera. Guide opisuje sterowanie, reguły i znaczenie kolorów kart. |

## 5. Katalog ekranów i interakcji

Numery identyfikują widoki w specyfikacji, diagramach i makietach. Nakładka jest traktowana jako widok, ale nie wymaga osobnej sceny aplikacji.

| ID / nazwa widoku | Zawartość i główne działanie |
|---|---|
| 01 Boot | Logo, ładowanie, stan inicjalizacji → menu |
| 02 Main Menu | Quick match, Campaign, Online, Guide, Options, Quit; stan konta |
| 03 Character Select | Lista trzech rycerzy, HP, limit ręki, umiejętności/pasywy; wybór → bot lub fabuła |
| 04 Opponent Select | Boty z opisem; wybór → mecz offline |
| 05 Lore Stop | Rozdział, ilustracja, tekst, numer strony; Continue/Fight, Back |
| 06 Match | Ręka przeciwnika u góry, dwa stoły, własna ręka u dołu; HP po lewej, timer i stosy po prawej, umiejętności i Pass |
| 07 Pause | Nakładka Resume, Surrender, Leave; ostrzeżenie online i wariant potwierdzenia |
| 08 Match Result | Nakładka wyniku, przyczyna, rating warunkowo; ponowna gra/powrót |
| 09 Guide | Reguły i skróty klawiszowe, powrót do menu |
| 10 Options | Fullscreen, głośność, adres serwera, komunikat walidacji |
| 11 Log In | Email, hasło, Log in, Create account, Back; stan wysyłania/błędu |
| 12 Register | Username, email, hasło, powtórzenie, podpowiedź wymagań; Create account |
| 13 Confirm Email | Email, kod, Confirm, Resend confirmation, Back |
| 14 Lobby | Status połączenia, rycerz, Ranked/Casual, tworzenie/dołączanie prywatne, Profile |
| 15 Searching | Stan lobby: nazwa kolejki i czas albo kod prywatny; Cancel |
| 16 Profile | Ranga, statystyki, historia, Back, Log out |

Mysz: kliknięcie talii dobiera kartę; przeciągnięcie z ręki na stół zagrywa, na stos odrzuconych odrzuca; Merge pozwala wybrać dwie karty. Klawiatura: strzałki/Tab zmieniają fokus, Enter aktywuje; Q dobiera, W rozpoczyna zagrywanie, E odrzucanie, R pasuje, A/S/F/G wybierają umiejętności, 1–9 wskazują karty. Esc anuluje bieżący wybór lub zamyka nakładkę przed opuszczeniem widoku. Wszystkie dostępne skróty są widoczne w UI; wpisywanie w formularzach nie uruchamia akcji gry.

## 6. Architektura i jakość wykonania

Zachować rozdział: **Core** — deterministyczne reguły i boty; **Client** — sesje lokalne, online i replay; **Godot** — prezentacja, wejście, animacja; **API/Application/Infrastructure** — konta, autorytatywny mecz, ranking i dane. Widoki wysyłają komendy i wyświetlają DTO; nie duplikują reguł. Umożliwia to zmianę frontendu bez przepisywania gry.

REST obsługuje konta/profile/historię, SignalR `/hubs/game` obsługuje mecz i matchmaking. Postgres przechowuje konta i wyniki, Redis tokeny/kolejki/kody; lokalne `user://` ustawienia i kampanię. Dokładny kontrakt: [docs/server.md](../BlackKnighs/docs/server.md). Publiczne wdrożenie korzysta z HTTPS/WSS i konfiguracji sekretów poza kodem; danych logowania i tokenów nie umieszcza się w logach.

Docelowo UI reaguje w następnej klatce, utrzymuje 60 FPS w 1280×720 na komputerze odbiorowym wskazanym przy przekazaniu i nie blokuje się podczas sieci/zapisu. Test wydajności: 10-minutowy mecz z botem i online, bez trwałych spadków poniżej 30 FPS; raport zawiera konfigurację komputera. Odświeżane są zmienione komponenty; brak migotania i utraty fokusu. Animacja nie opóźnia wykonywania komend ani zegara. Ważne informacje pozostają czytelne w 1280×720, 1920×1080 i 2560×1440.

Serwer w obecnej architekturze przechowuje aktywne mecze w pamięci jednej instancji; restart przerywa je bez wyniku. Odtwarzanie po restarcie i skalowanie wielu instancji nie są objęte zakresem. UI musi wyjaśnić utratę meczu i umożliwić powrót do lobby.

## 7. Kryteria odbioru i przekazanie

| ID | Scenariusz i oczekiwany rezultat |
|---|---|
| O01 | Bez sieci: uruchomienie → Quick match → wybór → pełny mecz → wynik → ponowna gra; brak obowiązku logowania. |
| O02 | Kampania: wygrana → zamknięcie aplikacji → ponowne uruchomienie zachowuje zaliczenie; porażka nie zalicza etapu. Koniec wszystkich etapów jest widoczny. Błąd zapisu nie daje fałszywego potwierdzenia. |
| O03 | Nowe konto: walidacja formularza, kod z maila, błąd złego kodu, ponowna wysyłka, potwierdzenie → lobby; błędne logowanie nie kasuje emaila. |
| O04 | Dwa konta: Ranked i Casual startują przez serwer; Cancel usuwa oczekiwanie. Prywatny kod działa raz i wygasa; brak podwójnego meczu. |
| O05 | Porównanie widoków dwóch klientów: brak cudzej ręki i sumy; Peek ujawnia wyłącznie uprawnionemu graczowi. Odrzucona komenda nie zmienia kart. |
| O06 | Weryfikacja przykładów obrażeń z sekcji 3, efektów kolorów, cooldownów, blokady po pasie, skrócenia czasu i końca meczu. |
| O07 | Esc offline zatrzymuje timer; Esc online go nie zatrzymuje. Anulowanie potwierdzenia wyjścia zachowuje mecz; potwierdzenie skutkuje poddaniem. |
| O08 | Rozłączenie i powrót przed wykorzystaniem 30 s przywraca właściwy mecz; wyczerpanie limitu daje porażkę przez poddanie. Restart serwera daje komunikat i powrót do lobby. |
| O09 | Wynik ranked aktualizuje profil i historię; Casual/Private/remis nie zmienia ratingu zgodnie z regułą projektu. Pusta historia oraz brak serwera nie pokazują fikcyjnych danych. |
| O10 | Przejście wszystkich 16 widoków myszą i klawiaturą; brak pułapek fokusu, obciętych etykiet i istotnych komunikatów o niskim kontraście w trzech rozdzielczościach. Ustawienia przeżywają restart. |

Przekazanie wdrożenia obejmuje kod źródłowy, uruchamialny build Windows, instrukcję backendu i konfiguracji, raport odbioru O01–O10 oraz wyniki testów Core/Server/Client i integracyjnych na uruchomionym backendzie. Materiały projektowe obejmują niniejszą specyfikację, makiety, diagramy, style guide oraz zasoby z licencjami.

## 8. Zasady interpretacji projektu

1. Wartości referencyjne reguł określa sekcja 3.2; zmiany balansu wprowadza się przez konfigurację danych, z zachowaniem zgodności widoków i instrukcji gry.
2. Makiety określają strukturę ekranów, a przewodnik stylów — ich wygląd. Specyfikacja definiuje zachowanie aplikacji, warunki przejść i obsługę błędów.
3. Rozgrywka online rozpoczyna się po **MatchFound**, w czasie wskazanym przez serwer.
4. Play again offline powtarza bieżący pojedynek, także w kampanii. Online powrót prowadzi do lobby. Kolejny epizod wybiera się przez Campaign w menu.
5. Podstawowy zakres interfejsu obejmuje 16 widoków. Rozszerzenie o mapę, odtwarzacz powtórek lub obserwatora stanowi odrębny etap projektu.
