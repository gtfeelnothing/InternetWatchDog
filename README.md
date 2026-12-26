# InternetWatchDog

**Versione iniziale: 1.0.0**

InternetWatchDog è un piccolo progetto personale per monitorare la connettività Internet su Windows e tentare automaticamente il ripristino della scheda di rete quando la connessione risulta persa.

L'idea e i requisiti del progetto sono dell'autore; lo sviluppo è stato realizzato con il supporto dell'intelligenza artificiale, con indicazioni e test pratici forniti dall'autore.

## Funzionalità

- Controllo periodico della connettività Internet tramite tre endpoint HTTPS indipendenti.
- Una risposta valida da almeno un endpoint è sufficiente per considerare Internet raggiungibile.
- Il ping del router è informativo e non determina da solo lo stato di Internet.
- Dopo tre controlli consecutivi falliti, viene tentato un singolo riavvio della scheda di rete per quel disservizio.
- Nessun nuovo tentativo di riavvio viene eseguito finché la connessione non viene ripristinata.
- Interfaccia scura, area di notifica, notifiche, log e avvio con Windows.

## Requisiti

- Windows 10 o Windows 11 a 64 bit.
- Connessione Internet al primo avvio, se è necessario installare .NET.
- Non è necessario installare Visual Studio.

## Compilazione

1. Estrai il pacchetto sorgente.
2. Esegui `Build-InternetWatchdog.bat`.
3. Attendi il completamento dell'eventuale installazione locale di .NET 8 SDK e della compilazione.
4. Troverai l'eseguibile in `Release\\InternetWatchdog.exe`.

Lo script installa .NET 8 SDK in una cartella del profilo utente, se non è già disponibile, e compila un eseguibile autonomo per Windows x64.

## Log e autorizzazioni

Il file di log viene salvato in:

`%LOCALAPPDATA%\\InternetWatchdog\\watchdog.log`

L'applicazione non richiede privilegi amministrativi all'avvio. Windows può mostrare la richiesta UAC quando è necessario intervenire sulla scheda di rete.

## Contenuto del pacchetto

Il pacchetto distribuito contiene i sorgenti e lo script di compilazione. L'eseguibile non è incluso: viene generato localmente eseguendo il file BAT.

---

# InternetWatchDog (English)

**Initial release: 1.0.0**

InternetWatchDog is a small personal project that monitors Internet connectivity on Windows and attempts to recover the network adapter when the connection is lost.

The original idea and requirements come from the author. Development was carried out with AI assistance, guided by the author's instructions and practical testing feedback.

## Features

- Periodic connectivity checks using three independent HTTPS endpoints.
- A valid response from at least one endpoint is enough to consider the Internet reachable.
- Router ping is informational and does not determine Internet availability by itself.
- After three consecutive failed checks, the app attempts a single network-adapter restart for that outage.
- No further adapter restart is attempted until connectivity has been restored.
- Dark interface, system tray, notifications, logs, and Windows startup support.

## Requirements

- Windows 10 or Windows 11, 64-bit.
- Internet access on first run if .NET needs to be installed.
- Visual Studio is not required.

## Build

1. Extract the source package.
2. Run `Build-InternetWatchdog.bat`.
3. Wait for the optional local .NET 8 SDK installation and build to complete.
4. The executable will be available at `Release\\InternetWatchdog.exe`.

If needed, the script installs .NET 8 SDK in the current user's profile and builds a self-contained Windows x64 executable.

## Logs and permissions

The log file is stored at:

`%LOCALAPPDATA%\\InternetWatchdog\\watchdog.log`

The application does not require administrator privileges at startup. Windows may display a UAC prompt when network-adapter recovery is required.

## Package contents

The source package includes the application source code and build script. The executable is not included; it is generated locally by running the BAT file.

---

No open-source license is currently included. All rights remain with the author unless otherwise stated.
