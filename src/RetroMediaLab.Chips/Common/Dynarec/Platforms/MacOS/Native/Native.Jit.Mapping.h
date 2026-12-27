#ifndef RML_JIT_MAPPING_H
#define RML_JIT_MAPPING_H

#define RML_JIT_EXPORT __attribute__((visibility("default")))

RML_JIT_EXPORT void *rml_jit_region_create(int bytes, void **address, int *error);
RML_JIT_EXPORT int rml_jit_region_write(void *region, int offset, const void *source, int bytes);
RML_JIT_EXPORT int rml_jit_region_destroy(void *region);

#endif
