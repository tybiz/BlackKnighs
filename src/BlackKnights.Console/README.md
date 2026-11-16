# Black Knights w terminalu

Pojedynek offline z botem oraz odtwarzacz zapisanych meczów. Zasady, rycerze i boty pochodzą z tych samych bibliotek, których używa klient Godot.

## Uruchomienie

Wymagane jest SDK .NET 10. W PowerShellu z katalogu `tecoszkartami` uruchom:

```powershell
.\.dotnet\dotnet.exe run --project .\BlackKnighs\src\BlackKnights.Console
```

Jeżeli SDK jest zainstalowane systemowo, zamiast `.\.dotnet\dotnet.exe` użyj `dotnet`. Zalecany rozmiar terminala to co najmniej 80 × 24 znaki. Gra offline działa bez uruchamiania API.

## Sterowanie

| Klawisz | Działanie |
| --- | --- |
| ↑/↓, Enter | Wybór w menu i zatwierdzenie |
| ←/→, Enter | Wybór i zagranie karty |
| Q / E / R | Dobranie karty, odrzucenie wybranej karty, pas |
| 1–9 | Użycie umiejętności. Jeśli wymaga kart, wybierz każdą strzałkami i zatwierdź Enterem. |
| Esc | Anulowanie wyboru, pauza albo powrót |
| S | Zapis powtórki po zakończeniu pojedynku |

Zapisane pliki JSON znajdziesz w menu **Powtórki**. W Windows są w `%LOCALAPPDATA%\BlackKnights.Console\Replays`. Podczas odtwarzania spacja wstrzymuje odtwarzanie, strzałki cofają lub przewijają o pięć sekund, P zmienia perspektywę, a R odtwarza od początku.

## Architektura

- **Model:** BlackKnights.Core i BlackKnights.Client udostępniają stan meczu przez IGameSession i wykonują akcje zgodnie z zasadami gry.
- **Kontroler:** GameController obsługuje nawigację i klawisze, przekazuje akcje sesji i odmierza czas między aktualizacjami.
- **Widok:** GameScreen wyświetla stan w Terminal.Gui. Porównuje zawartość wierszy z poprzednim stanem i przerysowuje zmienione wiersze. Zmiana rozmiaru terminala powoduje odtworzenie widoku.

