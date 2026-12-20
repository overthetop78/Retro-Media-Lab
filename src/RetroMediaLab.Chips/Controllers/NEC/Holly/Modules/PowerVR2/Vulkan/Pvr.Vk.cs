using VkRenderPass = Silk.NET.Vulkan.RenderPass;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Silk.NET.Core;
using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;
using VkBuffer = Silk.NET.Vulkan.Buffer;
using VkInstance = Silk.NET.Vulkan.Instance;
using VkPipeline = Silk.NET.Vulkan.Pipeline;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Vulkan;

internal sealed class PvrVulkanException(Result result, string operation)
    : Exception($"{operation}: {result}")
{
    internal Result Result { get; } = result;
}

internal static unsafe class PvrVk
{
    private static nint _loader;
    private static Vk? _api;
    private static VkInstance _instance;
    private static KhrSurface? _surfaceApi;
    private static KhrSwapchain? _swapchainApi;

    internal static Vk Api => _api!;
    internal static KhrSwapchain SwapchainApi => _swapchainApi!;
    internal static nint GetInstanceProcAddrPointer { get; private set; }
    internal static nint GetDeviceProcAddrPointer { get; private set; }

    internal static bool LoadInstanceProcAddress()
    {
        if (_api is not null)
            return true;
        if (!NativeLibrary.TryLoad("vulkan-1.dll", out _loader))
            return false;

        bool loaded = false;
        try
        {
            GetInstanceProcAddrPointer = NativeLibrary.GetExport(_loader, "vkGetInstanceProcAddr");
            NativeLibrary.TryGetExport(_loader, "vkGetDeviceProcAddr", out nint deviceProc);
            GetDeviceProcAddrPointer = deviceProc;
            _api = Vk.GetApi();
            loaded = true;
            return true;
        }
        catch (EntryPointNotFoundException)
        {
            return false;
        }
        finally
        {
            if (!loaded)
                Release();
        }
    }

    internal static void Release()
    {
        try
        {
            try
            {
                _swapchainApi?.Dispose();
            }
            finally
            {
                try
                {
                    _surfaceApi?.Dispose();
                }
                finally
                {
                    _api?.Dispose();
                }
            }
        }
        finally
        {
            if (_loader != 0)
                NativeLibrary.Free(_loader);
            _loader = 0;
            _api = null;
            _swapchainApi = null;
            _surfaceApi = null;
            _instance = default;
            GetInstanceProcAddrPointer = 0;
            GetDeviceProcAddrPointer = 0;
        }
    }

    internal static nint GetInstanceProcAddr(VkInstance instance, string name)
    {
        var getAddress = (delegate* unmanaged<VkInstance, byte*, nint>)GetInstanceProcAddrPointer;
        byte[] encoded = Encoding.UTF8.GetBytes(name + '\0');
        fixed (byte* pointer = encoded)
            return getAddress(instance, pointer);
    }

    internal static bool HasEnumerateInstanceVersion => GetInstanceProcAddr(default, "vkEnumerateInstanceVersion") != 0;

    internal static uint EnumerateInstanceVersion()
    {
        uint version;
        ResultCheck(Api.EnumerateInstanceVersion(&version), "EnumerateInstanceVersion");
        return version;
    }

    internal static void ResultCheck(Result result, string operation)
    {
        if (result != Result.Success)
            throw new PvrVulkanException(result, operation);
    }

