# R1 Keyboard Emulator

R1 Keyboard Emulator è un’applicazione Windows Forms che usa il lettore USB R1 per leggere tag RFID UHF e NFC HF. L’app invia il codice letto al campo attivo di un altro programma come se fosse digitato da tastiera, seguito da **Invio**. Per RFID invia l’EPC. Per NFC invia l’UID così come viene letto dal tag.

## Prerequisiti

- Windows, SDK .NET 8 e Visual Studio 2022 o Build Tools con gli strumenti C++ x86/x64 per compilare. Per eseguire l’app serve il runtime .NET Desktop 8 a 32 bit (x86), anche su Windows a 64 bit.
- Un lettore R1 collegato via USB e un tag RFID UHF o NFC HF compatibile per provare la lettura.

## Compilazione e avvio

In PowerShell, clona il repository, compila la soluzione in configurazione Release e avvia l’app.

```powershell
git clone --branch Windows https://github.com/salvobunetto/R1.git
cd R1\windows
dotnet build .\R1KeyboardEmulator.sln -c Release
& '.\bin\Release\net8.0-windows\win-x86\R1KeyboardEmulator.exe'
```

Puoi anche aprire `R1KeyboardEmulator.sln` in Visual Studio con il carico di lavoro **Sviluppo desktop .NET** e avviare con **F5**. La build compila `r1-hid.exe` e copia `hidapi.dll` accanto all'app. Il lettore usa gli stessi comandi, parser e filtri NFC/UHF dell'app Mac.

WinForms usa la stessa DLL del [client per Retail](Retail/README.md) per controllare il Core C condiviso.

## Utilizzo

1. Collega il lettore R1 e avvia l’app. Nella scheda **Lettura**, verifica che il lettore risulti connesso. Se viene scollegato, l’app tenta di riconnetterlo automaticamente.
2. Seleziona **RFID (UHF)**, **NFC (HF)** o entrambe le modalità.
3. Porta il cursore nel campo di destinazione, ad esempio in Blocco note, poi avvicina il tag al lettore. Il codice viene digitato nel campo attivo e seguito da Invio.
4. Nell’app, usa **Copia** per copiare l’ultimo codice o **Mostra storico** per vedere ora, tipo e codice delle letture della sessione.

Nella scheda **Lettura**, **Disconnetti** ferma la lettura e i tentativi automatici. **Connetti** riprende la lettura con le modalità selezionate in **Impostazioni**. **Riavvia servizio** chiude e riavvia la sessione corrente. Lo stato sopra i comandi indica quando il lettore è pronto oppure in attesa.

La scheda **Log servizio** mostra problemi, tentativi di riavvio e ripristini. In caso di errore del processo di lettura l'app prova un riavvio automatico. Se l'errore si ripete, segnala il problema e ferma la lettura. Se invece il lettore USB risulta assente o occupato, la riconnessione resta attiva.

La scheda **Impostazioni** salva le modalità abilitate in `%APPDATA%\R1KeyboardEmulator\reader-settings.json`. Gli intervalli e il filtro dei duplicati sono quelli del nucleo comune. Le vecchie preferenze sui ritardi vengono ignorate. Quando cambi modalità o chiudi l'app, la sessione corrente riceve il segnale di arresto e ha tempo di chiudere l'inventario UHF.
