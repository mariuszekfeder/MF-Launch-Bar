# MF Launch Bar 2.6.5

[English](README.md)

| Windows | .NET included / Z .NET | Lite |
| --- | --- | --- |
| 10 / 11 (64-bit) | [x64](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/download/v2.6/MF-Launch-Bar-2.6-win-x64.zip) | [Lite x64](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/download/v2.6/MF-Launch-Bar-2.6-Lite-win-x64.zip) |
| 10 (32-bit) | [x86](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/download/v2.6/MF-Launch-Bar-2.6-win-x86.zip) | [Lite x86](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/download/v2.6/MF-Launch-Bar-2.6-Lite-win-x86.zip) |

[2.6 · SHA256SUMS](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/tag/v2.6) · [MIT ZIP](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/download/v2.6/MF-Launch-Bar-2.6-source-MIT.zip) · [2.5](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/tag/v2.5) · [2.4](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/tag/v2.4)



**MF Launch Bar 2.6 · kompilacja 2.6.5** dla Windows 10 i 11. Interfejs polski i angielski.

- Menu otwierają się po najechaniu i przełączają między dyskami i grupami. Kliknięcie dysku otwiera go bezpośrednio.
- Zagnieżdżone menu można zaimportować jako niezależne kopie lub synchronizować z folderem. Skróty można przeciągać między grupami, a przyciski edytować na pasku.
- Dodano bibliotekę ikon, menedżer okien i narzędzia Windows. Konserwacja skrótów obejmuje podmenu.
- Poprawiono rozmiar paska po wyłączeniu narzędzi i wykrywanie uruchomionych programów 32- i 64-bitowych.

Wybierz **x64** dla 64-bitowego Windows 10 lub 11, **x86** dla 32-bitowego Windows 10. Pełne paczki zawierają .NET. Lite wymaga [.NET Desktop Runtime 10](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) w architekturze programu. Sprawdź [obsługiwane wydania Windows](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md). Obie architektury przetestowano na Windows 11 x64. Nie testowano bezpośrednio na Windows 10.

Zapisz kopię profilu, zamknij poprzednią wersję, rozpakuj cały ZIP w folderze z prawem zapisu i uruchom **MF Launch Bar.exe**. Język zmienisz w **Ustawienia → Ogólne → Język**. Zapisz zmianę i uruchom pasek ponownie.


Pasek skrótów dla Windows 10 i 11 (x64 oraz x86) z polskim i angielskim interfejsem, zegarem, wskaźnikami wolnego miejsca, grupami programów i obsługą skórek.

Przygotowali **Mariusz MF i ChatGPT (Astra 6.3) · Codex**. Kod źródłowy MF Launch Bar 2.6.5 udostępniono na [licencji MIT](LICENSE). NetSpeedTray i AIMP to osobne, opcjonalne programy. Nie są częścią tego repozytorium.

[![MF Launch Bar 2.3 na pulpicie Windows 11](Galeria/2.3/Pulpit.png)](Galeria/2.3/Pulpit.png)

## Zrzuty ekranu

| Pasek boczny | Ustawienia grup |
| --- | --- |
| ![Układ pionowy](Galeria/2.3/pion.png) | ![Ustawienia grupy Muzyka](Galeria/2.3/grupy.png) |

[Galeria wersji 2.3](Galeria/2.3) · [Galeria wersji 2.0](Galeria/2.0)

Zrzuty pokazują przykładowe dane dysków i grup. Po pobraniu repozytorium otwórz plik `Galeria/index.html`, aby obejrzeć wszystkie obrazy w przeglądarce.

## Jak rozpocząć pracę nad kodem

Na komputerze z Windows 10 lub 11 zainstaluj .NET SDK 10 i PowerShell 7. Rozpakuj projekt do katalogu z prawem zapisu. W terminalu PowerShell w katalogu z plikiem `PasekDyskow.slnx` uruchom poniższe polecenia.

```powershell
.\Buduj.ps1 -Architektura x64
.\Buduj.ps1 -Architektura x86
```

Wybierz jedno z powyższych poleceń. Wariant x64 trafia do folderu `Wydanie`, a wariant x86 do `Wydanie-x86`. Parametr `-Cel` pozwala wybrać inny folder. Bez parametrów skrypt dopasowuje architekturę do systemu komputera, na którym jest uruchamiany.

Na 32-bitowym Windows 10 wybierz x86. Na 64-bitowym Windows 10 lub 11 zalecany jest x64. Wersja x86 działa też jako aplikacja 32-bitowa na systemie x64. Windows 11 wymaga procesora 64-bitowego. Sprawdź [wersje Windows obsługiwane przez .NET 10](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md). Dostępność AIMP i NetSpeedTray zależy od ich własnych wymagań.

