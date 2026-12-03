using RetroMediaLab.Emulation.Interfaces;
using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;
using Veldrid;
using VkDevice = Silk.NET.Vulkan.Device;
using VkQueue = Silk.NET.Vulkan.Queue;
using VkFence = Silk.NET.Vulkan.Fence;
using VkSemaphore = Silk.NET.Vulkan.Semaphore;

namespace RetroMediaLab.VideoPresentation.Windows.Rendering.Emulation.Surfaces;

internal sealed unsafe class VulkanSharedVideoFrame : IDisposable
{
    internal static readonly VulkanDeviceOptions DeviceOptions = new(
        ["VK_KHR_get_physical_device_properties2", "VK_KHR_external_memory_capabilities", "VK_KHR_external_semaphore_capabilities"],
        ["VK_KHR_external_memory", "VK_KHR_external_memory_win32", "VK_KHR_external_semaphore", "VK_KHR_external_semaphore_win32"]);

    private const uint ExternalQueueFamily = 0xfffffffe;
    private const ExternalMemoryHandleTypeFlags MemoryType = ExternalMemoryHandleTypeFlags.OpaqueWin32Bit;
    private readonly Vk _vk;
    private readonly VkDevice _device;
    private readonly VkQueue _queue;
    private readonly uint _family;
    private readonly BackendInfoVulkan _backend;
    private Image _image;
    private DeviceMemory _memory;
    private VkSemaphore _ready;
    private VkSemaphore _released;
    private CommandPool _pool;
    private CommandBuffer _copy;
    private VkFence _fence;
    private bool _submitted;
    private bool _disposed;

    private VulkanVideoFrame Identity { get; }

    internal bool Matches(VulkanVideoFrame frame) =>
        Identity.AllocationId == frame.AllocationId
        && Identity.Slot == frame.Slot && Identity.Generation == frame.Generation
        && Identity.Width == frame.Width && Identity.Height == frame.Height
        && Identity.PhysicalDeviceId == frame.PhysicalDeviceId && Identity.DriverId == frame.DriverId;

    internal VulkanSharedVideoFrame(GraphicsDevice graphics, VulkanVideoFrame frame)
    {
        Identity = frame;
        _backend = graphics.GetVulkanInfo();
        _device = new(_backend.Device);
        _queue = new(_backend.GraphicsQueue);
        _family = _backend.GraphicsQueueFamilyIndex;
        _vk = Vk.GetApi();
        bool initialized = false;
        try
        {
            var physical = new PhysicalDevice(_backend.PhysicalDevice);
            var ids = new PhysicalDeviceIDProperties { SType = StructureType.PhysicalDeviceIDProperties };
            var properties = new PhysicalDeviceProperties2 { SType = StructureType.PhysicalDeviceProperties2, PNext = &ids };
            _vk.GetPhysicalDeviceProperties2(physical, &properties);
            if (new Guid(new ReadOnlySpan<byte>(ids.DeviceUuid, 16)) != frame.PhysicalDeviceId
                || new Guid(new ReadOnlySpan<byte>(ids.DriverUuid, 16)) != frame.DriverId)
                throw new InvalidOperationException("Vulkan frame belongs to a different device or driver.");

            ImportImage(frame);
            if (!_vk.TryGetDeviceExtension(new Instance(_backend.Instance), _device, out KhrExternalSemaphoreWin32 semaphoreApi))
                throw new InvalidOperationException("Vulkan Win32 semaphore import is unavailable.");
            using (semaphoreApi)
            {
                _ready = ImportSemaphore(semaphoreApi, frame.Ready);
                _released = ImportSemaphore(semaphoreApi, frame.Released);
            }

            var pool = new CommandPoolCreateInfo { SType = StructureType.CommandPoolCreateInfo, QueueFamilyIndex = _family };
            Check(_vk.CreateCommandPool(_device, &pool, null, out _pool));
            var allocation = new CommandBufferAllocateInfo
            {
                SType = StructureType.CommandBufferAllocateInfo, CommandPool = _pool,
                Level = CommandBufferLevel.Primary, CommandBufferCount = 1
            };
            Check(_vk.AllocateCommandBuffers(_device, &allocation, out _copy));
            var fence = new FenceCreateInfo { SType = StructureType.FenceCreateInfo };
            Check(_vk.CreateFence(_device, &fence, null, out _fence));
            initialized = true;
        }
        finally
        {
            if (!initialized)
                Dispose();
        }
    }

