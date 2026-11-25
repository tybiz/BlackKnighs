# Black Knights — dokumentacja projektowa

**Wersja 1.0 — wydanie końcowe · 25.11.2026**

Specyfikacja gry karcianej Black Knights obejmuje założenia projektu, wymagania, przepływy użytkownika, nawigację, makiety oraz zasady projektowania interfejsu. Dokumentacja jest przeznaczona dla projektantów, wykonawców i osób odbierających aplikację. Język dokumentacji: polski. Język interfejsu: angielski.

**Dokument do czytania i prezentacji: [index.html](index.html).** Zawiera sformatowaną specyfikację, diagramy, wszystkie 16 makiet i style guide. Otwiera się w przeglądarce, działa offline i obsługuje wydruk / zapis do PDF.

| Wymagany element | Materiał |
|---|---|
| Opis projektu, zakres, funkcje i kryteria odbioru | [01-specyfikacja.md](01-specyfikacja.md) |
| Przepływy użytkowników i diagram nawigacji | [diagramy.html](diagramy.html) — gotowe grafiki; [opis i źródła](02-przeplywy-i-nawigacja.md) |
| Wireframe’y wszystkich 16 widoków | [wireframes.html](wireframes.html) — otworzyć w przeglądarce; dostępny wydruk |
| Kolory, typografia, ikony, komponenty i interakcje | [03-style-guide.md](03-style-guide.md) |

## Struktura pakietu

Pliki `.md` są edytowalnymi źródłami dokumentacji. Pliki HTML służą do czytania i prezentacji. Folder `diagramy/` zawiera grafiki SVG do wykorzystania w innych materiałach. Folder `tools/` zawiera narzędzia redakcyjne i nie jest częścią opisu aplikacji.

## Czytanie i aktualizacja

HTML otwiera się dwuklikiem w przeglądarce. Markdown można czytać z formatowaniem w podglądzie edytora, np. w VS Code skrótem `Ctrl+Shift+V`. `Ctrl+P` w przeglądarce otwiera wydruk i zapis do PDF.

Po edycji dokumentów: `node specs/tools/generate.cjs`, następnie `node specs/tools/build-document.cjs` z katalogu nadrzędnego. Oba narzędzia korzystają wyłącznie z Node.js, bez instalowania pakietów.

## Dokumentacja techniczna projektu

Materiały uzupełniające dla wykonawcy: [architektura](../BlackKnighs/docs/architecture.md), [protokół serwera](../BlackKnighs/docs/server.md) oraz konfiguracja reguł i postaci w katalogu `content/`. Wartości referencyjne i zakres odbioru określa niniejsza specyfikacja; reguły są rozliczane przez `BlackKnights.Core`.