Skrypt tworzy wersję Lite oraz 13 wtyczek. Do uruchomienia wersji Lite potrzebne jest środowisko .NET Desktop Runtime 10 w architekturze programu (x64 lub x86). Przed uruchomieniem własnego wydania zamknij działającą kopię programu.

### Testy

```powershell
$p = Start-Process -FilePath '.\Wydanie\MF Launch Bar.exe' -ArgumentList '--sprawdz' -Wait -PassThru
Get-Content '.\Wydanie\test.txt'
if ($p.ExitCode -ne 0) { throw 'Błąd testów' }
```

### Struktura projektu

- `Host` zawiera interfejs WPF, układ paska i obsługę profili.
- `SDK` zawiera interfejs IWidget i wspólne modele danych.
- `CPU` to przykład prostej wtyczki. Pozostałe moduły mają własne projekty.
- `Skórki` zawierają cztery przykładowe pliki PDS.

Przed zgłoszeniem zmiany uruchom testy i opisz sposób sprawdzenia poprawki. Nie dodawaj do repozytorium folderu Wydanie ani swoich profili, skrótów i kopii zapasowych.



## Pasek pionowy

W „Paski i położenie” wybierz lewą lub prawą krawędź. Domyślna kolejność to zegar, dyski, NetSpeedTray, Miejsca i grupy. Dostępne są osobne ustawienia szerokości, długości i kolejności dla układu pionowego. Długość 0 dopasowuje pasek do zawartości. Dyski mogą zajmować od jednej do trzech kolumn.

Tryb „Wykresy jeden pod drugim” dzieli obraz jednego okna NST na wiersze. Ustawienie 29,59,80 oznacza trzy granice procentowe mierzone od lewej krawędzi. Gdy wykres jest przecięty, dopasuj je w „Wtyczki” → „NetSpeedTray” → „Podział panelu bocznego (%)”. Kliknij podgląd NST na pasku, by wyświetlić oryginalny panel z jego menu. Ponowne kliknięcie zwija panel. W miniaturze ustawień widać miejsce przeznaczone na NST.

## Menu i personalizacja

W „Skróty i grupy” ustaw wygląd przycisków, kolumny i podziały menu. Możesz tworzyć podmenu i zwijane sekcje. Pole „Widoczne w aplikacjach” przyjmuje nazwy procesów oddzielone przecinkami, np. AIMP,Code. Znak + przed nazwą uwzględnia też program działający w tle. Puste pole wyłącza warunek. Menu grupy można odpiąć na pulpit z menu kontekstowego.

Opcjonalne hasło ogranicza edycję w interfejsie programu. Pliki profilu pozostają dostępne dla użytkownika Windows.

Uruchom `MF Launch Bar.exe` z wybranego folderu wydania. Wersja Lite korzysta z zainstalowanego .NET Desktop Runtime 10 w architekturze programu (x64 lub x86). Główny plik EXE zawiera kod aplikacji i SDK. Zachowaj obok niego foldery Wtyczki i Ustawienia oraz własne skórki i ikony. Aby przenieść aplikację, skopiuj cały folder Wydanie po zamknięciu programu. Ścieżki do przypiętych plików są bezwzględne. Na innym komputerze mogą wymagać poprawienia. Folder musi umożliwiać zapis.

## Obsługa

- Kliknij ☰ lub ikonę w zasobniku. Domyślny skrót ustawień to Ctrl+Alt+P. Program zamyka się przyciskiem „Zamknij program” w dolnej części nawigacji.
- Wygląd pozwala wybrać tło, tekst lub zegar. Przeciągaj kółko po polu barw, zmień odcień suwakiem albo wpisz HEX lub RGB. Zmiana koloru tła wyłącza obraz i gradient, pozostawiając skórkę w bibliotece. Przezroczystość 100% ukrywa tło. Przyciski pozostają aktywne.
- Ustawienia są pokazywane w miniaturze. Zastosuj zapisuje zmiany i odświeża paski. Anuluj wycofuje zmiany od ostatniego zapisu. Pliki wyeksportowane osobno pozostają na dysku.
- Paski i położenie pozwalają dodać pasek i wybrać monitor. Wybierz edytowany pasek w prawym górnym rogu. Rezerwacja obejmuje pełną krawędź monitora. Przy automatycznym ukrywaniu pojawia się wąski obszar do aktywacji myszą.
- Wtyczki rozwijają się po kliknięciu nazwy. Zaznaczenie włącza moduł. Strzałki zmieniają kolejność. Przesuwaj też elementy na pasku myszą. Przeciągnij koniec paska, aby go poszerzyć. Dwuklik przywraca automatyczną długość.
- Upuść pliki na pasek lub na grupę. Skróty i grupy pozwalają zmienić nazwy i ikony, ustawić argumenty programu oraz włączyć rozwijanie folderu. Wybór nowej ikony zastępuje kopię w profilu. Oryginał pozostaje bez zmian.
- Skórki przyjmują obrazy PNG, obsługiwane warianty ZIP True Launch Bar i pliki PDS. Format PDS to JSON z grafikami i ustawieniami wyglądu. Możesz go wyeksportować z sekcji Skórki. Menu oraz wszystkie podmenu dziedziczą skórkę paska. Tło poszczególnych wtyczek można ustawić osobno. Nie wszystkie stany przycisków, układy i podmenu TLB są odwzorowane.
- Odtwarzacz wysyła systemowe klawisze multimedialne i odczytuje tytuł okna AIMP, jeśli jest dostępny. Wskaźniki odczytu i zapisu zależą od dostępności liczników woluminu. Kreska oznacza brak danych. Alarm i przypomnienie działają w czasie pracy programu. Zasilanie i opróżnianie kosza wymagają potwierdzenia.

