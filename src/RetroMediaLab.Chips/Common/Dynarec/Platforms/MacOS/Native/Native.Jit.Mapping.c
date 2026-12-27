#define _DARWIN_C_SOURCE 1
#include <errno.h>
#include <stdlib.h>
#include <stdint.h>
#include <string.h>
#include <unistd.h>
#include <pthread.h>
#include <mach/mach.h>
#include <mach/mach_vm.h>
#include <libkern/OSCacheControl.h>
#include "Native.Jit.Mapping.h"
#include "Native.Jit.Mapping.Constants.h"
#include "Native.Jit.Mapping.State.h"

static pthread_mutex_t region_gate = PTHREAD_MUTEX_INITIALIZER;
static rml_jit_region *regions;
#if defined(__aarch64__) || defined(__arm64__)
static unsigned char *jit_pool;
#endif

/* Called under region_gate; compare opaque handles before dereferencing them. */
static rml_jit_region **find_region(void *opaque)
{
    rml_jit_region **link = &regions;
    while (*link != NULL && *link != opaque) link = &(*link)->next;
    return link;
}

RML_JIT_EXPORT void *rml_jit_region_create(int bytes, void **address, int *error)
{
    if (address == NULL || error == NULL) return NULL;
    *address = NULL;
    *error = 0;
    if (bytes <= 0) { *error = EINVAL; return NULL; }
    size_t page_bytes = (size_t)getpagesize();
    size_t reserved = ((size_t)bytes + page_bytes - 1) / page_bytes * page_bytes;
    rml_jit_region *region = calloc(1, sizeof(*region));
    if (region == NULL) { *error = ENOMEM; return NULL; }
    pthread_mutex_lock(&region_gate);
#if defined(__aarch64__) || defined(__arm64__)
    if (!pthread_jit_write_protect_supported_np()) {
        *error = ENOTSUP;
        goto failed;
    }
    if (jit_pool == NULL) {
        void *base = mmap(NULL, RML_JIT_POOL_BYTES, RML_JIT_RWX,
            RML_JIT_FLAGS, -1, 0);
        if (base == MAP_FAILED) {
            *error = errno;
            goto failed;
        }
        jit_pool = base;
    }
    size_t offset = 0;
    rml_jit_region **link = &regions;
    while (*link != NULL) {
        size_t next_offset = (size_t)((*link)->address - jit_pool);
        if (reserved <= next_offset - offset) break;
        offset = next_offset + (*link)->reserved_bytes;
        link = &(*link)->next;
    }
    if (reserved > RML_JIT_POOL_BYTES - offset) {
        *error = ENOMEM;
        goto failed;
    }
    region->address = jit_pool + offset;
    region->next = *link;
    /* The write protection is thread-local, including for later owners. */
    pthread_jit_write_protect_np(1);
#else
    mach_vm_address_t allocated = 0;
    kern_return_t result = mach_vm_allocate(mach_task_self(), &allocated,
        (mach_vm_size_t)reserved, VM_FLAGS_ANYWHERE);
    if (result != KERN_SUCCESS) {
        *error = ENOMEM;
        goto failed;
    }
    result = mach_vm_protect(mach_task_self(), allocated, (mach_vm_size_t)reserved,
        FALSE, VM_PROT_READ | VM_PROT_WRITE | VM_PROT_EXECUTE);
    if (result != KERN_SUCCESS) {
        mach_vm_deallocate(mach_task_self(), allocated, (mach_vm_size_t)reserved);
        *error = EACCES;
        goto failed;
    }
    region->address = (unsigned char *)(uintptr_t)allocated;
    rml_jit_region **link = &regions;
    region->next = *link;
#endif
    region->bytes = (size_t)bytes;
    region->reserved_bytes = reserved;
    *link = region;
    *address = region->address;
    pthread_mutex_unlock(&region_gate);
    return region;

failed:
    pthread_mutex_unlock(&region_gate);
    free(region);
    return NULL;
}

RML_JIT_EXPORT int rml_jit_region_write(void *opaque, int offset, const void *source, int bytes)
{
    if (opaque == NULL || offset < 0 || bytes < 0 || (bytes != 0 && source == NULL)) return EINVAL;
    pthread_mutex_lock(&region_gate);
    rml_jit_region *region = *find_region(opaque);
    if (region == NULL || (size_t)offset > region->bytes ||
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
    rml_jit_region **link = find_region(opaque);
    rml_jit_region *region = *link;
    if (region == NULL) {
        pthread_mutex_unlock(&region_gate);
        return EINVAL;
    }
#if defined(__aarch64__) || defined(__arm64__)
    /* Keep addresses stable until the last independent arena is released. */
    int last = regions == region && region->next == NULL;
    int error = last && munmap(jit_pool, RML_JIT_POOL_BYTES) != 0 ? errno : 0;
    if (error == 0 && last) jit_pool = NULL;
#else
    kern_return_t result = mach_vm_deallocate(mach_task_self(),
        (mach_vm_address_t)(uintptr_t)region->address, (mach_vm_size_t)region->reserved_bytes);
    int error = result == KERN_SUCCESS ? 0 : EIO;
#endif
    if (error == 0) {
        *link = region->next;
        free(region);
    }
    pthread_mutex_unlock(&region_gate);
    return error;
}
