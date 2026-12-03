using System;
using System.Runtime.InteropServices;
using Vortice.Direct3D11;
using Vortice.DXGI;

namespace RetroMediaLab.Chips.Video.NEC.PowerVr2.Direct3D11;

internal sealed unsafe class PvrDx11OitBuffers
{
    internal void Init(ID3D11Device device, ID3D11DeviceContext deviceContext)
    {
        ReleaseCounterReadbacks();
        _device = device;
        _deviceContext = deviceContext;
        _pixelsBufferView?.Dispose();
        _pixelsBufferView = null;
        _pixelsBuffer?.Dispose();
        _pixelsBuffer = null;
        BufferDescription description = new()
        {
            ByteWidth = (uint)Math.Min(PvrConfiguration.PixelBufferSize, uint.MaxValue),
            Usage = ResourceUsage.Default,
            BindFlags = BindFlags.UnorderedAccess,
            MiscFlags = ResourceOptionFlags.BufferStructured,
            StructureByteStride = 16
        };

        var result = device.CreateBuffer(description, null, out _pixelsBuffer);
        if (result.Failure)
        {
            const uint resourceSizeLimit = 128u * 1024u * 1024u;
            if (description.ByteWidth > resourceSizeLimit)
            {
                description.ByteWidth = resourceSizeLimit;
                result = device.CreateBuffer(description, null, out _pixelsBuffer);
            }
            if (result.Failure)
            {
                PvrRuntime.Warn($"Pixels buffer creation failed: {result.Code:x}");
                return;
            }
        }

        UnorderedAccessViewDescription viewDescription = new()
        {
            Format = Format.Unknown,
            ViewDimension = UnorderedAccessViewDimension.Buffer,
            Buffer = new BufferUnorderedAccessView
            {
                FirstElement = 0,
                Flags = BufferUnorderedAccessViewFlags.Counter,
                NumElements = description.ByteWidth / description.StructureByteStride
            }
        };

        result = device.CreateUnorderedAccessView(_pixelsBuffer!, viewDescription, out _pixelsBufferView);
        _fragmentCapacity = viewDescription.Buffer.NumElements;
        if (result.Failure)
            PvrRuntime.Warn($"Pixels buffer UAV creation failed: {result.Code:x}");
    }

    internal void Resize(int width, int height)
    {
        if (_width >= width && _height >= height)
            return;

        _width = Math.Max(_width, width);
        _height = Math.Max(_height, height);
        _abufferPointersView?.Dispose();
        _abufferPointersView = null;
        _abufferPointersTexture?.Dispose();
        _abufferPointersTexture = null;
        Texture2DDescription textureDescription = new()
        {
            Width = (uint)_width,
            Height = (uint)_height,
            ArraySize = 1,
            SampleDescription = new SampleDescription(1, 0),
            Usage = ResourceUsage.Default,
            BindFlags = BindFlags.ShaderResource | BindFlags.UnorderedAccess,
            Format = Format.R32_UInt,
            MipLevels = 1
        };

        uint pitch = (uint)(_width * sizeof(int));
        nuint length = (nuint)pitch * (uint)_height;
        void* initialData = NativeMemory.Alloc(length);
        try
        {
            NativeMemory.Fill(initialData, length, 0xff);
            SubresourceData data = new((nint)initialData, pitch, 0);
            var result = _device!.CreateTexture2D(textureDescription, data, out _abufferPointersTexture);
            if (result.Failure)
            {
                PvrRuntime.Warn($"A-buffer texture creation failed: {result.Code:x}");
                return;
            }
        }
        finally
        {
            NativeMemory.Free(initialData);
        }

        UnorderedAccessViewDescription viewDescription = new()
        {
            Format = Format.Unknown,
            ViewDimension = UnorderedAccessViewDimension.Texture2D
        };
        var viewResult = _device.CreateUnorderedAccessView(_abufferPointersTexture!, viewDescription, out _abufferPointersView);
        if (viewResult.Failure)
            PvrRuntime.Warn($"A-buffer texture UAV creation failed: {viewResult.Code:x}");
    }

    internal void Bind()
    {
        CopyCounterBeforeReset();
        nint* views = stackalloc nint[2] { _pixelsBufferView?.NativePointer ?? 0, _abufferPointersView?.NativePointer ?? 0 };
        uint* initialCounts = stackalloc uint[2] { 0, uint.MaxValue };
        SetRenderTargetsAndUnorderedAccessViews(_deviceContext!,
            uint.MaxValue, null, 0, 1, 2, views, initialCounts);
    }

    internal static void SetRenderTargetsAndUnorderedAccessViews(ID3D11DeviceContext context,
        uint targetCount, nint* targets, nint depthStencil, uint uavStart, uint uavCount, nint* views, uint* initialCounts)
    {
        const int omSetRenderTargetsAndUnorderedAccessViewsSlot = 34;
        nint instance = context.NativePointer;
        var function = (delegate* unmanaged[Stdcall]<nint, uint, nint*, nint, uint, uint, nint*, uint*, void>)
            (*(nint**)instance)[omSetRenderTargetsAndUnorderedAccessViewsSlot];
        function(instance, targetCount, targets, depthStencil, uavStart, uavCount, views, initialCounts);
    }

