# Przewodnik stylów

## 1. Kierunek wizualny i siatka

Mroczna, średniowieczna stylistyka pixel art: heraldyka, oszczędne ornamenty, czarne tło i jasne karty. Złoto podkreśla wybór i główne działanie, czerwień zagrożenie, błękit umiejętności. Cieniowanie ilustracji ditheringiem, bez wygładzania pikseli. Ornament nie może utrudniać odczytu liczb, kart ani timera.

Baza gry: **640×360 px**. Referencyjna rozdzielczość interfejsu: **1280×720 px**, czyli skala ×2. Wszystkie podane niżej rozmiary UI odnoszą się do rozdzielczości referencyjnej, chyba że wskazano bazę. Przykład: margines 96 px to 48 px w bazowej siatce Godota. Skalowanie całkowite: ×2 przy 720p, ×3 przy 1080p, ×4 przy 1440p i ×6 przy 4K. Inne proporcje otrzymują czarne pasy; obszar gry pozostaje 16:9. Filtrowanie nearest i pixel snap.

Siatka odstępów: 4, 8, 12, 16, 24, 32, 48 px. Menu: margines boczny 96 px, górny 48 px. Mecz: boczny 40 px, pasek górny 56 px. Przyciski i pola: promień 2 px; panele/karty maksymalnie 4 px. Cień przycisku twardy, 1–2 px w bazie, bez rozmycia. Karty bazowo około 48×64 px; ostateczny układ ręki może nakładać je na siebie, ale ich wybór i wartości muszą pozostać czytelne.

## 2. Kolorystyka

Paleta obowiązuje we wszystkich widokach aplikacji. Kolory należy stosować przez nazwane tokeny.

| Token | HEX | Przeznaczenie |
|---|---|---|
| `base/night` | `#0E0E12` | Tło widoków |
| `base/surface` | `#18181F` | Panele i wiersze |
| `base/surface-raised` | `#24242D` | Wybrana pozycja i podniesione powierzchnie |
| `base/line` | `#3A3A44` | Dekoracyjne obramowania i separatory |
| `base/black` | `#000000` | Boot, górny pasek, letterbox |
| `text/primary` | `#FFFFFF` | Treść, liczby, aktywne etykiety |
| `text/secondary` | `#A9A9B0` | Opisy i podpowiedzi |
| `text/muted` | `#6B6B73` | Wyłącznie treść nieistotna i elementy nieaktywne |
| `accent/gold` | `#D9B44A` | Nagłówki, fokus, główna akcja |
| `accent/blood` | `#B3202A` | HP, zagrożenie, czerwone kolory kart |
| `accent/diamond` | `#3FA0D9` | Merge, informacja i akcent umiejętności |
| `accent/ember` | `#E8892B` | Cooldowny i ostrzeżenia |
| `state/success` | `#5FB85A` | Gotowość, połączenie, sukces |
| `card/paper` | `#EDE6D6` | Awers karty |
| `card/ink` | `#1A1A1F` | Czarne symbole i wartości na kartach |

Wymagany kontrast ważnego tekstu: minimum 4,5:1; dużego tekstu i istotnych granic kontrolek: 3:1. `text/muted`, `base/line` i ciemna czerwień nie nadają się samodzielnie do ważnych etykiet na ciemnym tle. Błąd: ikona/obramowanie czerwone, treść biała lub jasna; timer poniżej 5 s może mieć czerwone tło i białe cyfry. Pola muszą mieć rozpoznawalną granicę/fokus o odpowiednim kontraście. Nie wystarczy skopiować palety bez sprawdzenia kombinacji.

## 3. Typografia

| Styl tekstowy | Krój | Rozmiar / interlinia | Zastosowanie |
|---|---|---|---|
| `Display/Logo` | Jacquard 12 | 96 px / 100% | Logo i tytuł wyniku |
| `Display/Title` | Jacquard 12 | 56 px / 110% | Tytuły ekranów |
| `Display/Heading` | Jacquard 12 | 36 px / 110% | Sekcje i wyróżnienia |
| `Body/Large` | Tiny5 | 24 px / 130% | Menu, nazwy postaci |
| `Body/Regular` | Tiny5 | 18 px / 140% | Treść, przyciski |
| `Body/Small` | Tiny5 | 14 px / 140% | Pomocnicze etykiety |
| `Label/Key` | Tiny5 | 12 px / 120% | Pomocnicze etykiety klawiszy |
| `Card/Value` | Tiny5 | 28 px / 100% | Wartości kart |

