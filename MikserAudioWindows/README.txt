MIKSER AUDIO WINDOWS
====================

Własny mikser głośności dla Windows 10/11.

FUNKCJE
- Wykrywa sesje audio aktywne na domyślnym urządzeniu odtwarzającym Windows.
- Pokazuje osobną głośność dla każdej aplikacji.
- Pozwala zmieniać głośność i wyciszać aplikacje.
- Odświeża listę automatycznie co kilka sekund.

JAK ZBUDOWAĆ EXE
1. Zainstaluj .NET 8 SDK (nie samo .NET Runtime):
   https://dotnet.microsoft.com/download/dotnet/8.0
2. Rozpakuj całe archiwum.
3. Uruchom plik ZBUDUJ_EXE.bat.
4. Po zakończeniu gotowy program będzie tutaj:
   MikserAudioWindows\bin\Release\net8.0-windows\win-x64\publish\MikserAudioWindows.exe

Pierwsze budowanie wymaga internetu, ponieważ NuGet pobiera bibliotekę NAudio.
Późniejsze uruchamianie gotowego EXE nie wymaga instalowania .NET na komputerze.

UWAGI
- Program steruje głośnością sesji aplikacji przez Windows Core Audio.
- Aplikacja musi mieć utworzoną sesję audio, aby pojawiła się na liście.
- Niektóre aplikacje mogą pokazywać własną nazwę sesji zamiast nazwy procesu.
- Jeśli lista jest pusta, uruchom odtwarzanie dźwięku w wybranej aplikacji.