## Dane i wtyczki

Ustawienia znajdują się w pliku Ustawienia\paski.json. Przy pierwszym uruchomieniu bez tego pliku pasek tworzy domyślną konfigurację. Profile i kopie mogą zawierać prywatne ścieżki oraz skróty. Wczytuj wyłącznie zaufane pliki.

Zbuduj projekty poleceniem .\Buduj.ps1 w PowerShell 7 z SDK .NET 10. Wtyczka implementuje IWidget z SDK/Api.cs. Przykład znajduje się w katalogu CPU. Aby zaktualizować wtyczkę, zamknij pasek, podmień Wtyczki\Nazwa\Nazwa.dll w katalogu wydania i uruchom ponownie. Wtyczki działają w procesie programu z uprawnieniami użytkownika. Używaj tylko zaufanych bibliotek zgodnych z Pasek.SDK. Oryginalne DLL True Launch Bar nie są obsługiwane.

Tryb --sprawdz używa tymczasowego profilu i zapisuje raport test.txt oraz podglądy PNG obok pliku EXE. Logi aplikacji znajdują się w Logi\pasek.log.

## Import z True Launch Bar

W sekcji „Skróty i grupy” wybierz „Import TLB · niezależna kopia…” i zaznacz foldery. Program odczyta kolejność z tlbdata.xml, zapisze podmenu i zweryfikuje pliki skrótów. Aplikacje docelowe pozostają w dotychczasowych lokalizacjach. Istniejącą grupę przeniesiesz przez „Uniezależnij tę grupę od TLB…”. Sprawdź wynik w „Konserwacji skrótów” i zatwierdź przyciskiem „Zastosuj”. Przed usunięciem TLB sprawdź też uruchamianie programów i zachowaj kopię oryginałów.

„Folder synchronizowany…” tworzy grupę z podmenu odczytywanym z dysku. Zachowaj jego źródło. Edycja zawartości tworzy lokalną listę. „Organizuj grupy i podmenu…” otwiera drzewo. Przeciągnij wpis na grupę lub podmenu, przytrzymaj Ctrl, aby go skopiować. Prawy przycisk otwiera polecenia wybranej pozycji.

## Edycja paska i narzędzia w 2.6.5

- Kliknij prawym przyciskiem ☰ i wybierz „Edytuj pasek”. Przeciągaj uchwyty między elementami i paskami. Kliknij uchwyt, aby zmienić odstęp, dodać separator lub usunąć element. Turkusowa krawędź reguluje rozmiar. Zatwierdź przyciskiem ✓ lub kliknij go prawym przyciskiem i anuluj zmiany.
- W menu ☰ możesz zablokować układ. W „Mysz i przeciąganie” ustawisz opóźnienie otwierania grup i dysków.
- W „Dyski” możesz wyłączyć otwieranie po najechaniu i pozostawić prawy przycisk. Lewy przycisk otwiera dysk w Eksploratorze.
- W „Wtyczki” włącz menedżer okien lub narzędzia Windows. Obie funkcje są opcjonalne.

## Menu i podmenu

Skórka paska obejmuje wszystkie poziomy menu. Jeśli skórka ma osobną grafikę menu, pasek używa jej do wyświetlania każdej listy. Gdy jej brakuje, menu korzysta z tła paska. Wyłączenie grafiki włącza kolory paska również w menu. Wczytanie czcionek, nagłówków i rozmiaru ikon z True Launch Bar nie zmienia skórki.

Wskaż folder, aby rozwinąć kolejny poziom. Środkowy przycisk otwiera folder w Eksploratorze. Esc zamyka bieżący poziom. Edycja grupy jest dostępna pod prawym przyciskiem myszy na ikonie grupy oraz w ustawieniach.