Tekst istotny ma co najmniej 18 px przy 1280×720; 12–14 px stosuje się do etykiet pomocniczych po kontroli czytelności. Liczby, sumy i timery używają czytelnego kroju; ozdobny blackletter jest przeznaczony do większych nagłówków. Zasoby typograficzne są przekazywane wraz z licencjami dopuszczającymi ich wykorzystanie w aplikacji.

## 4. Ikony i komponenty

Ikony na siatce 8/12/16 px w bazie. ♠ obrażenia, ♥ leczenie, ♣ niszczenie pancerza, ♦ budowa pancerza; herb identyfikuje rycerza. Pancerz prezentowany jako osobna wartość `+N` przy HP, z ikoną/etykietą; wariant odpowiadający istniejącej grze jest szary, błękit pozostaje akcentem magicznym. Stanu połączenia nie sygnalizuje sama kropka — obok jest tekst.

| Komponent | Wymagane stany i zachowanie |
|---|---|
| Primary / Secondary | Default, Hover, Pressed, Focus, Disabled, Loading; jeden dominujący cel na formularz |
| Menu Item | Default, Selected/Focus; złota ramka i wskaźnik ♠, także bez myszy |
| Button/Key | Nazwa akcji, klawisz, gotowość lub pozostały cooldown; niedostępność z przyczyną |
| Field | Etykieta nad polem, wartość, Focus, Error, Disabled; hasło zamaskowane; błąd tekstowo |
| Card | Czerwona/czarna, rewers, Hover, Selected, cel niedozwolony, połączona; wybrana unosi się i ma ramkę |
| HP Bar | Aktualne/maksymalne HP w liczbach, wypełnienie, obok pancerz; animacja nie zastępuje wartości |
| Timer | Pozostały czas i numer rundy; wyróżnienie poniżej 5 s; aktualizacja według stanu sesji |
| Cooldown | Ikona akcji, liczba sekund, osłona/wypełnienie; bez pozorowania gotowości po odrzuceniu komendy |
| Dialog | Nagłówek, skutek działania, potwierdzenie i anulowanie; fokus domyślnie na bezpiecznej opcji |
| History Row | Wynik słownie, przeciwnik, postacie, zmiana rankingu lub brak zastosowania; brak pozornego przycisku replay |

Pola tekstowe obsługują Tab/Shift+Tab, Enter i wklejanie. Fokus klawiatury jest równie widoczny jak hover. Elementy interaktywne mają obszar trafienia co najmniej 32×32 px w rozdzielczości referencyjnej, podstawowe przyciski wysokość co najmniej 40 px. Dotyczy to także ikon; obszar trafienia może być większy od grafiki.

## 5. Ruch, komunikaty i stany brzegowe

Przejście widoku: około 350–450 ms, hover około 150 ms, pauza około 300 ms. Sprzątanie stołu po rundzie do 700 ms; efekty nie wstrzymują zegara online. Krótki twardy ruch przycisku przy wciśnięciu zamiast miękkiego cienia. Puls timera nie może przesuwać innych elementów ani pogarszać odczytu.

UI używa krótkich angielskich etykiet w sentence case: `Log in`, `Play again`, `Back to lobby`. Błąd zawiera działanie naprawcze, np. `Enter the invite code` lub `Connection lost. Reconnecting…`. Komunikaty walidacji i sieci pozostają do poprawienia problemu; krótkie odrzucenie akcji może być toastem. Loading nie zasłania treści formularza i blokuje ponowne wysłanie.

Każdy widok danych online ma Loading, Content, Empty i Error, gdzie dany stan ma zastosowanie. Szczególnie: pusta historia, wygasły kod, brak połączenia, nieudana inicjalizacja, błąd zapisu kampanii. Komunikaty odzwierciedlają rzeczywisty stan danych i połączenia.

## 6. Biblioteka komponentów

Komponenty: `Button/Primary`, `Button/Secondary`, `Menu Item`, `Button/Key`, `Field`, `Card`, `HP Bar`. Warianty obejmują stany opisane w sekcji 4, w tym fokus, ładowanie, niedostępność i błędy. Nakładki zachowują kontekst aktualnego widoku; rozgrywka i formularze korzystają ze wspólnych tokenów kolorystycznych i typograficznych.
