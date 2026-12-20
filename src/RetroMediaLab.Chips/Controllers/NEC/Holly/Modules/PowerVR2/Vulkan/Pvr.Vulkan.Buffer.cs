using Silk.NET.Vulkan;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Vulkan;

internal sealed unsafe partial class PvrVulkanBuffer
{
    private readonly PvrGraphicsModule _module;
    internal PvrVulkanBuffer(PvrVulkanContext context, ulong size, BufferUsageFlags usage,
        MemoryPropertyFlags properties = MemoryPropertyFlags.HostVisibleBit | MemoryPropertyFlags.HostCoherentBit)
    {
        ArgumentNullException.ThrowIfNull(context);
        _module = context.Module;
        BufferSize = size;
        _usage = usage;
        _buffer = context.GetDevice().CreateBufferUnique(new BufferCreateInfo
        {
            SType = StructureType.BufferCreateInfo,
            Size = size,
            Usage = usage
        });
        bool initialized = false;
        try
        {
            VmaAllocationCreateInfo allocationInfo = default;
            if ((properties & MemoryPropertyFlags.DeviceLocalBit) != 0)
            {
                allocationInfo.RequiredFlags = MemoryPropertyFlags.DeviceLocalBit;
            }
            else
            {
#if OSX
                allocationInfo.Flags |= VmaAllocationCreateFlags.DedicatedMemoryBit;
                properties &= ~MemoryPropertyFlags.HostCoherentBit;
#endif
                if ((properties & MemoryPropertyFlags.HostVisibleBit) != 0)
                {
                    allocationInfo.RequiredFlags = MemoryPropertyFlags.HostVisibleBit;
                    if ((properties & MemoryPropertyFlags.HostCachedBit) != 0)
                        allocationInfo.PreferredFlags |= MemoryPropertyFlags.HostCachedBit;
                    if ((properties & MemoryPropertyFlags.HostCoherentBit) != 0)
                        allocationInfo.PreferredFlags |= MemoryPropertyFlags.HostCoherentBit;
                }
            }

            _allocation = context.GetAllocator().AllocateForBuffer(_buffer.Handle, allocationInfo);
            initialized = true;
        }
        finally
        {
            if (!initialized)
                Dispose();
        }
    }
}

internal sealed unsafe partial class PvrVulkanBufferPacker
{
    internal PvrVulkanBufferPacker(PvrVulkanContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _uniformAlignment = context.GetUniformBufferAlignment();
        _storageAlignment = context.GetStorageBufferAlignment();
    }
}
