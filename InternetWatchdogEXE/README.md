# InternetWatchDog 1.0.0 — Build Package

## Italiano

### Requisiti
- Windows 10/11 a 64 bit.
- Connessione Internet al primo avvio di `Build-InternetWatchdog.bat`.
- Visual Studio non è richiesto. Se necessario, lo script BAT installa .NET 8 SDK nella cartella utente.

### Compilazione
1. Estrai l'intera cartella.
2. Fai doppio clic su `Build-InternetWatchdog.bat`.
3. Attendi il download dell'SDK e la compilazione automatica.
4. L'eseguibile verrà creato in `Release\InternetWatchdog.exe`.

### Funzionamento
- Esegue un controllo alla volta, ogni secondo.
- Verifica la connessione Internet tramite tre endpoint HTTPS indipendenti. È sufficiente una risposta valida per considerare Internet disponibile.
- Il ping del router è puramente informativo e non provoca da solo un tentativo di ripristino.
- Dopo 3 controlli Internet consecutivi falliti, tenta una sola volta di riavviare la scheda di rete per quella specifica interruzione.
- Non ripete il riavvio finché non rileva nuovamente una connessione Internet funzionante.
- Include dashboard scura, icona nell'area di notifica, notifiche, log e avvio con Windows.
- File di log: `%LOCALAPPDATA%\InternetWatchdog\watchdog.log`.

### Permessi
L'applicazione non richiede privilegi amministrativi all'avvio. Quando è necessario ripristinare la scheda di rete, Windows chiede l'autorizzazione tramite UAC. Se la richiesta viene rifiutata, il tentativo di ripristino non viene eseguito.

### Nota
Questo pacchetto contiene il codice sorgente e lo script per la compilazione automatica su Windows. Il file EXE non è incluso: deve essere generato su Windows eseguendo il file BAT.

---

## English

### Requirements
- 64-bit Windows 10/11.
- An Internet connection is required the first time `Build-InternetWatchdog.bat` is run.
- Visual Studio is not required. If needed, the BAT script installs the .NET 8 SDK in the user's profile folder.

### Building
1. Extract the entire folder.
2. Double-click `Build-InternetWatchdog.bat`.
3. Wait for the SDK download and automatic build to complete.
4. The executable will be created at `Release\InternetWatchdog.exe`.

### How It Works
- Runs one connectivity check at a time, every second.
- Checks Internet connectivity through three independent HTTPS endpoints. A single valid response is enough to consider the Internet connection available.
- The router ping is informational only and does not trigger recovery by itself.
- After 3 consecutive failed Internet checks, the application makes a single attempt to restart the network adapter for that specific outage.
- It will not attempt another restart until a working Internet connection is detected again.
- Includes a dark dashboard, system tray icon, notifications, logging, and Windows startup support.
- Log file: `%LOCALAPPDATA%\InternetWatchdog\watchdog.log`.

### Permissions
The application does not require administrator privileges at startup. When network-adapter recovery is needed, Windows asks for permission through UAC. If the request is denied, the recovery attempt is not performed.

### Note
This package contains the source code and the automatic Windows build script. The executable is not included; it must be generated on Windows by running the BAT file.