    internal static PvrVulkanOwned<VkInstance> CreateInstanceUnique(
        string application, uint appVersion, string engine, uint engineVersion, uint apiVersion,
        IReadOnlyList<string> layers, IReadOnlyList<string> extensions)
    {
        using var names = new Utf8Names([application, engine]);
        using var layerNames = new Utf8Names(layers);
        using var extensionNames = new Utf8Names(extensions);
        fixed (nint* layerPointers = layerNames.Pointers)
        fixed (nint* extensionPointers = extensionNames.Pointers)
        {
            ApplicationInfo appInfo = new()
            {
                SType = StructureType.ApplicationInfo,
                PApplicationName = (byte*)names.Pointers[0],
                ApplicationVersion = appVersion,
                PEngineName = (byte*)names.Pointers[1],
                EngineVersion = engineVersion,
                ApiVersion = apiVersion
            };

            InstanceCreateInfo info = new()
            {
                SType = StructureType.InstanceCreateInfo,
                PApplicationInfo = &appInfo,
                EnabledLayerCount = (uint)layers.Count,
                PpEnabledLayerNames = (byte**)layerPointers,
                EnabledExtensionCount = (uint)extensions.Count,
                PpEnabledExtensionNames = (byte**)extensionPointers
            };
            ResultCheck(Api.CreateInstance(&info, null, out VkInstance instance), "CreateInstance");
            return new(instance, value => Api.DestroyInstance(value, null));
        }
    }

    internal static void InitInstance(VkInstance instance)
    {
        _instance = instance;
        if (!Api.TryGetInstanceExtension(instance, out _surfaceApi))
            throw new PvrVulkanException(Result.ErrorExtensionNotPresent, "VK_KHR_surface");
    }

    internal static PvrVulkanDevice CreateDeviceUnique(
        PhysicalDevice physicalDevice, DeviceQueueCreateInfo queue, IReadOnlyList<string> extensions,
        PhysicalDeviceFeatures2* features, PhysicalDeviceFeatures* legacyFeatures)
    {
        using var names = new Utf8Names(extensions);
        fixed (nint* pointers = names.Pointers)
        {
            DeviceCreateInfo info = new()
            {
                SType = StructureType.DeviceCreateInfo,
                PNext = features,
                QueueCreateInfoCount = 1,
                PQueueCreateInfos = &queue,
                EnabledExtensionCount = (uint)extensions.Count,
                PpEnabledExtensionNames = (byte**)pointers,
                PEnabledFeatures = legacyFeatures
            };
            ResultCheck(Api.CreateDevice(physicalDevice, &info, null, out Device device), "CreateDevice");
            return new(device);
        }
    }

    internal static void InitDevice(PvrVulkanDevice device)
    {
        if (!Api.TryGetDeviceExtension(_instance, device.Handle, out _swapchainApi))
            throw new PvrVulkanException(Result.ErrorExtensionNotPresent, "VK_KHR_swapchain");
    }

    internal static PhysicalDevice[] EnumeratePhysicalDevices(VkInstance instance)
    {
        uint count = 0;
        PhysicalDevice[] devices;
        Result result;
        do
        {
            ResultCheck(Api.EnumeratePhysicalDevices(instance, &count, null), nameof(EnumeratePhysicalDevices));
            devices = new PhysicalDevice[count];
            fixed (PhysicalDevice* output = devices)
                result = Api.EnumeratePhysicalDevices(instance, &count, output);
        }
        while (result == Result.Incomplete);

        ResultCheck(result, nameof(EnumeratePhysicalDevices));
        if (count != devices.Length)
            Array.Resize(ref devices, checked((int)count));
        return devices;
    }

    internal static QueueFamilyProperties[] GetQueueFamilyProperties(PhysicalDevice device)
    {
        uint count = 0;
        Api.GetPhysicalDeviceQueueFamilyProperties(device, &count, null);
        var queues = new QueueFamilyProperties[count];
        fixed (QueueFamilyProperties* data = queues)
            Api.GetPhysicalDeviceQueueFamilyProperties(device, &count, data);
        if (count != queues.Length)
            Array.Resize(ref queues, checked((int)count));
        return queues;
    }

