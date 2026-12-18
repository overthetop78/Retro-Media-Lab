#ifndef RML_JIT_MAPPING_H
#define RML_JIT_MAPPING_H

#include <stddef.h>
#include <stdint.h>
#include <pthread.h>
#include <sys/mman.h>
#include <mach/mach.h>
#include <mach/mach_vm.h>

#define RML_JIT_EXPORT __attribute__((visibility("default")))
#define RML_JIT_RWX (PROT_READ | PROT_WRITE | PROT_EXEC)
#define RML_JIT_FLAGS (MAP_PRIVATE | MAP_ANON | MAP_JIT)

typedef struct rml_jit_region {
    unsigned char *address;
    size_t bytes;
} rml_jit_region;

RML_JIT_EXPORT void *rml_jit_region_create(int bytes, void **address, int *error);
RML_JIT_EXPORT int rml_jit_region_write(void *region, int offset, const void *source, int bytes);
RML_JIT_EXPORT int rml_jit_region_destroy(void *region);

#endif
