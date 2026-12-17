#ifndef R1_COMMANDS_H
#define R1_COMMANDS_H

#include <stddef.h>
#include <stdint.h>

enum { R1_HF_COMMAND = 0xf2, R1_UHF_INVENTORY = 0x80,
       R1_UHF_STOP = 0x8c, R1_UHF_SET_POWER = 0x10,
       R1_UHF_GET_POWER = 0x12 };

static inline void r1_power_payload(int dbm, uint8_t out[6]) {
    int hundredths = dbm * 100;
    out[0] = 0; /* temporary; do not save to nonvolatile memory */
    out[1] = 1; /* antenna */
    out[2] = out[4] = (uint8_t)(hundredths >> 8);
    out[3] = out[5] = (uint8_t)hundredths;
}

static inline int r1_parse_power(const uint8_t *reply, size_t size, int *dbm) {
    if (!reply || !dbm || size < 4 || (reply[0] != 0 && reply[0] != 1)) return -1;
    int hundredths = ((int)reply[2] << 8) | reply[3];
    if (hundredths < 500 || hundredths > 3000 || hundredths % 100) return -1;
    *dbm = hundredths / 100;
    return 0;
}

static inline int r1_hex_identifier(const uint8_t *bytes, size_t size,
                                    char *identifier, size_t capacity) {
    static const char digits[] = "0123456789ABCDEF";
    if (!bytes || !identifier || capacity == 0 || size == 0 || size > (capacity - 1) / 2) return -1;
    for (size_t i = 0; i < size; ++i) {
        identifier[i * 2] = digits[bytes[i] >> 4];
        identifier[i * 2 + 1] = digits[bytes[i] & 15];
    }
    identifier[size * 2] = 0;
    return 0;
}

static inline int r1_parse_nfc_uid(const uint8_t *reply, size_t size,
                                   char *identifier, size_t capacity) {
    if (!reply || size < 5 || reply[0] != 0x41 || reply[1] != 0) return -1;
    size_t length = reply[4];
    if ((length != 4 && length != 7 && length != 10) || size < length + 5) return -1;
    return r1_hex_identifier(reply + 5, length, identifier, capacity);
}

static inline int r1_parse_uhf_epc(const uint8_t *reply, size_t size,
                                   char *identifier, size_t capacity) {
    if (!reply || size < 7) return -1;
    size_t length = (reply[0] >> 3) * 2;
    if (!length || length > 62 || size != length + 5) return -1;
    return r1_hex_identifier(reply + 2, length, identifier, capacity);
}

#endif
