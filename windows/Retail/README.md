# R1.Retail per applicazioni Windows

La DLL .NET 8 usa lo stesso `r1-hid.exe` di WinForms. Il lettore nativo include `driver/r1_reader.h` e gli stessi comandi, parser e filtri C usati dall'app macOS. Retail gestisce l'interfaccia, il salvataggio delle impostazioni e l'elaborazione dei tag.

## Installazione

Scarica [R1.Retail-windows.zip](distribution/R1.Retail-windows.zip) e decomprimilo in una cartella. Puoi anche usare l'artefatto **R1.Retail-windows** delle build GitHub Actions sul ramo `Windows` o compilare da sorgente con gli strumenti Visual Studio C++ x86/x64.

```powershell
dotnet build windows/Retail/R1.Retail.csproj -c Release
```

Aggiungi un riferimento a `R1.Retail.dll` nel progetto Retail e copia `r1-hid.exe` e `hidapi.dll` accanto all'eseguibile di Retail. Il codice .NET è AnyCPU e il lettore nativo è un processo Windows x86 separato. Per usare una cartella diversa passa `nativeDirectory` al costruttore. Un riferimento diretto a `R1.Retail.csproj` copia anche i due file nativi durante la build.

## Integrazione

```csharp
using R1.Retail;

// Mantieni questa istanza per tutta la durata dell'applicazione.
await using var reader = new ReaderClient("Retail");
reader.TagReceived += tag => Console.WriteLine($"{tag.Type} {tag.Code}");
reader.StateChanged += state => Console.WriteLine($"R1: {state}");
reader.LogReceived += log =>
    Console.WriteLine($"{log.Timestamp:O} {log.Level} {log.Code} {log.Message} " +
                      $"[{log.Owner?.Application}, PID {log.Owner?.ProcessId}, {log.Owner?.AcquiredAt:O}]");

await reader.ConnectAsync(ReadingMode.Both);
// Mantieni attiva l'applicazione prima di uscire dallo scope di reader.
```

| Operazione | API |
| --- | --- |
| Avvio e modalità iniziale | `ConnectAsync(ReadingMode.Nfc)`, `Rfid` o `Both` |
| Cambio modalità | `SetModeAsync(mode)`. Se la lettura è attiva, riavvia la sessione nella nuova modalità. |
| Riavvio della lettura | `RestartAsync()` |
| Disconnessione manuale | `DisconnectAsync()`. Sospende anche i tentativi automatici. |
| Riconnessione manuale | `ReconnectAsync()`, con l'ultima modalità impostata |
| Chiusura di Retail | Attendi `DisposeAsync()` durante la chiusura. Il processo nativo rileva anche la terminazione del processo Retail. |

`ConnectAsync` avvia i tentativi di connessione. Lo stato `Reading` conferma che il lettore è pronto. Un errore del processo nativo attiva un riavvio automatico (`Restarting`, log `AutomaticRestart`). Se l'errore si ripete, il client ferma la lettura e segnala `Faulted` con il log `AutomaticRestartFailed`. Retail può riprovare con `RestartAsync()`. Se il lettore USB rimane assente o occupato, il client registra il problema e continua ad attendere il lettore. Le letture espongono l'UID NFC e l'EPC RFID del Core. Gli eventi sono emessi da un thread in background. Per modificare una UI, inoltrali al suo dispatcher. Evita attese sincrone dei comandi del lettore dentro un evento.

## Proprietà e diagnostica

WinForms e Retail condividono l'accesso esclusivo al lettore. Tra applicazioni che usano la DLL con lo stesso account Windows, `ReaderBusy` espone app, PID e ora di acquisizione della sessione attiva. Se il processo precedente è terminato senza chiudere la sessione, `PreviousSessionUnclean` espone i suoi dati al prossimo avvio. Il blocco nativo protegge anche tra sessioni Windows e segnala con `NativeReaderBusy` un processo concorrente per cui la DLL non dispone dei dati del proprietario. Un lettore assente o aperto da software di terze parti può essere segnalato come `ReaderUnavailable`, perché HIDAPI non restituisce l'identità di quell'applicazione.

`LogReceived` espone gli eventi di diagnostica, l'output del trasporto e, quando disponibile, il codice di uscita nativo. Collega l'evento al logger di Retail per conservarli.