    private void ImportImage(VulkanVideoFrame frame)
    {
        var external = new ExternalMemoryImageCreateInfo { SType = StructureType.ExternalMemoryImageCreateInfo, HandleTypes = MemoryType };
        var image = new ImageCreateInfo
        {
            SType = StructureType.ImageCreateInfo, PNext = &external, ImageType = ImageType.Type2D,
            Format = Format.R8G8B8A8Unorm, Extent = new Extent3D((uint)frame.Width, (uint)frame.Height, 1),
            MipLevels = 1, ArrayLayers = 1, Samples = SampleCountFlags.Count1Bit, Tiling = ImageTiling.Optimal,
            Usage = ImageUsageFlags.ColorAttachmentBit | ImageUsageFlags.SampledBit | ImageUsageFlags.TransferSrcBit | ImageUsageFlags.TransferDstBit,
            SharingMode = SharingMode.Exclusive, InitialLayout = ImageLayout.Undefined
        };
        Check(_vk.CreateImage(_device, &image, null, out _image));
        _vk.GetImageMemoryRequirements(_device, _image, out var requirements);
        if (frame.MemoryTypeIndex >= 32 || (requirements.MemoryTypeBits & (1u << (int)frame.MemoryTypeIndex)) == 0
            || requirements.Size != frame.AllocationSize)
            throw new InvalidOperationException("Incompatible Vulkan allocation for shared frame.");
        var dedicated = new MemoryDedicatedAllocateInfo { SType = StructureType.MemoryDedicatedAllocateInfo, Image = _image };
        var import = new ImportMemoryWin32HandleInfoKHR
        {
            SType = StructureType.ImportMemoryWin32HandleInfoKhr, PNext = &dedicated, HandleType = MemoryType, Handle = frame.Memory
        };
        var allocation = new MemoryAllocateInfo
        {
            SType = StructureType.MemoryAllocateInfo, PNext = &import,
            AllocationSize = frame.AllocationSize, MemoryTypeIndex = frame.MemoryTypeIndex
        };
        Check(_vk.AllocateMemory(_device, &allocation, null, out _memory));
        Check(_vk.BindImageMemory(_device, _image, _memory, 0));
    }

    private VkSemaphore ImportSemaphore(KhrExternalSemaphoreWin32 api, nint handle)
    {
        var create = new SemaphoreCreateInfo { SType = StructureType.SemaphoreCreateInfo };
        Check(_vk.CreateSemaphore(_device, &create, null, out var semaphore));
        bool imported = false;
        try
        {
            var import = new ImportSemaphoreWin32HandleInfoKHR
            {
                SType = StructureType.ImportSemaphoreWin32HandleInfoKhr, Handle = handle,
                Semaphore = semaphore, HandleType = ExternalSemaphoreHandleTypeFlags.OpaqueWin32Bit
            };
            Check(api.ImportSemaphoreWin32Handle(_device, &import));
            imported = true;
            return semaphore;
        }
        finally
        {
            if (!imported)
                _vk.DestroySemaphore(_device, semaphore, null);
        }
    }