    internal void Term()
    {
        try { ReleaseCounterReadbacks(); }
        finally { TermResources(); }
    }

    private void TermResources()
    {
        _width = 0;
        _height = 0;
        try
        {
            _abufferPointersView?.Dispose();
        }
        finally
        {
            try
            {
                _abufferPointersTexture?.Dispose();
            }
            finally
            {
                try
                {
                    _pixelsBufferView?.Dispose();
                }
                finally
                {
                    try
                    {
                        _pixelsBuffer?.Dispose();
                    }
                    finally
                    {
                        _abufferPointersView = null;
                        _abufferPointersTexture = null;
                        _pixelsBufferView = null;
                        _pixelsBuffer = null;
                        _deviceContext = null;
                        _device = null;
                    }
                }
            }
        }
    }

    private int _width;
    private int _height;
    private ID3D11Device? _device;
    private ID3D11DeviceContext? _deviceContext;
    private ID3D11Texture2D? _abufferPointersTexture;
    private ID3D11UnorderedAccessView? _abufferPointersView;
    private ID3D11Buffer? _pixelsBuffer;
    private ID3D11UnorderedAccessView? _pixelsBufferView;
    private uint _fragmentCapacity;
    private sealed class CounterReadback
    {
        internal ID3D11Buffer? Buffer;
        internal uint Capacity;
        internal bool Pending;
    }
    private readonly CounterReadback[] _counterReadbacks = [new(), new()];
    private ID3D11Query? _counterCompletion;
    private int _nextCounterReadback;
    private bool _counterBusyReported;

    private void CopyCounterBeforeReset()
    {
        if (_pixelsBufferView is null)
            return;
        foreach (var slot in _counterReadbacks)
        {
            if (!slot.Pending) continue;
            var result = _deviceContext!.Map(slot.Buffer!, 0, MapMode.Read,
                Vortice.Direct3D11.MapFlags.DoNotWait, out MappedSubresource mapped);
            if (result == Vortice.DXGI.ResultCode.WasStillDrawing) continue;
            result.CheckError();
            uint requested;
            try { requested = *(uint*)mapped.DataPointer; }
            finally { _deviceContext.Unmap(slot.Buffer!, 0); }
            slot.Pending = false;
            if (requested > slot.Capacity)
                PvrRuntime.Log.Warn("Direct3D11 OIT overflow: requested {0} fragments, capacity {1}", requested, slot.Capacity);
        }
        for (int i = 0; i < _counterReadbacks.Length; i++)
        {
            int index = (_nextCounterReadback + i) % _counterReadbacks.Length;
            var slot = _counterReadbacks[index];
            if (slot.Pending) continue;
            _counterCompletion ??= _device!.CreateQuery(QueryType.Event);
            if (slot.Buffer is null)
            {
                BufferDescription description = new()
                {
                    ByteWidth = sizeof(uint), Usage = ResourceUsage.Staging,
                    CPUAccessFlags = CpuAccessFlags.Read
                };
                _device!.CreateBuffer(description, null, out slot.Buffer).CheckError();
            }
            _deviceContext!.CopyStructureCount(slot.Buffer, 0, _pixelsBufferView);
            slot.Capacity = _fragmentCapacity;
            slot.Pending = true;
            _nextCounterReadback = (index + 1) % _counterReadbacks.Length;
            _counterBusyReported = false;
            return;
        }
        if (!_counterBusyReported)
        {
            PvrRuntime.Log.Warn("Direct3D11 OIT counter diagnostic busy: sample not copied; rendering unchanged");
            _counterBusyReported = true;
        }
    }

    private void ReleaseCounterReadbacks()
    {
        try
        {
            if (_counterCompletion is not null && _deviceContext is not null && _device is not null
                && _counterReadbacks.Any(slot => slot.Pending) && _device.DeviceRemovedReason.Success)
            {
                _deviceContext.End(_counterCompletion);
                _deviceContext.Flush();
                while (true)
                {
                    var result = _deviceContext.GetData(_counterCompletion, nint.Zero, 0, AsyncGetDataFlags.DoNotFlush);
                    if (result.Code == 0 || _device.DeviceRemovedReason.Failure) break;
                    result.CheckError();
                    System.Threading.Thread.Yield();
                }
            }
        }
        finally
        {
            try { ReleaseCounterReadback(_counterReadbacks[0]); }
            finally
            {
                try { ReleaseCounterReadback(_counterReadbacks[1]); }
                finally
                {
                    try { _counterCompletion?.Dispose(); }
                    finally
                    {
                        _counterCompletion = null;
                        _fragmentCapacity = 0;
                        _nextCounterReadback = 0;
                        _counterBusyReported = false;
                    }
                }
            }
        }
    }

    private static void ReleaseCounterReadback(CounterReadback slot)
    {
        try { slot.Buffer?.Dispose(); }
        finally { slot.Buffer = null; slot.Pending = false; }
    }
}
