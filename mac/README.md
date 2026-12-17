# Mac

`app/main.swift` contiene soltanto interfaccia AppKit, tastiera virtuale e gestione del processo helper. `diagnostics/r1_hid.c` apre il lettore tramite IOKit; `diagnostics/reader_io.h` invia i comandi tramite il trasporto IOKit in `driver/macos/`. Il ciclo di lettura in `driver/r1_reader.h` è condiviso con il lettore HID Windows.

Su Apple Silicon con Xcode Command Line Tools: `cd mac/app && bash build.sh`. L'app prodotta è `mac/app/R1 Lettore.app`. Per digitare in altre app, concedere **Accessibilità** a quel bundle in Impostazioni di Sistema → Privacy e sicurezza. La firma ad hoc cambia a ogni ricompilazione e può richiedere una nuova autorizzazione. Non ricompilare l'app in uso solo per consultare i sorgenti.

Le modalità CLI dell'helper sono `--version`, `--nfc`, `--uhf`, `--nfc-continuous`, `--uhf-continuous`, `--combined`, `--power-get`, `--power-check` e `--sound-check`. Lo slider UHF applica temporaneamente 5–30 dBm durante la lettura e tenta di ripristinare il valore precedente. La potenza NTAG/HF non è regolabile con i comandi R1 verificati finora.

Questa versione deriva dall'app verificata sul Mac M4, ma l'estrazione del framing nel modulo comune richiede una nuova prova hardware. La build non modifica il bundle originale in `R1-Mac-M4-diagnostica/mac-app`.
