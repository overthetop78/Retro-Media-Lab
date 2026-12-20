using Silk.NET.Vulkan;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Vulkan;

internal sealed partial class PvrVulkanCommandPool : IPvrVulkanFlightManager
{
    private readonly PvrVulkanContext _context;

    internal PvrVulkanCommandPool(PvrVulkanContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    internal int GetIndex() => _index;

    public void AddToFlight(IPvrVulkanDeletable value)
    {
        _inFlightObjects[_index].Add(value);
    }

    public void Dispose() => Term();

    private int _index;
    private readonly List<List<PvrVulkanOwned<CommandBuffer>>> _freeBuffers = [];
    private readonly List<List<PvrVulkanOwned<CommandBuffer>>> _inFlightBuffers = [];
    private readonly List<bool> _lastBuffers = [];
    private readonly List<PvrVulkanOwned<CommandPool>> _commandPools = [];
    private readonly List<PvrVulkanOwned<Fence>> _fences = [];
    private int _chainSize;
    private readonly List<List<IPvrVulkanDeletable>> _inFlightObjects = [];
    private bool _frameStarted;
    private PvrVulkanDevice? _device;
}
