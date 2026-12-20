using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;
using Semaphore = Silk.NET.Vulkan.Semaphore;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Vulkan;

internal sealed unsafe class PvrVulkanSharedFrame : IDisposable
{
    internal const Format PixelFormat = Format.R8G8B8A8Unorm;
    internal const ImageUsageFlags ImageUsage = ImageUsageFlags.ColorAttachmentBit | ImageUsageFlags.SampledBit
        | ImageUsageFlags.TransferSrcBit | ImageUsageFlags.TransferDstBit;
    private const ExternalMemoryHandleTypeFlags MemoryType = ExternalMemoryHandleTypeFlags.OpaqueWin32Bit;
    private const ExternalSemaphoreHandleTypeFlags SemaphoreType = ExternalSemaphoreHandleTypeFlags.OpaqueWin32Bit;

    private readonly Device _device;
    private DeviceMemory _memory;
    private SafeFileHandle? _memoryHandle;
    private SafeFileHandle? _readyHandle;
    private SafeFileHandle? _releasedHandle;
    private bool _disposed;

    internal Image Image { get; private set; }
    internal Semaphore Ready { get; private set; }
    internal Semaphore Released { get; private set; }
    internal nint MemoryHandle => _memoryHandle!.DangerousGetHandle();
    internal nint ReadyHandle => _readyHandle!.DangerousGetHandle();
    internal nint ReleasedHandle => _releasedHandle!.DangerousGetHandle();
    internal ulong AllocationSize { get; private set; }
    internal uint MemoryTypeIndex { get; private set; }
    internal Guid AllocationId { get; } = Guid.NewGuid();
    internal Extent2D Extent { get; }
    internal Guid PhysicalDeviceId { get; }
    internal Guid DriverId { get; }

    internal static bool Supports(PhysicalDevice physicalDevice)
    {
        if (!OperatingSystem.IsWindows())
            return false;

        var external = new PhysicalDeviceExternalImageFormatInfo
        {
            SType = StructureType.PhysicalDeviceExternalImageFormatInfo,
            HandleType = MemoryType
        };
        var image = new PhysicalDeviceImageFormatInfo2
        {
            SType = StructureType.PhysicalDeviceImageFormatInfo2,
            PNext = &external,
            Format = PixelFormat,
            Type = ImageType.Type2D,
            Tiling = ImageTiling.Optimal,
            Usage = ImageUsage
        };
        var properties = new ExternalImageFormatProperties { SType = StructureType.ExternalImageFormatProperties };
        var imageProperties = new ImageFormatProperties2 { SType = StructureType.ImageFormatProperties2, PNext = &properties };
        const ExternalMemoryFeatureFlags memoryFeatures = ExternalMemoryFeatureFlags.ExportableBit | ExternalMemoryFeatureFlags.ImportableBit;
        if (PvrVk.Api.GetPhysicalDeviceImageFormatProperties2(physicalDevice, &image, &imageProperties) != Result.Success
            || (properties.ExternalMemoryProperties.ExternalMemoryFeatures & memoryFeatures) != memoryFeatures)
            return false;

        var semaphore = new PhysicalDeviceExternalSemaphoreInfo
        {
            SType = StructureType.PhysicalDeviceExternalSemaphoreInfo,
            HandleType = SemaphoreType
        };
        var semaphoreProperties = new ExternalSemaphoreProperties { SType = StructureType.ExternalSemaphoreProperties };
        PvrVk.Api.GetPhysicalDeviceExternalSemaphoreProperties(physicalDevice, &semaphore, &semaphoreProperties);
        const ExternalSemaphoreFeatureFlags semaphoreFeatures = ExternalSemaphoreFeatureFlags.ExportableBit | ExternalSemaphoreFeatureFlags.ImportableBit;
        return (semaphoreProperties.ExternalSemaphoreFeatures & semaphoreFeatures) == semaphoreFeatures;
    }

    internal PvrVulkanSharedFrame(Instance instance, PhysicalDevice physicalDevice, Device device, Extent2D extent)
    {
        _device = device;
        Extent = extent;
        var ids = new PhysicalDeviceIDProperties { SType = StructureType.PhysicalDeviceIDProperties };
        var properties = new PhysicalDeviceProperties2 { SType = StructureType.PhysicalDeviceProperties2, PNext = &ids };
        PvrVk.Api.GetPhysicalDeviceProperties2(physicalDevice, &properties);
        PhysicalDeviceId = new Guid(new ReadOnlySpan<byte>(ids.DeviceUuid, 16));
        DriverId = new Guid(new ReadOnlySpan<byte>(ids.DriverUuid, 16));

        if (!PvrVk.Api.TryGetDeviceExtension(instance, device, out KhrExternalMemoryWin32 memoryApi))
            throw new InvalidOperationException("Vulkan Win32 memory export is unavailable.");
        using (memoryApi)
        {
            if (!PvrVk.Api.TryGetDeviceExtension(instance, device, out KhrExternalSemaphoreWin32 semaphoreApi))
                throw new InvalidOperationException("Vulkan Win32 semaphore export is unavailable.");
            using (semaphoreApi)
            {
                bool initialized = false;
                try
                {
                    CreateImage(physicalDevice);
                    var getMemory = new MemoryGetWin32HandleInfoKHR
                    {
                        SType = StructureType.MemoryGetWin32HandleInfoKhr,
                        Memory = _memory,
                        HandleType = MemoryType
                    };
                    _memoryHandle = new SafeFileHandle(nint.Zero, ownsHandle: true);
                    PvrVk.ResultCheck(memoryApi.GetMemoryWin32Handle(device, &getMemory, out nint exportedMemory), "Export Vulkan frame memory");
                    Marshal.InitHandle(_memoryHandle, exportedMemory);
                    Ready = CreateSemaphore();
                    _readyHandle = ExportSemaphore(semaphoreApi, Ready);
                    Released = CreateSemaphore();
                    _releasedHandle = ExportSemaphore(semaphoreApi, Released);
                    initialized = true;
                }
                finally
                {
                    if (!initialized)
                        Dispose();
                }
            }
        }
    }

