# R1 — lettore USB NFC/UHF

Questo repository separa la logica del lettore dalle interfacce delle piattaforme.

| Branch | Contenuto |
| --- | --- |
| `main` | `driver/`: framing HID, comandi verificati, decodifica UID/EPC e filtro di presenza condivisi, senza API di sistema o interfaccia grafica |
| `Mac` | Base `main` più `mac/`: trasporto IOKit, diagnostica e app AppKit |
| `Windows` | Base `main` più `windows/`: app WinForms e integrazione con le DLL R1 del produttore |

Le modifiche al protocollo condiviso vanno prima in `main`, poi riportate nei branch di piattaforma. La logica Windows esistente usa ancora i wrapper delle DLL del produttore; non è stata riscritta per chiamare il modulo C comune. Il modulo in `main` è già usato dal backend Mac per i frame e il filtro delle letture ripetute.

Il [confronto con l'implementazione Windows](https://github.com/salvobunetto/R1/blob/Windows/windows/PORTING.md) distingue i comandi e i comportamenti comuni dalle parti non ancora equivalenti.

Il dispositivo verificato su Mac è `Chainway R1_Desktop`, VID `2047`, PID `0301`, HID da 64 byte. Sono state verificate letture NFC Type A e UHF con tag reali. Log delle prove, identificativi dei tag e bundle compilati non sono pubblicati. Le DLL già presenti nel progetto Windows originale sono conservate nel solo branch `Windows`; la loro storia Git precedente resta recuperabile.

Per il test indipendente del nucleo comune: `cc -std=c11 -Wall -Wextra -Werror driver/test_driver.c -o /tmp/r1-test && /tmp/r1-test`.