## NetSpeedTray i ikony skrótów

Uruchom NetSpeedTray z widocznym panelem. W sekcji Wtyczki zaznacz NetSpeedTray i zastosuj zmiany. Pasek przenosi oryginalne okno NST. Ustawienia i menu pozostają w NST. Uchwyt po lewej pozwala zmienić kolejność. Po wyłączeniu integracji lub zamknięciu paska panel wraca na poprzednie miejsce.

Opcja „Pokaż strzałki na ikonach skrótów” w sekcji Wygląd dotyczy paska i jego menu. Domyślnie jest wyłączona. Zmiana nie wpływa na Eksplorator Windows. Znaki rozwijania podmenu pozostają widoczne.

## Pierwsze uruchomienie na innym komputerze

Otwórz „Pierwsze uruchomienie.html” w przeglądarce. Znajdziesz tam odnośniki do .NET Desktop Runtime 10 w architekturze programu (x64 lub x86), NetSpeedTray i AIMP. Dwa ostatnie programy są opcjonalne.

W sekcji „Ogólne” możesz sprawdzić wykryte programy i ustawić autostart paska po zalogowaniu. Zapisz wybór przyciskiem „Zastosuj” lub „OK”. Autostart jest lokalny dla użytkownika Windows i nie przenosi się w profilu. Przed usunięciem programu wyłącz tę opcję.

W sekcji „Skróty i grupy” możesz wyszukać skróty z menu Start. Przy brakującym pliku rozwiń wpis i wybierz zamiennik. Zamiana zachowuje nazwę oraz ikonę i usuwa wcześniejsze argumenty uruchamiania.

## Profile i kopie zapasowe

„Zapisz profil” tworzy JSON z ustawieniami wszystkich pasków, własnymi ikonami i grafiką skórek. „Wczytaj profil” przyjmuje JSON i ZIP. Przywracanie ustawień domyślnych i kopii zmienia podgląd do czasu kliknięcia „Zastosuj” lub „OK”. „Anuluj” pozostawia aktywny układ. Autostart jest ustawieniem lokalnym Windows.

Domyślnie przed zmianą konfiguracji powstaje osobna, datowana kopia JSON. Przycisk „Zarządzaj kopiami zapasowymi” otwiera listę z opcjami tworzenia kopii bieżącego podglądu, przywracania i usuwania. Kopie nie wygasają automatycznie.

Do przeniesienia konfiguracji wybierz eksport ZIP. Archiwum zawiera także pliki z bibliotek skórek i ikon, skróty LNK, URL i APPREF-MS oraz podmenu True Launch Bar. Nie zawiera zainstalowanych aplikacji, ich ustawień zewnętrznych, zawartości zwykłych folderów ani dokumentów. Po wczytaniu ZIP pliki pozostają w nowym podfolderze katalogu Profile, również po anulowaniu podglądu. Zachowaj ten folder, jeśli korzystasz z jego skrótów. Ścieżki docelowe skrótów mogą wymagać poprawienia na innym komputerze.


## Przeciąganie skrótów

Przeciągnij skrót z pulpitu na pasek albo przytrzymaj go nad ikoną grupy. Po rozwinięciu grupy możesz najechać na podmenu i upuścić skrót w środku. W sekcji „Paski i położenie” ustawisz czas rozwijania podczas przeciągania i zwłokę zmiany podmenu. Domyślne wartości to 400 i 850 ms.

Pasek przechowuje własną kopię przypiętego skrótu .lnk. Program docelowy musi pozostać dostępny. W trybie synchronizacji zawartość menu zależy od folderu źródłowego. Przy pierwszej edycji podmenu z True Launch Bar jego aktualna lista staje się lokalną listą MF Launch Bar. Polecenie „Odepnij skrót” usuwa wpis z menu i pozostawia plik na dysku.

## Język interfejsu / Interface language

MF Launch Bar 2.6.5 ma interfejs polski i angielski. Wybierz **Ustawienia → Ogólne → Język**, zapisz ustawienia i uruchom program ponownie. Domyślna opcja używa polskiego w polskim systemie Windows i angielskiego w pozostałych systemach. Nazwy skrótów i grup zapisane w profilu pozostają w języku użytkownika. Okna systemowe i osobne aplikacje, takie jak NetSpeedTray, stosują własne ustawienia języka.

MF Launch Bar 2.6.5 supports Polish and English. Choose **Settings → General → Language**, save, and restart the app. By default the app uses Polish on Polish Windows and English elsewhere. Shortcut and group names come from your profile. Windows dialogs and standalone applications such as NetSpeedTray use their own language settings.


