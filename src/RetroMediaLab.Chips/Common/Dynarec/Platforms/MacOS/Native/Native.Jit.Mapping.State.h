#ifndef RML_JIT_MAPPING_STATE_H
#define RML_JIT_MAPPING_STATE_H

#include <stddef.h>

typedef struct rml_jit_region {
    unsigned char *address;
    size_t bytes;
    size_t reserved_bytes;
    struct rml_jit_region *next;
} rml_jit_region;

#endif
