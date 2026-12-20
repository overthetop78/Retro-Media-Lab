using System.Runtime.InteropServices;
using Silk.NET.Vulkan;
using VkBuffer = Silk.NET.Vulkan.Buffer;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Vulkan;

[Flags]
internal enum VmaAllocatorCreateFlags : uint
{
    ExternallySynchronizedBit = 0x00000001,
    KhrDedicatedAllocationBit = 0x00000002,
    BufferDeviceAddressBit = 0x00000020
}

[Flags]
internal enum VmaAllocationCreateFlags : uint
{
    DedicatedMemoryBit = 0x00000001,
    MappedBit = 0x00000004
}

internal enum VmaMemoryUsage
{
    Unknown,
    GpuOnly,
    CpuOnly,
    CpuToGpu,
    GpuToCpu,
    CpuCopy,
    GpuLazilyAllocated,
    Auto,
    AutoPreferDevice,
    AutoPreferHost
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct VmaDeviceMemoryCallbacks(
    delegate* unmanaged<nint, uint, DeviceMemory, ulong, void*, void> allocate,
    delegate* unmanaged<nint, uint, DeviceMemory, ulong, void*, void> free)
{
    internal delegate* unmanaged<nint, uint, DeviceMemory, ulong, void*, void> Allocate = allocate;
    internal delegate* unmanaged<nint, uint, DeviceMemory, ulong, void*, void> Free = free;
    internal void* UserData = null;
}

[StructLayout(LayoutKind.Sequential)]
internal struct VmaVulkanFunctions
{
    internal nint GetInstanceProcAddr;
    internal nint GetDeviceProcAddr;
    internal nint GetPhysicalDeviceProperties;
    internal nint GetPhysicalDeviceMemoryProperties;
    internal nint AllocateMemory;
    internal nint FreeMemory;
    internal nint MapMemory;
    internal nint UnmapMemory;
    internal nint FlushMappedMemoryRanges;
    internal nint InvalidateMappedMemoryRanges;
    internal nint BindBufferMemory;
    internal nint BindImageMemory;
    internal nint GetBufferMemoryRequirements;
    internal nint GetImageMemoryRequirements;
    internal nint CreateBuffer;
    internal nint DestroyBuffer;
    internal nint CreateImage;
    internal nint DestroyImage;
    internal nint CmdCopyBuffer;
    internal nint GetBufferMemoryRequirements2KHR;
    internal nint GetImageMemoryRequirements2KHR;
    internal nint BindBufferMemory2KHR;
    internal nint BindImageMemory2KHR;
    internal nint GetPhysicalDeviceMemoryProperties2KHR;
    internal nint GetDeviceBufferMemoryRequirements;
    internal nint GetDeviceImageMemoryRequirements;
    internal nint GetMemoryWin32HandleKHR;
    internal nint GetPhysicalDeviceProperties2KHR;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct VmaAllocatorCreateInfo
{
    internal VmaAllocatorCreateFlags Flags;
    internal PhysicalDevice PhysicalDevice;
    internal Device Device;
    internal ulong PreferredLargeHeapBlockSize;
    internal AllocationCallbacks* AllocationCallbacks;
    internal VmaDeviceMemoryCallbacks* DeviceMemoryCallbacks;
    internal ulong* HeapSizeLimit;
    internal VmaVulkanFunctions* VulkanFunctions;
    internal Instance Instance;
    internal uint VulkanApiVersion;
    internal ExternalMemoryHandleTypeFlags* TypeExternalMemoryHandleTypes;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct VmaAllocationCreateInfo
{
    internal VmaAllocationCreateFlags Flags;
    internal VmaMemoryUsage Usage;
    internal MemoryPropertyFlags RequiredFlags;
    internal MemoryPropertyFlags PreferredFlags;
    internal uint MemoryTypeBits;
    internal nint Pool;
    internal void* UserData;
    internal float Priority;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct VmaAllocationInfo
{
    internal uint MemoryType;
    internal DeviceMemory DeviceMemory;
    internal ulong Offset;
    internal ulong Size;
    internal void* MappedData;
    internal void* UserData;
    internal byte* Name;
}

internal static unsafe class Vma
{
    [DllImport("vma", EntryPoint = "vmaCreateAllocator", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern Result CreateAllocator(in VmaAllocatorCreateInfo createInfo, out nint allocator);

    [DllImport("vma", EntryPoint = "vmaDestroyAllocator", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern void DestroyAllocator(nint allocator);

    [DllImport("vma", EntryPoint = "vmaAllocateMemory", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern Result AllocateMemory(nint allocator, in MemoryRequirements requirements, in VmaAllocationCreateInfo createInfo, out nint allocation, out VmaAllocationInfo info);

    [DllImport("vma", EntryPoint = "vmaAllocateMemoryForImage", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern Result AllocateMemoryForImage(nint allocator, Image image, in VmaAllocationCreateInfo createInfo, out nint allocation, out VmaAllocationInfo info);

    [DllImport("vma", EntryPoint = "vmaAllocateMemoryForBuffer", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern Result AllocateMemoryForBuffer(nint allocator, VkBuffer buffer, in VmaAllocationCreateInfo createInfo, out nint allocation, out VmaAllocationInfo info);

    [DllImport("vma", EntryPoint = "vmaFreeMemory", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern void FreeMemory(nint allocator, nint allocation);

    [DllImport("vma", EntryPoint = "vmaGetMemoryTypeProperties", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern void GetMemoryTypeProperties(nint allocator, uint memoryType, out MemoryPropertyFlags flags);

    [DllImport("vma", EntryPoint = "vmaBindImageMemory", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern Result BindImageMemory(nint allocator, nint allocation, Image image);

    [DllImport("vma", EntryPoint = "vmaBindBufferMemory", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern Result BindBufferMemory(nint allocator, nint allocation, VkBuffer buffer);

    [DllImport("vma", EntryPoint = "vmaMapMemory", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern Result MapMemory(nint allocator, nint allocation, out void* data);

    [DllImport("vma", EntryPoint = "vmaUnmapMemory", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern void UnmapMemory(nint allocator, nint allocation);

    [DllImport("vma", EntryPoint = "vmaInvalidateAllocation", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern Result InvalidateAllocation(nint allocator, nint allocation, ulong offset, ulong size);

    [DllImport("vma", EntryPoint = "vmaFlushAllocation", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern Result FlushAllocation(nint allocator, nint allocation, ulong offset, ulong size);
}