    internal static string[] EnumerateDeviceExtensions(PhysicalDevice device)
    {
        uint count = 0;
        ExtensionProperties[] properties;
        Result result;
        do
        {
            ResultCheck(Api.EnumerateDeviceExtensionProperties(device, (byte*)null, &count, null), nameof(EnumerateDeviceExtensions));
            properties = new ExtensionProperties[count];
            fixed (ExtensionProperties* data = properties)
                result = Api.EnumerateDeviceExtensionProperties(device, (byte*)null, &count, data);
        }
        while (result == Result.Incomplete);

        ResultCheck(result, nameof(EnumerateDeviceExtensions));
        var names = new string[count];
        fixed (ExtensionProperties* data = properties)
        {
            for (int i = 0; i < names.Length; i++)
                names[i] = Marshal.PtrToStringUTF8((nint)data[i].ExtensionName) ?? string.Empty;
        }
        return names;
    }

    internal static PvrVulkanOwned<SurfaceKHR> CreateWin32SurfaceUnique(VkInstance instance, nint module, nint window)
    {
        if (!Api.TryGetInstanceExtension(instance, out KhrWin32Surface? win32) || win32 is null)
            throw new PvrVulkanException(Result.ErrorExtensionNotPresent, "VK_KHR_win32_surface");

        using (win32)
        {
            Win32SurfaceCreateInfoKHR info = new()
            {
                SType = StructureType.Win32SurfaceCreateInfoKhr,
                Hinstance = module,
                Hwnd = window
            };
            ResultCheck(win32.CreateWin32Surface(instance, &info, null, out SurfaceKHR surface), "CreateWin32Surface");
            return new(surface, value => DestroySurface(instance, value));
        }
    }

    internal static void DestroySurface(VkInstance instance, SurfaceKHR surface)
        => _surfaceApi!.DestroySurface(instance, surface, null);

    internal static bool GetSurfaceSupport(PhysicalDevice device, uint family, SurfaceKHR surface)
    {
        ResultCheck(_surfaceApi!.GetPhysicalDeviceSurfaceSupport(device, family, surface, out Bool32 value), "GetSurfaceSupport");
        return value;
    }

    internal static SurfaceCapabilitiesKHR GetSurfaceCapabilities(PhysicalDevice device, SurfaceKHR surface)
    {
        ResultCheck(_surfaceApi!.GetPhysicalDeviceSurfaceCapabilities(device, surface, out SurfaceCapabilitiesKHR value), "GetSurfaceCapabilities");
        return value;
    }

    internal static SurfaceFormatKHR[] GetSurfaceFormats(PhysicalDevice device, SurfaceKHR surface)
    {
        uint count = 0;
        SurfaceFormatKHR[] values;
        Result result;
        do
        {
            ResultCheck(_surfaceApi!.GetPhysicalDeviceSurfaceFormats(device, surface, &count, null), "GetSurfaceFormats");
            values = new SurfaceFormatKHR[count];
            fixed (SurfaceFormatKHR* output = values)
                result = _surfaceApi.GetPhysicalDeviceSurfaceFormats(device, surface, &count, output);
        }
        while (result == Result.Incomplete);

        ResultCheck(result, "GetSurfaceFormats");
        if (count != values.Length)
            Array.Resize(ref values, checked((int)count));
        return values;
    }

    internal static PresentModeKHR[] GetSurfacePresentModes(PhysicalDevice device, SurfaceKHR surface)
    {
        uint count = 0;
        PresentModeKHR[] values;
        Result result;
        do
        {
            ResultCheck(_surfaceApi!.GetPhysicalDeviceSurfacePresentModes(device, surface, &count, null), "GetSurfacePresentModes");
            values = new PresentModeKHR[count];
            fixed (PresentModeKHR* output = values)
                result = _surfaceApi.GetPhysicalDeviceSurfacePresentModes(device, surface, &count, output);
        }
        while (result == Result.Incomplete);

        ResultCheck(result, "GetSurfacePresentModes");
        if (count != values.Length)
            Array.Resize(ref values, checked((int)count));
        return values;
    }

    internal static bool IsSrgbFormat(Format format) => format is
        Format.R8Srgb or Format.R8G8Srgb or Format.R8G8B8Srgb or Format.B8G8R8Srgb or
        Format.R8G8B8A8Srgb or Format.B8G8R8A8Srgb or Format.A8B8G8R8SrgbPack32;

