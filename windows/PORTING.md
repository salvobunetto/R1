# Confronto tra nucleo comune e app Windows originale

La partenza è lo stesso lettore R1 USB. Il branch `main` descrive frame HID e risposte osservati sul dispositivo; Windows usa le funzioni esportate da `UHFAPI.dll`, che incapsulano il trasporto. Le due implementazioni non condividono ancora lo stesso binario di driver.

| Aspetto | Nucleo `main` e Mac | Windows originale |
| --- | --- | --- |
| USB | VID 2047, PID 0301, report HID da 64 byte osservati su Mac | `UsbOpen` della DLL R1; identificazione interna alla DLL, quindi il filtro VID/PID non è visibile nel C# |
| NFC Type A | `HFActivateTypeA` con modalità `0x52`, UID 4/7/10 byte validato | `GetBestUID()` usa `HFActivateTypeA(0x52)` e valida UID 4/7/10 byte: stesso punto di partenza funzionale |
| UHF | Inventario singolo con comando grezzo `0x80/0064`, risposta EPC verificata e stop `0x8c` | `UHFInventory` + `UHF_GetReceived_EX` + `UHFStopGet` tramite DLL; stesso obiettivo, ma equivalenza esatta dei frame interni della DLL non verificata |
| Potenza UHF | Comandi grezzi `0x12` lettura e `0x10` impostazione temporanea, 5–30 dBm | `UHFGetPower` e `UHFSetPower(save: false)`, 5–30 dBm: parametri corrispondenti |
| Nuova lettura dello stesso tag | Singolo tag, tre mancate letture e almeno 1 s prima di riarmare | Filtro per tag con timeout UHF 900 ms e NFC 550 ms, più soppressione ripetizioni; comportamento simile ma non identico |
| Testo inviato | Mac digita UID/EPC esadecimale | Windows digita EPC; per NFC antepone `C` all'UID secondo il suo README |

La decodifica EPC di `main` opera sul frame grezzo R1; quella C# opera sul buffer già rielaborato dalla DLL. Non vanno sostituite una con l'altra senza una prova Windows con hardware e confronto dei byte ricevuti. Il modulo condiviso è già usato dal backend Mac, ma l'app Windows resta sul suo SDK nativo fino a una migrazione verificata.
