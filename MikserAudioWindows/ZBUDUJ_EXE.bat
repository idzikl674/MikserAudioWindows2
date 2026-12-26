@echo off
chcp 65001 >nul
title Budowanie Miksera Audio
cd /d "%~dp0MikserAudioWindows"

echo ==========================================
echo       MIKSER AUDIO - BUDOWANIE EXE
echo ==========================================
echo.
where dotnet >nul 2>nul
if errorlevel 1 (
  echo Nie znaleziono .NET SDK.
  echo Zainstaluj .NET 8 SDK: https://dotnet.microsoft.com/download/dotnet/8.0
  pause
  exit /b 1
)

dotnet publish MikserAudioWindows.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
if errorlevel 1 (
  echo.
  echo Budowanie nie powiodlo sie. Sprawdz komunikaty powyzej.
  pause
  exit /b 1
)

echo.
echo GOTOWE!
echo Plik EXE:
echo %CD%\bin\Release\net8.0-windows\win-x64\publish\MikserAudioWindows.exe
pause
