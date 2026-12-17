# R1 — lettore USB NFC/UHF

Questo repository separa la logica del lettore dalle interfacce delle piattaforme.

| Branch | Contenuto |
| --- | --- |
| `main` | `driver/`: nucleo C e trasporti Mac e Windows, più il backend Windows originale come riferimento |
| `Mac` | Base `main` più app AppKit e diagnostica |
| `Windows` | Base `main` più app WinForms e trasporto HIDAPI |

Il lettore HID nativo Windows e l'helper dell'app Mac compilano lo stesso codice C per comandi, risposte, scansione combinata e filtro delle letture. I trasporti usano rispettivamente HIDAPI e IOKit. WinForms avvia il lettore HID condiviso. I wrapper della DLL del produttore sono conservati come riferimento. Il [README del lettore Windows](driver/windows/README.md) spiega come compilare e provare il percorso HID condiviso.

Il [confronto con l'implementazione Windows](https://github.com/salvobunetto/R1/blob/Windows/windows/PORTING.md) distingue i comandi e i comportamenti comuni dalle parti non ancora equivalenti.

Il dispositivo verificato su Mac è `Chainway R1_Desktop`, VID `2047`, PID `0301`, HID da 64 byte. Sono state verificate letture NFC Type A e UHF con tag reali. Log delle prove, identificativi dei tag e bundle compilati non sono pubblicati. Le DLL già presenti nel progetto Windows originale sono conservate nel solo branch `Windows`; la loro storia Git precedente resta recuperabile.

Per il test indipendente del nucleo comune: `cc -std=c11 -Wall -Wextra -Werror driver/test_driver.c -o /tmp/r1-test && /tmp/r1-test`.
