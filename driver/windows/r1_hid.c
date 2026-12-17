/* Windows USB transport for the shared native R1 reader. */
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <stdint.h>
#include <stdio.h>
#include <string.h>
#include "../r1_protocol.h"

typedef struct hid_device_ *R1Transport;
static int (__cdecl *hid_init_fn)(void);
static int (__cdecl *hid_exit_fn)(void);
static R1Transport (__cdecl *hid_open_fn)(unsigned short, unsigned short, const wchar_t *);
static void (__cdecl *hid_close_fn)(R1Transport);
static int (__cdecl *hid_write_fn)(R1Transport, const unsigned char *, size_t);
static int (__cdecl *hid_read_fn)(R1Transport, unsigned char *, size_t, int);
static volatile LONG stop_requested;
static HANDLE stop_event;
static HANDLE owner_process;

static void check_stop_event(void) {
    if (stop_event && WaitForSingleObject(stop_event, 0) == WAIT_OBJECT_0)
        InterlockedExchange(&stop_requested, 1);
    if (owner_process && WaitForSingleObject(owner_process, 0) == WAIT_OBJECT_0) {
        CloseHandle(owner_process);
        owner_process = NULL;
        InterlockedExchange(&stop_requested, 1);
    }
}
#define interrupted stop_requested /* The reader runs on the main thread. */

static BOOL WINAPI stop_handler(DWORD event) {
    if (event != CTRL_C_EVENT && event != CTRL_BREAK_EVENT) return FALSE;
    InterlockedExchange(&stop_requested, 1);
    return TRUE;
}

static double monotonic_seconds(void) {
    return (double)GetTickCount64() / 1000.0;
}

static void r1_pause(double seconds) {
    Sleep((DWORD)(seconds * 1000));
    check_stop_event();
}

static int exchange_with_timeout(R1Transport device, uint8_t command,
                                 const uint8_t *payload, size_t size,
                                 uint8_t *reply, size_t *reply_size, double timeout) {
    check_stop_event();
    if (interrupted) return -1;
    uint8_t report[65] = {0}; /* HIDAPI prefixes report ID zero on writes. */
    if (r1_build_report(command, payload, size, report + 1)) return -2;
    if (hid_write_fn(device, report, sizeof report) != sizeof report) return -2;

    uint8_t incoming[4096];
    size_t used = 0;
    double deadline = monotonic_seconds() + timeout;
    while (!interrupted && used + 64 <= sizeof incoming) {
        check_stop_event();
        if (interrupted) break;
        double remaining = deadline - monotonic_seconds();
        if (remaining <= 0) break;
        int ms = remaining > 0.020 ? 20 : (int)(remaining * 1000) + 1;
        int count = hid_read_fn(device, incoming + used, 64, ms);
        if (count < 0) return -2;
        if (count == 0) continue;
        used += (size_t)count;
        if (!r1_find_reply(incoming, used, command, reply, 2048, reply_size)) return 0;
    }
    return -1;
}

static int exchange(R1Transport device, uint8_t command, const uint8_t *payload,
                    size_t size, uint8_t *reply, size_t *reply_size) {
    return exchange_with_timeout(device, command, payload, size, reply, reply_size, 1.0);
}

#include "../r1_reader.h"

int wmain(int argc, wchar_t **argv) {
    setvbuf(stdout, NULL, _IONBF, 0);
    const char *modes[] = {"--version", "--nfc", "--uhf", "--nfc-continuous",
                          "--uhf-continuous", "--combined", "--power-get"};
    const char *mode = NULL;
    if (argc >= 3 && argc <= 5) {
        for (size_t i = 0; i < sizeof modes / sizeof modes[0]; ++i) {
            char input[32];
            if (WideCharToMultiByte(CP_UTF8, 0, argv[2], -1, input, sizeof input, NULL, NULL)
                && strcmp(input, modes[i]) == 0) {
                mode = modes[i];
                break;
            }
        }
    }
    if (!mode) {
        fputs("Uso: r1-hid.exe <percorso hidapi.dll> --version|--nfc|--uhf|--nfc-continuous|--uhf-continuous|--combined|--power-get [stop-event [owner-pid]]\n", stderr);
        return 64;
    }

    HANDLE mutex = CreateMutexW(NULL, FALSE, L"Global\\R1NativeReader-2047-0301");
    if (!mutex) {
        DWORD error = GetLastError();
        fprintf(stderr, "Accesso al blocco del lettore R1 non riuscito (errore %lu).\n", error);
        return error == ERROR_ACCESS_DENIED ? 5 : 3;
    }
    DWORD lock = WaitForSingleObject(mutex, 0);
    if (lock != WAIT_OBJECT_0 && lock != WAIT_ABANDONED) {
        fputs("Lettore R1 occupato da un altro processo nativo.\n", stderr);
        CloseHandle(mutex);
        return lock == WAIT_TIMEOUT ? 5 : 3;
    }

    wchar_t path[32768];
    DWORD length = GetFullPathNameW(argv[1], (DWORD)(sizeof path / sizeof path[0]), path, NULL);
    if (!length || length >= sizeof path / sizeof path[0]) return 3;
    HMODULE library = LoadLibraryExW(path, NULL,
        LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR | LOAD_LIBRARY_SEARCH_SYSTEM32);
    if (!library) {
        fprintf(stderr, "Impossibile caricare HIDAPI (errore %lu).\n", GetLastError());
        return 3;
    }

    hid_init_fn = (void *)GetProcAddress(library, "hid_init");
    hid_exit_fn = (void *)GetProcAddress(library, "hid_exit");
    hid_open_fn = (void *)GetProcAddress(library, "hid_open");
    hid_close_fn = (void *)GetProcAddress(library, "hid_close");
    hid_write_fn = (void *)GetProcAddress(library, "hid_write");
    hid_read_fn = (void *)GetProcAddress(library, "hid_read_timeout");

    if (argc >= 4) {
        stop_event = OpenEventW(SYNCHRONIZE, FALSE, argv[3]);
        if (!stop_event) {
            FreeLibrary(library);
            return 3;
        }
    }
    if (argc == 5) {
        wchar_t *end;
        unsigned long pid = wcstoul(argv[4], &end, 10);
        if (!pid || *end || !(owner_process = OpenProcess(SYNCHRONIZE, FALSE, pid))) {
            fputs("Il processo proprietario della sessione R1 non è più accessibile.\n", stderr);
            return 3;
        }
        check_stop_event();
        if (interrupted) return 0;
    }

    int status = 3;
    if (hid_init_fn && hid_exit_fn && hid_open_fn && hid_close_fn &&
        hid_write_fn && hid_read_fn && !hid_init_fn()) {
        R1Transport device = hid_open_fn(0x2047, 0x0301, NULL);
        if (device) {
            if (stop_event || SetConsoleCtrlHandler(stop_handler, TRUE)) {
                status = r1_run_reader(device, mode);
                SetConsoleCtrlHandler(stop_handler, FALSE);
            }
            hid_close_fn(device);
        } else {
            fputs("Lettore R1 assente o non accessibile.\n", stderr);
            status = 2;
        }
        hid_exit_fn();
    }
    if (stop_event) CloseHandle(stop_event);
    if (owner_process) CloseHandle(owner_process);
    FreeLibrary(library);
    ReleaseMutex(mutex);
    CloseHandle(mutex);
    return status;
}
