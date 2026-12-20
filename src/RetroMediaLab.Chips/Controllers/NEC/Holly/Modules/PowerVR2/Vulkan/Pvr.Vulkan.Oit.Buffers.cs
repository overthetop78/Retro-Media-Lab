using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using Silk.NET.Vulkan;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Vulkan;

internal unsafe sealed class PvrVulkanOitBuffers
{
    private readonly PvrVulkanContext _context;

    internal PvrVulkanOitBuffers(PvrVulkanContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    private DescriptorBufferInfo _pixelBufferInfo = new(default, 0, ulong.MaxValue);
    private DescriptorBufferInfo _pixelCounterBufferInfo = new(default, 0, 4);
    private DescriptorBufferInfo _abufferPointerInfo = new(default, 0, ulong.MaxValue);
    private PvrVulkanBuffer? _pixelBuffer;
    private PvrVulkanBuffer? _pixelCounter;
    private PvrVulkanBuffer? _pixelCounterReset;
    private PvrVulkanBuffer? _abufferPointer;
    private bool _firstFrameAfterInit;
    private int _maxWidth;
    private int _maxHeight;
    private long _pixelBufferSize;
    private ulong _pixelBufferAddress;

    internal void Init(int width, int height)
    {
        PvrVulkanContext context = _context;
        if (width <= _maxWidth && height <= _maxHeight)
            return;
        _maxWidth = Math.Max(_maxWidth, width);
        _maxHeight = Math.Max(_maxHeight, height);

        if (_pixelCounter == null)
        {
            _pixelCounter = new PvrVulkanBuffer(_context, 4,
                BufferUsageFlags.StorageBufferBit | BufferUsageFlags.TransferDstBit | BufferUsageFlags.TransferSrcBit,
                MemoryPropertyFlags.DeviceLocalBit);
            _pixelCounterReset = new PvrVulkanBuffer(_context, 4, BufferUsageFlags.TransferSrcBit);
            int zero = 0;
            _pixelCounterReset.Upload(sizeof(int), &zero);
        }

        context.WaitIdle();
        _abufferPointer?.Dispose();
        _abufferPointer = new PvrVulkanBuffer(_context, (ulong)(_maxWidth * _maxHeight) * sizeof(int),
            BufferUsageFlags.StorageBufferBit, MemoryPropertyFlags.DeviceLocalBit);
        _firstFrameAfterInit = true;
    }

    internal void UpdateDescriptorSet(DescriptorSet descSet, List<PvrVulkanDescriptorWrite> writeDescSets)
    {
        _pixelBufferInfo.Buffer = _pixelBuffer!.Buffer;
        _pixelBufferInfo.Range = _pixelBufferAddress != 0 ? 1ul : ulong.MaxValue;
        writeDescSets.Add(new(descSet, 7, 0, DescriptorType.StorageBuffer, null, _pixelBufferInfo));
        _pixelCounterBufferInfo.Buffer = _pixelCounter!.Buffer;
        writeDescSets.Add(new(descSet, 8, 0, DescriptorType.StorageBuffer, null, _pixelCounterBufferInfo));
        _abufferPointerInfo.Buffer = _abufferPointer!.Buffer;
        writeDescSets.Add(new(descSet, 9, 0, DescriptorType.StorageBuffer, null, _abufferPointerInfo));
    }

    internal void OnNewFrame(CommandBuffer commandBuffer)
    {
        _firstFrameAfterInit = false;
        if (_pixelBufferSize != _context.Module.PixelBufferSize)
        {
            _pixelBufferSize = _context.Module.PixelBufferSize;
            _context.WaitIdle();
            MakePixelBuffer();
        }
    }

    internal void ResetPixelCounter(CommandBuffer commandBuffer)
    {
        Vk api = _context.Api;
        BufferMemoryBarrier barrier = new()
        {
            SType = StructureType.BufferMemoryBarrier,
            SrcAccessMask = AccessFlags.ShaderWriteBit | AccessFlags.TransferReadBit,
            DstAccessMask = AccessFlags.TransferWriteBit,
            SrcQueueFamilyIndex = uint.MaxValue,
            DstQueueFamilyIndex = uint.MaxValue,
            Buffer = _pixelCounter!.Buffer,
            Offset = 0,
            Size = ulong.MaxValue
        };
        api.CmdPipelineBarrier(commandBuffer, PipelineStageFlags.FragmentShaderBit | PipelineStageFlags.TransferBit, PipelineStageFlags.TransferBit,
            0, 0, null, 1, &barrier, 0, null);
        BufferCopy copy = new(0, 0, sizeof(int));
        api.CmdCopyBuffer(commandBuffer, _pixelCounterReset!.Buffer, _pixelCounter.Buffer, 1, &copy);

        barrier.SrcAccessMask = AccessFlags.TransferWriteBit;
        barrier.DstAccessMask = AccessFlags.ShaderReadBit | AccessFlags.ShaderWriteBit;
        api.CmdPipelineBarrier(commandBuffer, PipelineStageFlags.TransferBit, PipelineStageFlags.FragmentShaderBit,
            0, 0, null, 1, &barrier, 0, null);
    }

    internal void Term()
    {
        try { ReleaseCounterReadbacks(); }
        finally { TermResources(); }
    }

    private void TermResources()
    {
        _pixelBufferAddress = 0;
        try
        {
            _pixelBuffer?.Dispose();
        }
        finally
        {
            _pixelBuffer = null;
            try
            {
                _pixelCounter?.Dispose();
            }
            finally
            {
                _pixelCounter = null;
                try
                {
                    _pixelCounterReset?.Dispose();
                }
                finally
                {
                    _pixelCounterReset = null;
                    _abufferPointer?.Dispose();
                    _abufferPointer = null;
                }
            }
        }
    }

    internal bool IsFirstFrameAfterInit() => _firstFrameAfterInit;

    internal ulong GetPixelBufferAddress() => _pixelBufferAddress;

    internal ulong GetPixelBufferSize() => _pixelBuffer?.BufferSize ?? 0;

    private readonly List<CounterReadback> _counterReadbacks = [];
    private readonly Stack<CounterReadback> _freeCounterReadbacks = new();
    private bool _closingReadbacks;

    private sealed class CounterReadback(PvrVulkanOitBuffers owner) : IPvrVulkanDeletable
    {
        internal readonly PvrVulkanBuffer Buffer = new(owner._context, sizeof(uint), BufferUsageFlags.TransferDstBit,
            MemoryPropertyFlags.HostVisibleBit | MemoryPropertyFlags.HostCachedBit);
        internal ulong Capacity;
        internal bool Pending;

        // The flight manager releases this lease only after its command-pool fence.
        public void Dispose()
        {
            if (!Pending) return;
            try
            {
                uint requested = 0;
                Buffer.Download(sizeof(uint), &requested);
                if (requested > Capacity)
                    PvrRuntime.Log.Warn("Vulkan OIT overflow: requested {0} fragments, capacity {1}", requested, Capacity);
            }
            finally
            {
                Pending = false;
                if (!owner._closingReadbacks) owner._freeCounterReadbacks.Push(this);
            }
        }
    }

    internal void CopyPixelCounter(CommandBuffer commandBuffer, PvrVulkanCommandPool commandPool)
    {
        if (!_freeCounterReadbacks.TryPop(out var readback))
        {
            readback = new CounterReadback(this);
            bool stored = false;
            try { _counterReadbacks.Add(readback); stored = true; }
            finally { if (!stored) readback.Buffer.Dispose(); }
        }
        readback.Capacity = GetPixelBufferSize() / 16;
        commandPool.AddToFlight(readback);
        readback.Pending = true;
        Vk api = _context.Api;
        BufferMemoryBarrier barrier = new()
        {
            SType = StructureType.BufferMemoryBarrier,
            SrcAccessMask = AccessFlags.ShaderWriteBit, DstAccessMask = AccessFlags.TransferReadBit,
            SrcQueueFamilyIndex = uint.MaxValue, DstQueueFamilyIndex = uint.MaxValue,
            Buffer = _pixelCounter!.Buffer, Size = sizeof(uint)
        };
        api.CmdPipelineBarrier(commandBuffer, PipelineStageFlags.FragmentShaderBit, PipelineStageFlags.TransferBit,
            0, 0, null, 1, &barrier, 0, null);
        BufferCopy copy = new(0, 0, sizeof(uint));
        api.CmdCopyBuffer(commandBuffer, _pixelCounter.Buffer, readback.Buffer.Buffer, 1, &copy);
        barrier.Buffer = readback.Buffer.Buffer;
        barrier.SrcAccessMask = AccessFlags.TransferWriteBit;
        barrier.DstAccessMask = AccessFlags.HostReadBit;
        api.CmdPipelineBarrier(commandBuffer, PipelineStageFlags.TransferBit, PipelineStageFlags.HostBit,
            0, 0, null, 1, &barrier, 0, null);
    }

    private void ReleaseCounterReadbacks()
    {
        _closingReadbacks = true;
        try
        {
            if (_counterReadbacks.Any(readback => readback.Pending))
            {
                _context.WaitIdle();
                foreach (var readback in _counterReadbacks) readback.Dispose();
            }
        }
        finally
        {
            List<Exception>? failures = null;
            try
            {
                foreach (var readback in _counterReadbacks)
                {
                    readback.Pending = false;
                    try { readback.Buffer.Dispose(); }
                    catch (Exception exception) { (failures ??= []).Add(exception); }
                }
            }
            finally
            {
                _counterReadbacks.Clear();
                _freeCounterReadbacks.Clear();
                _closingReadbacks = false;
            }
            if (failures is not null) throw new AggregateException(failures);
        }
    }

    private void MakePixelBuffer()
    {
        PvrVulkanContext context = _context;
        uint maxStorageBufferRange = context.GetMaxStorageBufferRange();
        ulong allocSize = Math.Min((ulong)_pixelBufferSize, context.GetMaxMemoryAllocationSize());
        BufferUsageFlags usage = BufferUsageFlags.StorageBufferBit;
        if (allocSize > maxStorageBufferRange)
        {
            if (context.SupportsBufferDeviceAddress())
            {
                PvrRuntime.Log.Notice("PixelBuffer allocSize {0} > maxStorageBufferRange {1}; will use BDA", allocSize, maxStorageBufferRange);
                usage |= BufferUsageFlags.ShaderDeviceAddressBit;
            }
            else
            {
                PvrRuntime.Log.Notice("PixelBuffer allocSize {0} > maxStorageBufferRange {1}; capping allocSize, as the GPU doesn't support BDA", allocSize, maxStorageBufferRange);
                allocSize = maxStorageBufferRange;
            }
        }

        PvrVulkanBuffer? previousBuffer = _pixelBuffer;
        _pixelBuffer = new PvrVulkanBuffer(_context, allocSize, usage, MemoryPropertyFlags.DeviceLocalBit);
        previousBuffer?.Dispose();
        if ((usage & BufferUsageFlags.ShaderDeviceAddressBit) != 0)
        {
            var addressInfo = new BufferDeviceAddressInfo
            {
                SType = StructureType.BufferDeviceAddressInfo,
                Buffer = _pixelBuffer.Buffer
            };
            _pixelBufferAddress = context.Api.GetBufferDeviceAddress(context.GetDevice(), in addressInfo);
        }
        else
        {
            _pixelBufferAddress = 0;
        }
        PvrRuntime.Log.Debug("PixelBuffer allocated. size {0} address {1}", allocSize, _pixelBufferAddress);
    }
}
