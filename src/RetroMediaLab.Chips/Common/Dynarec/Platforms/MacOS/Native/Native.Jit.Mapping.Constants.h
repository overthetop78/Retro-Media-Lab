#ifndef RML_JIT_MAPPING_CONSTANTS_H
#define RML_JIT_MAPPING_CONSTANTS_H

#include <limits.h>
#include <stddef.h>
#include <sys/mman.h>

#define RML_JIT_RWX (PROT_READ | PROT_WRITE | PROT_EXEC)
#define RML_JIT_FLAGS (MAP_PRIVATE | MAP_ANON | MAP_JIT)

/* Virtual address reservation, not committed RAM. Each API request uses int. */
#define RML_JIT_POOL_BYTES ((size_t)INT_MAX + 1U)

#endif
