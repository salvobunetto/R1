#ifndef R1_UHF_PRESENCE_H
#define R1_UHF_PRESENCE_H

#include <stdlib.h>
#include <string.h>

/* One entry per EPC observed in this session. Time is monotonic seconds. */
typedef struct R1ActiveEpc {
    struct R1ActiveEpc *next;
    char epc[125];
    double last_seen;
    unsigned misses;
} R1ActiveEpc;

typedef struct {
    R1ActiveEpc *head;
    unsigned empty_polls;
} R1UhfPresence;

/* Call once per completed, connected poll. NULL means no valid EPC.
   Returns 1 for an arrival, 0 for no arrival, -1 on allocation/input error. */
static inline int r1_uhf_poll(R1UhfPresence *state, const char *epc, double now,
                              void (*removed)(const char *)) {
    if (epc && (!*epc || strlen(epc) >= sizeof state->head->epc)) return -1;
    if (epc) state->empty_polls = 0;
    else if (state->empty_polls < 3) ++state->empty_polls;
    int seen = 0;
    R1ActiveEpc **link = &state->head;
    while (*link) {
        R1ActiveEpc *tag = *link;
        if (epc && strcmp(tag->epc, epc) == 0) {
            tag->last_seen = now;
            tag->misses = 0;
            seen = 1;
        } else {
            if (tag->misses < 3) ++tag->misses;
            /* A single inventory may return a neighbour even if this tag
               is still present. Allow longer gaps in an occupied field. */
            double grace = state->empty_polls >= 3 ? 1.0 : 8.0;
            if (tag->misses >= 3 && now - tag->last_seen >= grace) {
                if (removed) removed(tag->epc);
                *link = tag->next;
                free(tag);
                continue;
            }
        }
        link = &tag->next;
    }
    if (!epc || seen) return 0;
    R1ActiveEpc *tag = calloc(1, sizeof *tag);
    if (!tag) return -1;
    strcpy(tag->epc, epc);
    tag->last_seen = now;
    tag->next = state->head;
    state->head = tag;
    return 1;
}

static inline void r1_uhf_clear(R1UhfPresence *state) {
    while (state->head) {
        R1ActiveEpc *tag = state->head;
        state->head = tag->next;
        free(tag);
    }
    state->empty_polls = 0;
}
#endif
