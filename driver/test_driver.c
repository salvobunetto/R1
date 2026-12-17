#include <assert.h>
#include <string.h>
#include "r1_protocol.h"
#include "r1_presence.h"
#include "r1_commands.h"

#include "r1_uhf_presence.h"

static int removals;
static void check_removed(const char *id) {
    assert(strcmp(id, "AA") == 0);
    ++removals;
}

static void test_multi_epc(void) {
    R1UhfPresence state = {0};
    for (int i = 0; i < 40; ++i)
        assert(r1_uhf_poll(&state, i % 2 ? "BB" : "AA", i * 0.3, check_removed) == (i < 2));
    for (int i = 12; i <= 21; ++i)
        assert(r1_uhf_poll(&state, "BB", i, check_removed) == 0);
    assert(removals == 1);
    assert(r1_uhf_poll(&state, "AA", 22, check_removed) == 1);
    assert(r1_uhf_poll(&state, "BB", 22.1, NULL) == 0);
    for (int i = 23; i <= 25; ++i) r1_uhf_poll(&state, NULL, i, NULL);
    assert(!state.head);
    r1_uhf_clear(&state);
}

int main(void) {
    test_multi_epc();
    uint8_t report[64], reply[64], payload[64];
    size_t size = 0;
    const uint8_t version[] = {2};
    assert(r1_build_report(0xf2, version, 1, report) == 0);
    const uint8_t expected[] = {0xa5,0x5a,0x00,0x09,0xf2,0x02,0xf9,13,10};
    assert(memcmp(report, expected, sizeof expected) == 0);
    assert(r1_build_report(0x10, NULL, 1, report) == -1);
    assert(r1_build_report(0x10, NULL, 57, report) == -1);
    const uint8_t valid[] = {0xa5,0x5a,0x00,0x0a,0xf3,0x03,0x00,0xfa,13,10};
    memcpy(reply, valid, sizeof valid);
    assert(r1_find_reply(reply, sizeof valid, 0xf2, payload, sizeof payload, &size) == 0);
    assert(size == 2 && payload[0] == 3 && payload[1] == 0);
    reply[7] ^= 1;
    assert(r1_find_reply(reply, sizeof valid, 0xf2, payload, sizeof payload, &size) == -1);
    uint8_t power_payload[6]; int dbm = 0;
    r1_power_payload(24, power_payload);
    const uint8_t power_expected[] = {0,1,0x09,0x60,0x09,0x60};
    assert(memcmp(power_payload,power_expected,6)==0);
    const uint8_t power_reply[] = {0,1,0x09,0xc4,0x09,0xc4};
    assert(r1_parse_power(power_reply,sizeof power_reply,&dbm)==0 && dbm==25);
    char identifier[125];
    const uint8_t nfc[] = {0x41,0,0,0,4,0x01,0x02,0xab,0xcd};
    assert(r1_parse_nfc_uid(nfc,sizeof nfc,identifier,sizeof identifier)==0);
    assert(strcmp(identifier,"0102ABCD")==0);
    const uint8_t uhf[] = {0x08,0,0xe2,0x80,0,0,0};
    assert(r1_parse_uhf_epc(uhf,sizeof uhf,identifier,sizeof identifier)==0);
    assert(strcmp(identifier,"E280")==0);
    Presence p = {0};
    assert(presence_observe(&p, "ABCD", 0) == 1);
    assert(presence_observe(&p, "ABCD", 0.2) == 0);
    presence_observe(&p, "", 1.1); presence_observe(&p, "", 1.2); presence_observe(&p, "", 1.3);
    assert(presence_due(&p, 1.3));
    presence_clear(&p);
    assert(presence_observe(&p, "ABCD", 1.4) == 1);
}
