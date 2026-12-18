#define _DARWIN_C_SOURCE 1
#include <errno.h>
#include <stdlib.h>
#include <string.h>
#include <libkern/OSCacheControl.h>
#include "Native.Jit.Mapping.h"

static pthread_mutex_t region_gate = PTHREAD_MUTEX_INITIALIZER;
static rml_jit_region *active_region;

RML_JIT_EXPORT void *rml_jit_region_create(int bytes, void **address, int *error)
{
    if (address == NULL || error == NULL) return NULL;
    *address = NULL;
    *error = 0;
    if (bytes <= 0) { *error = EINVAL; return NULL; }
    pthread_mutex_lock(&region_gate);
    if (active_region != NULL) {
        *error = EBUSY;
        pthread_mutex_unlock(&region_gate);
        return NULL;
    }
    rml_jit_region *region = calloc(1, sizeof(*region));
    if (region == NULL) {
        *error = ENOMEM;
        pthread_mutex_unlock(&region_gate);
        return NULL;
    }
#if defined(__aarch64__) || defined(__arm64__)
    void *base = mmap(NULL, (size_t)bytes, RML_JIT_RWX, RML_JIT_FLAGS, -1, 0);
    if (base == MAP_FAILED) {
        *error = errno;
        free(region);
        pthread_mutex_unlock(&region_gate);
        return NULL;
    }
    if (!pthread_jit_write_protect_supported_np()) {
        munmap(base, (size_t)bytes);
        free(region);
        *error = ENOTSUP;
        pthread_mutex_unlock(&region_gate);
        return NULL;
    }
    pthread_jit_write_protect_np(1);
#else
    mach_vm_address_t allocated = 0;
    kern_return_t result = mach_vm_allocate(mach_task_self(), &allocated,
        (mach_vm_size_t)bytes, VM_FLAGS_ANYWHERE);
    if (result != KERN_SUCCESS) {
        *error = ENOMEM;
        free(region);
        pthread_mutex_unlock(&region_gate);
        return NULL;
    }
    result = mach_vm_protect(mach_task_self(), allocated, (mach_vm_size_t)bytes,
        FALSE, VM_PROT_READ | VM_PROT_WRITE | VM_PROT_EXECUTE);
    if (result != KERN_SUCCESS) {
        mach_vm_deallocate(mach_task_self(), allocated, (mach_vm_size_t)bytes);
        *error = EACCES;
        free(region);
        pthread_mutex_unlock(&region_gate);
        return NULL;
    }
    void *base = (void *)(uintptr_t)allocated;
#endif
    region->address = base;
    region->bytes = (size_t)bytes;
    active_region = region;
    *address = base;
    pthread_mutex_unlock(&region_gate);
    return region;
}

RML_JIT_EXPORT int rml_jit_region_write(void *opaque, int offset, const void *source, int bytes)
{
    if (opaque == NULL || offset < 0 || bytes < 0 || (bytes != 0 && source == NULL)) return EINVAL;
    pthread_mutex_lock(&region_gate);
    rml_jit_region *region = opaque;
    if (region != active_region || (size_t)offset > region->bytes ||
        (size_t)bytes > region->bytes - (size_t)offset) {
        pthread_mutex_unlock(&region_gate);
        return EINVAL;
    }
    if (bytes != 0) {
#if defined(__aarch64__) || defined(__arm64__)
        pthread_jit_write_protect_np(0);
#endif
        memcpy(region->address + (size_t)offset, source, (size_t)bytes);
#if defined(__aarch64__) || defined(__arm64__)
        pthread_jit_write_protect_np(1);
#endif
        sys_icache_invalidate(region->address + (size_t)offset, (size_t)bytes);
    }
    pthread_mutex_unlock(&region_gate);
    return 0;
}

RML_JIT_EXPORT int rml_jit_region_destroy(void *opaque)
{
    if (opaque == NULL) return 0;
    pthread_mutex_lock(&region_gate);
    rml_jit_region *region = opaque;
    if (region != active_region) {
        pthread_mutex_unlock(&region_gate);
        return EINVAL;
    }
#if defined(__aarch64__) || defined(__arm64__)
    int error = munmap(region->address, region->bytes) == 0 ? 0 : errno;
#else
    kern_return_t result = mach_vm_deallocate(mach_task_self(),
        (mach_vm_address_t)(uintptr_t)region->address, (mach_vm_size_t)region->bytes);
    int error = result == KERN_SUCCESS ? 0 : EIO;
#endif
    if (error == 0) {
        active_region = NULL;
        free(region);
    }
    pthread_mutex_unlock(&region_gate);
    return error;
}
