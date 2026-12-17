#ifndef R1_PRESENCE_H
#define R1_PRESENCE_H

#include <string.h>

/* Single-tag presence: tolerate brief misses and rearm after confirmed absence. */
typedef struct { char id[125]; double seen; unsigned misses; } Presence;

static inline int presence_observe(Presence *p, const char *id, double now) {
    if (id && *id) {
        size_t length = strlen(id);
        if (length >= sizeof p->id) return 0;
        int fresh = strcmp(p->id, id) != 0;
        memcpy(p->id, id, length + 1);
        p->seen = now;
        p->misses = 0;
        return fresh;
    }
    if (p->id[0]) ++p->misses;
    return 0;
}
static inline int presence_due(const Presence *p, double now) {
    return p->id[0] && p->misses >= 3 && now - p->seen >= 1.0;
}
static inline void presence_clear(Presence *p) {
    p->id[0] = 0;
    p->misses = 0;
}

#endif
