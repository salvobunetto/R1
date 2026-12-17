# Lettore Windows con protocollo condiviso

Aprire il prompt **x86 Native Tools** di Visual Studio e compilare dalla radice:

```bat
cl /nologo /std:c11 /O2 /W4 /Fe:r1-hid.exe driver\windows\r1_hid.c
r1-hid.exe windows\hidapi.dll --version
r1-hid.exe windows\hidapi.dll --combined
```

La DLL HIDAPI già presente nel branch Windows è a 32 bit. Per altre architetture usare un eseguibile e una DLL HIDAPI della stessa architettura. Il parametro accetta un percorso esplicito, anche assoluto. Arrestare eventuali altre sessioni prima di avviare il lettore. Terminare con Ctrl+C per lo stop UHF e il ripristino delle impostazioni temporanee.

Le modalità NFC, UHF e combinata usano lo stesso codice C dell'helper Mac e producono gli stessi eventi UID ed EPC. Il trasporto Windows aggiunge il byte report ID zero richiesto da HIDAPI.

`legacy/` conserva il backend C# e i wrapper della DLL del produttore come riferimento. L'app WinForms esistente continua a usare quel backend sul suo branch. Il lettore HID condiviso è disponibile come eseguibile separato.