    internal static void Begin(CommandBuffer buffer, CommandBufferUsageFlags flags)
    {
        CommandBufferBeginInfo info = new() { SType = StructureType.CommandBufferBeginInfo, Flags = flags };
        ResultCheck(Api.BeginCommandBuffer(buffer, &info), "BeginCommandBuffer");
    }

    internal static void End(CommandBuffer buffer) => ResultCheck(Api.EndCommandBuffer(buffer), "EndCommandBuffer");

    internal static void PipelineBarrier(CommandBuffer buffer, PipelineStageFlags source, PipelineStageFlags destination, ImageMemoryBarrier barrier)
        => Api.CmdPipelineBarrier(buffer, source, destination, 0, 0, null, 0, null, 1, &barrier);

    internal static void BlitImage(CommandBuffer buffer, Image source, ImageLayout sourceLayout, Image destination,
        ImageLayout destinationLayout, ImageBlit region, Filter filter)
        => Api.CmdBlitImage(buffer, source, sourceLayout, destination, destinationLayout, 1, &region, filter);

    internal static void CopyBufferToImage(CommandBuffer buffer, VkBuffer source, Image image, ImageLayout layout, BufferImageCopy region)
        => Api.CmdCopyBufferToImage(buffer, source, image, layout, 1, &region);

    internal static void BindVertexBuffers(CommandBuffer buffer, uint firstBinding,
        ReadOnlySpan<VkBuffer> vertexBuffers, ReadOnlySpan<ulong> offsets)
    {
        fixed (VkBuffer* vertexPointer = vertexBuffers)
        fixed (ulong* offsetPointer = offsets)
            Api.CmdBindVertexBuffers(buffer, firstBinding, (uint)vertexBuffers.Length, vertexPointer, offsetPointer);
    }

    internal static void BindDescriptorSets(CommandBuffer buffer, PipelineBindPoint point, PipelineLayout layout, uint firstSet,
        ReadOnlySpan<DescriptorSet> sets, ReadOnlySpan<uint> offsets)
    {
        fixed (DescriptorSet* setPointer = sets)
        fixed (uint* offsetPointer = offsets)
            Api.CmdBindDescriptorSets(buffer, point, layout, firstSet, (uint)sets.Length, setPointer, (uint)offsets.Length, offsetPointer);
    }

    private sealed class Utf8Names : IDisposable
    {
        internal nint[] Pointers { get; }

        internal Utf8Names(IReadOnlyList<string> names)
        {
            Pointers = new nint[names.Count];
            bool initialized = false;
            try
            {
                for (int i = 0; i < names.Count; i++)
                    Pointers[i] = Marshal.StringToCoTaskMemUTF8(names[i]);
                initialized = true;
            }
            finally
            {
                if (!initialized)
                    Dispose();
            }
        }

        public void Dispose()
        {
            for (int i = 0; i < Pointers.Length; i++)
            {
                Marshal.FreeCoTaskMem(Pointers[i]);
                Pointers[i] = 0;
            }
        }
    }

#if VK_DEBUG
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    internal delegate uint DebugCallback(DebugUtilsMessageSeverityFlagsEXT severity, DebugUtilsMessageTypeFlagsEXT types,
        DebugUtilsMessengerCallbackDataEXT* data, void* userData);

