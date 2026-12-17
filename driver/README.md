# Nucleo condiviso

`r1_protocol.h` costruisce un report HID da 64 byte e valida le risposte R1: intestazione `A5 5A`, lunghezza big-endian, comando di risposta `comando + 1`, checksum XOR, terminatore CR/LF. Non apre la porta USB.

`r1_presence.h` filtra duplicati di un singolo tag e riabilita una lettura dopo tre mancate rilevazioni e almeno un secondo dall'ultima presenza. È logica applicativa indipendente da macOS e Windows.

`r1_commands.h` definisce i comandi R1 verificati, codifica il valore temporaneo UHF e decodifica UID NFC Type A ed EPC UHF con controlli sulle lunghezze.

Queste due intestazioni sono C11, senza dipendenze di sistema. `test_driver.c` verifica costruzione, validazione e filtro di presenza offline. Il codice non è un driver kernel e non costituisce da solo una prova hardware.

In lettura continua UHF, r1_uhf_presence.h segue separatamente ogni EPC. La prima osservazione genera un evento. Ogni nuova osservazione rinnova la presenza. Servono almeno tre osservazioni mancate e otto secondi senza vedere quell’EPC per riarmarlo mentre altri tag vengono letti. Dopo tre scansioni vuote il limite scende a un secondo. La rimozione è stimata dalle letture radio.

r1_reader.h contiene il ciclo NFC/UHF comune, inclusa la modalità combinata, e delega l'I/O al trasporto. Il Mac usa macos/r1_iokit.h. Windows usa windows/r1_hid.c e HIDAPI. L'helper Windows e quello Mac condividono framing, comandi, parser e filtri. Vedi le istruzioni nel [README Windows](windows/README.md).