    private void CreateImage(PhysicalDevice physicalDevice)
    {
        var external = new ExternalMemoryImageCreateInfo { SType = StructureType.ExternalMemoryImageCreateInfo, HandleTypes = MemoryType };
        var imageInfo = new ImageCreateInfo
        {
            SType = StructureType.ImageCreateInfo,
            PNext = &external,
            ImageType = ImageType.Type2D,
            Format = PixelFormat,
            Extent = new Extent3D(Extent.Width, Extent.Height, 1),
            MipLevels = 1,
            ArrayLayers = 1,
            Samples = SampleCountFlags.Count1Bit,
            Tiling = ImageTiling.Optimal,
            Usage = ImageUsage,
            SharingMode = SharingMode.Exclusive,
            InitialLayout = ImageLayout.Undefined
        };
        PvrVk.ResultCheck(PvrVk.Api.CreateImage(_device, &imageInfo, null, out var image), "Create Vulkan shared frame");
        Image = image;
        PvrVk.Api.GetImageMemoryRequirements(_device, image, out var requirements);
        PvrVk.Api.GetPhysicalDeviceMemoryProperties(physicalDevice, out var memoryProperties);
        uint index = 0;
        for (; index < memoryProperties.MemoryTypeCount; index++)
            if ((requirements.MemoryTypeBits & (1u << (int)index)) != 0
                && (memoryProperties.MemoryTypes[(int)index].PropertyFlags & MemoryPropertyFlags.DeviceLocalBit) != 0)
                break;
        if (index == memoryProperties.MemoryTypeCount)
            throw new InvalidOperationException("No device-local Vulkan memory for the shared frame.");

        var dedicated = new MemoryDedicatedAllocateInfo { SType = StructureType.MemoryDedicatedAllocateInfo, Image = image };
        var export = new ExportMemoryAllocateInfo { SType = StructureType.ExportMemoryAllocateInfo, PNext = &dedicated, HandleTypes = MemoryType };
        var allocation = new MemoryAllocateInfo
        {
            SType = StructureType.MemoryAllocateInfo,
            PNext = &export,
            AllocationSize = requirements.Size,
            MemoryTypeIndex = index
        };
        PvrVk.ResultCheck(PvrVk.Api.AllocateMemory(_device, &allocation, null, out _memory), "Allocate Vulkan shared frame memory");
        PvrVk.ResultCheck(PvrVk.Api.BindImageMemory(_device, image, _memory, 0), "Bind Vulkan shared frame memory");
        AllocationSize = requirements.Size;
        MemoryTypeIndex = index;
    }

    private Semaphore CreateSemaphore()
    {
        var export = new ExportSemaphoreCreateInfo { SType = StructureType.ExportSemaphoreCreateInfo, HandleTypes = SemaphoreType };
        var info = new SemaphoreCreateInfo { SType = StructureType.SemaphoreCreateInfo, PNext = &export };
        PvrVk.ResultCheck(PvrVk.Api.CreateSemaphore(_device, &info, null, out var semaphore), "Create Vulkan shared frame semaphore");
        return semaphore;
    }

    private SafeFileHandle ExportSemaphore(KhrExternalSemaphoreWin32 api, Semaphore semaphore)
    {
        var info = new SemaphoreGetWin32HandleInfoKHR
        {
            SType = StructureType.SemaphoreGetWin32HandleInfoKhr, Semaphore = semaphore, HandleType = SemaphoreType
        };
        var handle = new SafeFileHandle(nint.Zero, ownsHandle: true);
        PvrVk.ResultCheck(api.GetSemaphoreWin32Handle(_device, &info, out nint exported), "Export Vulkan shared frame semaphore");
        Marshal.InitHandle(handle, exported);
        return handle;
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        try
        {
            if (Ready.Handle != 0) PvrVk.Api.DestroySemaphore(_device, Ready, null);
            if (Released.Handle != 0) PvrVk.Api.DestroySemaphore(_device, Released, null);
            if (Image.Handle != 0) PvrVk.Api.DestroyImage(_device, Image, null);
            if (_memory.Handle != 0) PvrVk.Api.FreeMemory(_device, _memory, null);
        }
        finally
        {
            _releasedHandle?.Dispose();
            _readyHandle?.Dispose();
            _memoryHandle?.Dispose();
        }
    }
}
