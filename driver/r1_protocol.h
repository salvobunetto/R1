#ifndef R1_PROTOCOL_H
#define R1_PROTOCOL_H

#include <stddef.h>
#include <stdint.h>
#include <string.h>

/* Shared R1 HID wire framing. Transport and UI are platform-specific. */
static inline int r1_build_report(uint8_t command, const uint8_t *payload,
                                  size_t payload_size, uint8_t report[64]) {
    if (payload_size > 56 || (payload_size && !payload)) return -1;
    memset(report, 0, 64);
    report[0] = 0xa5;
    report[1] = 0x5a;
    report[3] = (uint8_t)(payload_size + 8);
    report[4] = command;
    if (payload_size) memcpy(report + 5, payload, payload_size);
    uint8_t checksum = 0;
    for (size_t i = 2; i < payload_size + 5; ++i) checksum ^= report[i];
    report[payload_size + 5] = checksum;
    report[payload_size + 6] = 13;
    report[payload_size + 7] = 10;
    return 0;
}

/* Finds the first complete, checksummed reply to command in an input buffer. */
static inline int r1_find_reply(const uint8_t *input, size_t input_size,
                                uint8_t command, uint8_t *payload,
                                size_t capacity, size_t *payload_size) {
    if (!input || !payload || !payload_size) return -1;
    for (size_t start = 0; start + 8 <= input_size; ++start) {
        if (input[start] != 0xa5 || input[start + 1] != 0x5a) continue;
        size_t length = ((size_t)input[start + 2] << 8) | input[start + 3];
        if (length < 8 || length > input_size - start || length - 8 > capacity) continue;
        if (input[start + 4] != (uint8_t)(command + 1)) continue;
        if (input[start + length - 2] != 13 || input[start + length - 1] != 10) continue;
        uint8_t checksum = 0;
        for (size_t i = 2; i < length - 3; ++i) checksum ^= input[start + i];
        if (checksum != input[start + length - 3]) continue;
        *payload_size = length - 8;
        if (*payload_size) memcpy(payload, input + start + 5, *payload_size);
        return 0;
    }
    return -1;
}

#endif