    internal void CopyTo(Texture destination)
    {
        var fence = _fence;
        if (_submitted)
            Check(_vk.WaitForFences(_device, 1, &fence, true, ulong.MaxValue));
        _submitted = false;
        Check(_vk.ResetFences(_device, 1, &fence));
        Check(_vk.ResetCommandPool(_device, _pool, 0));
        var target = new Image(_backend.GetVkImage(destination));
        Begin(_copy);
        Barrier(_copy, _image, ImageLayout.General, ImageLayout.General,
            ExternalQueueFamily, _family, 0, AccessFlags.TransferReadBit);
        Barrier(_copy, target, ImageLayout.ShaderReadOnlyOptimal, ImageLayout.TransferDstOptimal,
            Vk.QueueFamilyIgnored, Vk.QueueFamilyIgnored, AccessFlags.ShaderReadBit | AccessFlags.TransferWriteBit,
            AccessFlags.TransferWriteBit, PipelineStageFlags.FragmentShaderBit | PipelineStageFlags.TransferBit,
            PipelineStageFlags.TransferBit);
        var layers = new ImageSubresourceLayers(ImageAspectFlags.ColorBit, 0, 0, 1);
        var region = new ImageCopy { SrcSubresource = layers, DstSubresource = layers,
            Extent = new Extent3D(destination.Width, destination.Height, 1) };
        _vk.CmdCopyImage(_copy, _image, ImageLayout.General, target, ImageLayout.TransferDstOptimal, 1, &region);
        Barrier(_copy, target, ImageLayout.TransferDstOptimal, ImageLayout.ShaderReadOnlyOptimal,
            Vk.QueueFamilyIgnored, Vk.QueueFamilyIgnored, AccessFlags.TransferWriteBit, AccessFlags.ShaderReadBit,
            PipelineStageFlags.TransferBit, PipelineStageFlags.FragmentShaderBit);
        Barrier(_copy, _image, ImageLayout.General, ImageLayout.General, _family, ExternalQueueFamily,
            AccessFlags.TransferReadBit, 0);
        Check(_vk.EndCommandBuffer(_copy));
        Submit(_copy, _ready, _released, _fence);
        _submitted = true;
    }

    private void Begin(CommandBuffer command)
    {
        var info = new CommandBufferBeginInfo { SType = StructureType.CommandBufferBeginInfo, Flags = CommandBufferUsageFlags.OneTimeSubmitBit };
        Check(_vk.BeginCommandBuffer(command, &info));
    }

    private void Barrier(CommandBuffer command, Image image, ImageLayout oldLayout, ImageLayout newLayout, uint source, uint destination,
        AccessFlags sourceAccess, AccessFlags destinationAccess,
        PipelineStageFlags sourceStage = PipelineStageFlags.AllCommandsBit,
        PipelineStageFlags destinationStage = PipelineStageFlags.AllCommandsBit)
    {
        var barrier = new ImageMemoryBarrier
        {
            SType = StructureType.ImageMemoryBarrier, Image = image, OldLayout = oldLayout, NewLayout = newLayout,
            SrcQueueFamilyIndex = source, DstQueueFamilyIndex = destination,
            SrcAccessMask = sourceAccess, DstAccessMask = destinationAccess,
            SubresourceRange = new ImageSubresourceRange(ImageAspectFlags.ColorBit, 0, 1, 0, 1)
        };
        _vk.CmdPipelineBarrier(command, sourceStage, destinationStage, 0, 0, null, 0, null, 1, &barrier);
    }

    private void Submit(CommandBuffer command, VkSemaphore wait, VkSemaphore signal, VkFence fence)
    {
        var stage = PipelineStageFlags.AllCommandsBit;
        var info = new SubmitInfo
        {
            SType = StructureType.SubmitInfo, CommandBufferCount = 1, PCommandBuffers = &command,
            WaitSemaphoreCount = wait.Handle == 0 ? 0u : 1u, PWaitSemaphores = &wait, PWaitDstStageMask = &stage,
            SignalSemaphoreCount = signal.Handle == 0 ? 0u : 1u, PSignalSemaphores = &signal
        };
        Check(_vk.QueueSubmit(_queue, 1, &info, fence));
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        try
        {
            var fence = _fence;
            if (_submitted)
                _vk.WaitForFences(_device, 1, &fence, true, ulong.MaxValue);
        }
        finally
        {
            if (_pool.Handle != 0) _vk.DestroyCommandPool(_device, _pool, null);
            if (_fence.Handle != 0) _vk.DestroyFence(_device, _fence, null);
            if (_released.Handle != 0) _vk.DestroySemaphore(_device, _released, null);
            if (_ready.Handle != 0) _vk.DestroySemaphore(_device, _ready, null);
            if (_image.Handle != 0) _vk.DestroyImage(_device, _image, null);
            if (_memory.Handle != 0) _vk.FreeMemory(_device, _memory, null);
            _vk.Dispose();
        }
    }

    private static void Check(Result result)
    {
        if (result != Result.Success)
            throw new InvalidOperationException($"Vulkan frame import or submission failed ({result}).");
    }
}
