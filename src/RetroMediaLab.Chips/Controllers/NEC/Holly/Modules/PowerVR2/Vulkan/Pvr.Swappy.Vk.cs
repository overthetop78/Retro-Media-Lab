using Silk.NET.Vulkan;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Vulkan;

internal static partial class PvrSwappyVk
{
#if SWAPPY
    internal static partial void SetQueueFamilyIndex(bool googleTimingSupported, Device device, Queue queue, uint queueFamilyIndex);
    internal static partial void Init(PhysicalDevice physicalDevice, Device device, SwapchainKHR swapchain);
    internal static partial void SetSwapInterval(int interval);
    internal static partial Result Present(PvrVulkanContext context, Queue queue, in PresentInfoKHR presentInfo);
    internal static partial void DetachSwapchain();
    internal static partial void DetachDevice();
#else
    internal static void SetQueueFamilyIndex(bool googleTimingSupported, Device device, Queue queue, uint queueFamilyIndex) { }
    internal static void Init(PhysicalDevice physicalDevice, Device device, SwapchainKHR swapchain) { }
    internal static void SetSwapInterval(int interval) { }

    internal static Result Present(PvrVulkanContext context, Queue queue, in PresentInfoKHR presentInfo)
    {
        return context.SwapchainApi.QueuePresent(queue, in presentInfo);
    }

    internal static void DetachSwapchain() { }
    internal static void DetachDevice() { }
#endif
}