    internal static PvrVulkanOwned<DebugUtilsMessengerEXT> CreateDebugUtilsMessengerUnique(VkInstance instance,
        DebugUtilsMessageSeverityFlagsEXT severity, DebugUtilsMessageTypeFlagsEXT types, DebugCallback callback)
    {
        var create = (delegate* unmanaged<VkInstance, DebugUtilsMessengerCreateInfoEXT*, AllocationCallbacks*, DebugUtilsMessengerEXT*, Result>)
            GetInstanceProcAddr(instance, "vkCreateDebugUtilsMessengerEXT");
        var destroy = (delegate* unmanaged<VkInstance, DebugUtilsMessengerEXT, AllocationCallbacks*, void>)
            GetInstanceProcAddr(instance, "vkDestroyDebugUtilsMessengerEXT");
        if (create == null || destroy == null)
            throw new PvrVulkanException(Result.ErrorExtensionNotPresent, "VK_EXT_debug_utils");
        DebugUtilsMessengerCreateInfoEXT info = new()
        {
            SType = StructureType.DebugUtilsMessengerCreateInfoExt,
            MessageSeverity = severity,
            MessageType = types,
            PfnUserCallback = new PfnDebugUtilsMessengerCallbackEXT(Marshal.GetFunctionPointerForDelegate(callback))
        };
        DebugUtilsMessengerEXT messenger = default;
        ResultCheck(create(instance, &info, null, &messenger), "CreateDebugUtilsMessengerEXT");
        return new(messenger, value =>
        {
            destroy(instance, value, null);
            GC.KeepAlive(callback);
        });
    }

    internal static void BeginDebugUtilsLabel(CommandBuffer buffer, string name, ReadOnlySpan<float> color)
        => DebugLabel(buffer, name, color, "vkCmdBeginDebugUtilsLabelEXT");

    internal static void InsertDebugUtilsLabel(CommandBuffer buffer, string name, ReadOnlySpan<float> color)
        => DebugLabel(buffer, name, color, "vkCmdInsertDebugUtilsLabelEXT");

    private static void DebugLabel(CommandBuffer buffer, string name, ReadOnlySpan<float> color, string functionName)
    {
        var call = (delegate* unmanaged<CommandBuffer, DebugUtilsLabelEXT*, void>)GetInstanceProcAddr(_instance, functionName);
        if (call == null)
            return;
        using var names = new Utf8Names([name]);
        DebugUtilsLabelEXT label = new() { SType = StructureType.DebugUtilsLabelExt, PLabelName = (byte*)names.Pointers[0] };
        for (int i = 0; i < 4; i++)
            label.Color[i] = color[i];
        call(buffer, &label);
    }

    internal static void EndDebugUtilsLabel(CommandBuffer buffer)
    {
        var end = (delegate* unmanaged<CommandBuffer, void>)GetInstanceProcAddr(_instance, "vkCmdEndDebugUtilsLabelEXT");
        if (end != null)
            end(buffer);
    }

    internal static void SetDebugUtilsObjectName<T>(PvrVulkanDevice device, T handle, string name) where T : unmanaged
    {
        ObjectType kind = handle switch
        {
            VkBuffer => ObjectType.Buffer,
            Image => ObjectType.Image,
            ImageView => ObjectType.ImageView,
            CommandBuffer => ObjectType.CommandBuffer,
            VkPipeline => ObjectType.Pipeline,
            Framebuffer => ObjectType.Framebuffer,
            VkRenderPass => ObjectType.RenderPass,
            DeviceMemory => ObjectType.DeviceMemory,
            _ => ObjectType.Unknown
        };
        if (kind == ObjectType.Unknown)
            return;

        var setName = (delegate* unmanaged<Device, DebugUtilsObjectNameInfoEXT*, Result>)
            GetInstanceProcAddr(_instance, "vkSetDebugUtilsObjectNameEXT");
        if (setName == null)
            return;
        using var names = new Utf8Names([name]);
        DebugUtilsObjectNameInfoEXT info = new()
        {
            SType = StructureType.DebugUtilsObjectNameInfoExt,
            ObjectType = kind,
            ObjectHandle = Unsafe.SizeOf<T>() == sizeof(ulong) ? Unsafe.As<T, ulong>(ref handle) : Unsafe.As<T, uint>(ref handle),
            PObjectName = (byte*)names.Pointers[0]
        };
        ResultCheck(setName(device.Handle, &info), "SetDebugUtilsObjectNameEXT");
    }
#endif
}

internal static partial class PvrWin32
{
    [LibraryImport("kernel32.dll", EntryPoint = "GetModuleHandleW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial nint GetModuleHandle(string? name);
}
