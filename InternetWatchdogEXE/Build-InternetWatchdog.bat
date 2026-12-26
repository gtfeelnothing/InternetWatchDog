@echo off
setlocal EnableExtensions
cd /d "%~dp0"
title Build Internet Watchdog
set "DOTNET_DIR=%LOCALAPPDATA%\InternetWatchdog\dotnet"
set "PUBLISH_DIR=%~dp0Release"
if not exist "%DOTNET_DIR%\dotnet.exe" (
  echo .NET 8 SDK non trovato. Scarico e installo il necessario in locale...
  powershell -NoProfile -ExecutionPolicy Bypass -Command "$ProgressPreference='SilentlyContinue'; Invoke-WebRequest 'https://dot.net/v1/dotnet-install.ps1' -OutFile '%TEMP%\dotnet-install-iwd.ps1'; & '%TEMP%\dotnet-install-iwd.ps1' -Channel 8.0 -InstallDir '%DOTNET_DIR%'"
  if errorlevel 1 goto error
)
echo.
echo Compilazione dell'eseguibile Windows x64...
"%DOTNET_DIR%\dotnet.exe" publish "%~dp0InternetWatchdog\InternetWatchdog.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o "%PUBLISH_DIR%"
if errorlevel 1 goto error
echo.
echo Operazione completata. File creato:
echo %PUBLISH_DIR%\InternetWatchdog.exe
echo.
start "" explorer "%PUBLISH_DIR%"
pause
exit /b 0
:error
echo.
echo ERRORE durante installazione o compilazione. Controlla la connessione e riprova.
pause
exit /b 1