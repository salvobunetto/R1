# R1 Keyboard Emulator

R1 Keyboard Emulator è un’applicazione Windows Forms che usa il lettore USB R1 per leggere tag RFID UHF e NFC HF. L’app invia il codice letto al campo attivo di un altro programma come se fosse digitato da tastiera, seguito da **Invio**. Per RFID invia l’EPC. Per NFC invia l’UID preceduto da `C`.

## Prerequisiti

- Windows e .NET 8 SDK per compilare. Per eseguire l’app serve il runtime .NET Desktop 8 a 32 bit (x86), anche su Windows a 64 bit.
- Un lettore R1 collegato via USB e un tag RFID UHF o NFC HF compatibile per provare la lettura.

## Compilazione e avvio

In PowerShell, clona il repository, compila la soluzione in configurazione Release e avvia l’app.

```powershell
git clone --branch Windows https://github.com/salvobunetto/R1.git
cd R1
dotnet build .\windows\R1KeyboardEmulator.sln -c Release
& '.\windows\bin\Release\net8.0-windows\R1KeyboardEmulator.exe'
```

Puoi anche aprire `R1KeyboardEmulator.sln` in Visual Studio con il carico di lavoro **Sviluppo desktop .NET** e avviare con **F5**. Il progetto compila per x86 e copia `hidapi.dll`, `UHFAPI.dll` e `UHFControl.dll` nella cartella di output. Tieni queste DLL accanto all’eseguibile.

## Utilizzo

1. Collega il lettore R1 e avvia l’app. Nella scheda **Lettura**, verifica che il lettore risulti connesso. Se viene scollegato, l’app tenta di riconnetterlo automaticamente.
2. Seleziona **RFID (UHF)**, **NFC (HF)** o entrambe le modalità.
3. Porta il cursore nel campo di destinazione, ad esempio in Blocco note, poi avvicina il tag al lettore. Il codice viene digitato nel campo attivo e seguito da Invio.
4. Nell’app, usa **Copia** per copiare l’ultimo codice o **Mostra storico** per vedere ora, tipo e codice delle letture della sessione.

Nella scheda **Impostazioni** puoi regolare, in millisecondi, l’intervallo tra i tentativi di lettura e il tempo durante il quale una nuova lettura dello stesso tag viene ignorata. **Reset default** ripristina i valori iniziali. Le impostazioni vengono salvate in `%APPDATA%\R1KeyboardEmulator\reader-settings.json`.

In modalità NFC + RFID il lettore alterna le due radio sulla stessa connessione USB. Il segnale sonoro RFID viene richiesto alla fine della finestra di inventario, prima della lettura NFC. Con solo RFID usa il suono di sistema, così non deve fermare e riavviare l'inventario per ogni tag. Il suono di sistema è anche il ripiego quando il buzzer del lettore non risponde.

Non usare l'emulatore insieme a Gestionale o Retail sullo stesso R1.

## Test senza lettore

Dalla radice del repository:

```powershell
dotnet run --project .\tests\windows-reader\ReaderChecks.csproj -c Release
```

Il test usa un SDK simulato: verifica il passaggio tra le modalità, la mancata sovrapposizione delle radio, il beep dopo una lettura e il recupero se il vecchio ciclo tarda a chiudersi. Per il collaudo USB, prova anche con il lettore reale nelle tre modalità, cambiando modalità a lettore collegato.
