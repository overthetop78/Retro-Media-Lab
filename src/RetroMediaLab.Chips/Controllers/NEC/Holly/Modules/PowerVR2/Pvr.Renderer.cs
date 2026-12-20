using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using System.Diagnostics;
using System.IO;


namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal sealed partial class PvrRenderer
{
    private readonly PvrGraphicsModule _module;

    internal PvrRenderer(PvrGraphicsModule module)
    {
        _module = module;
        MessageQueue = new PvrMessageQueue(this);
    }

    internal uint FrameCount = 1;
    internal PvrRenderBackend? Backend;

    private readonly ResetEvent RenderEnd = new();
    private uint _framebufferWriteCurrent = 1;
    private readonly ResetEvent VramRollback = new();

    private bool _renderCalled;
    internal uint FramebufferWatchStart;
    internal uint FramebufferWatchEnd;
    internal bool FramebufferDirty;

    private bool _renderPending;
    private bool _rendererEnabled = true;

    private bool _presented;
    private readonly uint[] FramebufferAddressHistory = [1, 1];

    private sealed class PvrMessageQueue
    {
        private readonly PvrRenderer _owner;
        internal PvrMessageQueue(PvrRenderer owner) => _owner = owner;
        internal enum MessageType
        {
            NoMessage = -1,
            Render,
            RenderFramebuffer,
            Present,
            Stop
        }

        private readonly record struct Message(MessageType Type, PvrFramebufferInfo Configuration);

        private readonly object _mutex = new();
        private readonly ResetEvent _enqueueEvent = new();
        private readonly ResetEvent _dequeueEvent = new();
        private readonly LinkedList<Message> _queue = new();

        internal void Enqueue(MessageType type, PvrFramebufferInfo configuration = default)
        {
            var message = new Message(type, configuration);
            if (_owner._module.ThreadedRendering)
            {
                bool duplicate;
                do
                {
                    duplicate = false;
                    lock (_mutex)
                    {
                        foreach (Message queued in _queue)
                        {
                            if (queued.Type == type)
                            {
                                duplicate = true;
                                break;
                            }
                        }
                        if (!duplicate || type == MessageType.Present)
                        {
                            const int MaxQueueDepth = 4;
                            if (_queue.Count >= MaxQueueDepth)
                            {
                                for (LinkedListNode<Message>? node = _queue.First; node is not null; node = node.Next)
                                {
                                    if (node.Value.Type == MessageType.Present)
                                    {
                                        _queue.Remove(node);
                                        break;
                                    }
                                }
                            }
                            _queue.AddLast(message);
                            duplicate = false;
                        }
                    }
                    if (duplicate)
                    {
                        if (type == MessageType.Stop)
                            return;
                        _dequeueEvent.Wait();
                    }
                } while (duplicate);
                _enqueueEvent.Set();
            }
            else
            {
                _owner._module.HostInputs.EnterHostFloatingPointMode();
                try
                {
                    while (_queue.Count != 0)
                        WaitAndExecute();
                    Execute(message);
                }
                finally
                {
                    _owner._module.HostInputs.RestoreGuestFloatingPointMode();
                }
            }
        }

        internal bool WaitAndExecute(int timeoutMs = -1) => Execute(Dequeue(timeoutMs));

        internal void WakeConsumer() => _enqueueEvent.Set();

        internal void ExecuteUntilProducerStops(Func<bool> producerStopped)
        {
            Message message;
            while ((message = Dequeue(producerStopped: producerStopped)).Type != MessageType.NoMessage)
                Execute(message);
        }

        internal void Reset()
        {
            lock (_mutex)
                _queue.Clear();
        }

        internal void CancelEnqueue()
        {
            lock (_mutex)
            {
                LinkedListNode<Message>? node = _queue.First;
                while (node is not null)
                {
                    LinkedListNode<Message>? next = node.Next;
                    if (node.Value.Type != MessageType.Render)
                        _queue.Remove(node);
                    node = next;
                }
                _dequeueEvent.Set();
            }
        }

        private Message Dequeue(int timeoutMs = -1, Func<bool>? producerStopped = null)
        {
#if FC_PROFILER
            using var profile = PvrRuntime.Profiler.Scope();
#endif

            var message = new Message(MessageType.NoMessage, default);
            while (true)
            {
                lock (_mutex)
                {
                    if (_queue.First is { } node)
                    {
                        message = node.Value;
                        _queue.RemoveFirst();
                    }
                }
                if (message.Type != MessageType.NoMessage)
                {
                    _dequeueEvent.Set();
                    break;
                }
                if (producerStopped?.Invoke() == true)
                {
                    lock (_mutex)
                        if (_queue.Count == 0)
                            break;
                    continue;
                }
                if (timeoutMs == -1)
                    _enqueueEvent.Wait();
                else if (!_enqueueEvent.Wait(timeoutMs))
                    break;
            }
            return message;
        }

        private bool Execute(Message message)
        {
            switch (message.Type)
            {
                case MessageType.Render:
                    Render();
                    return true;
                case MessageType.RenderFramebuffer:
                    RenderFramebuffer(message.Configuration);
                    return true;
                case MessageType.Present:
                    Present();
                    return true;
                case MessageType.Stop:
                case MessageType.NoMessage:
                default:
                    return false;
            }
        }

        private void Render()
        {
#if FC_PROFILER
            using var profile = PvrRuntime.Profiler.Scope();
#endif

            TaContext? context = _owner._module.RenderQueue.DequeueRender();
            if (context is null)
                return;

            PvrTaVertexParser.SetTileClipping(_owner.Backend!.Module, context.Rend);
            PvrTransformMatrix.GetScaledFramebufferSize(_owner.Backend!.Module, _owner.Backend.DisplaySettings, context.Rend, out int width, out int height);
            context.Rend.FramebufferWidth = (uint)width;
            context.Rend.FramebufferHeight = (uint)height;
            bool renderToScreen = !context.Rend.IsRtt && !_owner._module.EmulateFramebuffer;
            {
#if FC_PROFILER
                using var processProfile = PvrRuntime.Profiler.Scope("Renderer::Process");
#endif
                try
                {
                    _owner.Backend!.Process(context);
                }
                catch
                {
                    _owner.RenderEnd.Set();
                    _owner.AllowRollback();
                    _owner._module.RenderQueue.FinishRender(context);
                    throw;
                }
            }

            if (renderToScreen)
                _owner.RenderEnd.Set();
            _owner.AllowRollback();
            {
#if FC_PROFILER
                using var renderProfile = PvrRuntime.Profiler.Scope("Renderer::Render");
#endif
                try
                {
                    _owner.Backend!.Render();
                }
                catch
                {
                    if (!renderToScreen)
                        _owner.RenderEnd.Set();
                    _owner._module.RenderQueue.FinishRender(context);
                    throw;
                }
            }

            if (!renderToScreen)
                _owner.RenderEnd.Set();
            else if (_owner._module.DelayFrameSwapping && _owner._framebufferWriteCurrent == _owner.Backend!.Module.Registers.FB_R_SOF1)
                Present();

            _owner._module.RenderQueue.FinishRender(context);
        }

        private void RenderFramebuffer(in PvrFramebufferInfo configuration)
        {
#if FC_PROFILER
            using var profile = PvrRuntime.Profiler.Scope();
#endif
            _owner.Backend!.RenderFramebuffer(configuration);
        }

        private void Present()
        {
#if FC_PROFILER
            using var profile = PvrRuntime.Profiler.Scope();
#endif

            if (_owner.Backend!.Present())
            {
                _owner._presented = true;
                if (!_owner._module.ThreadedRendering && !_owner._module.VblankPacing && _owner._module.IsFrameSyncActive?.Invoke() != true)
                    _owner._module.StopCpu();
            }
        }
    }

    private readonly PvrMessageQueue MessageQueue;

    internal void WakeRenderConsumer() => MessageQueue.WakeConsumer();

    internal void RenderUntilProducerStops(Func<bool> producerStopped) =>
        MessageQueue.ExecuteUntilProducerStops(producerStopped);

    internal partial bool SingleFrame(in bool enabled)
    {
#if FC_PROFILER
        using var profile = PvrRuntime.Profiler.Scope();
#endif

        int timeout = _module.Registers.SPG_CONTROL.IsPAL() ? 23 : 20;
        _presented = false;
        while (enabled && !_presented)
        {
            if (!MessageQueue.WaitAndExecute(timeout))
                return false;
        }
        return true;
    }




    private void CreateRenderer()
    {
#if PVR_NO_RENDERER
        Backend = new PvrNoRenderer(_module, new PvrDisplaySettings());
#else
        switch (_module.RendererType)
        {
#if PVR_USE_OPENGL
            default:
            case PvrRenderType.OpenGL:
                Backend = PvrRuntime.CreateOpenGlRenderer();
                break;
#if !PVR_USE_GLES2 && !PVR_APPLE
            case PvrRenderType.OpenGlOit:
                Backend = PvrRuntime.CreateOpenGlOitRenderer();
                break;
#endif
#else
            default:
                break;
#endif
#if PVR_USE_VULKAN
            case PvrRenderType.Vulkan:
                Backend = PvrRuntime.CreateVulkanRenderer();
                break;
            case PvrRenderType.VulkanOit:
                Backend = PvrRuntime.CreateVulkanOitRenderer();
                break;
#endif
#if PVR_USE_DX11
            case PvrRenderType.DirectX11:
                Backend = PvrRuntime.CreateDirectX11Renderer();
                break;
            case PvrRenderType.DirectX11Oit:
                Backend = PvrRuntime.CreateDirectX11OitRenderer();
                break;
#endif
        }
#endif
    }

    internal partial bool Init()
    {
        if (Backend is null)
            CreateRenderer();
        return InitializeBackend(ref Backend, Backend?.Module ?? _module, Backend?.DisplaySettings ?? new PvrDisplaySettings());
    }

    internal bool Init(PvrGraphicsContext context)
    {
        bool selected = ReferenceEquals(Backend, context.Renderer);
        try
        {
            return InitializeBackend(ref context.Renderer, context.Module, context.DisplaySettings);
        }
        finally
        {
            if (selected)
                Backend = context.Renderer;
        }
    }

    private bool InitializeBackend(ref PvrRenderBackend? renderer, PvrGraphicsModule module, PvrDisplaySettings displaySettings)
    {
        _rendererEnabled = true;
        bool success = renderer is not null && renderer.Init();
        if (!success)
        {
            renderer?.Dispose();
            renderer = new PvrNoRenderer(module, displaySettings);
            renderer.Init();
        }
        return success;
    }

    internal partial void Term() => Term(Backend);

    internal void Term(PvrRenderBackend? renderer)
    {
        if (ReferenceEquals(Backend, renderer))
            CancelEmulationWait();
        if (renderer is not null)
        {
            try
            {
                renderer.Term();
            }
            finally
            {
                try
                {
                    renderer.Dispose();
                }
                finally
                {
                    if (ReferenceEquals(Backend, renderer))
                        Backend = null;
                }
            }
        }
    }

    internal partial void Reset()
    {
        _module.RenderQueue.FinishRender(_module.RenderQueue.DequeueRender());
        _renderCalled = false;
        _renderPending = false;
        FrameCount = 1;
        _framebufferWriteCurrent = 1;
        MessageQueue.Reset();
        _rendererEnabled = true;
        FramebufferAddressHistory[0] = 1;
        FramebufferAddressHistory[1] = 1;
        Backend?.SwapIntervals.Reset();
    }

    internal unsafe partial void StartRender()
    {
        _renderCalled = true;
        _renderPending = false;

        TaContext? context = null;
        uint* addresses = stackalloc uint[10];
        int count = PvrTaVertexParser.GetTaContextAddresses(_module, addresses);
        if (count > 0)
        {
            context = _module.Contexts.TaContextPop(addresses[0]);
            if (context is not null)
            {
                TaContext linked = context;
                for (int i = 1; i < count; i++)
                {
                    linked.NextContext = _module.Contexts.TaContextPop(addresses[i]);
                    if (linked.NextContext is not null)
                        linked = linked.NextContext;
                    else
                        Trace.TraceInformation($"rend_start_render: Context{i} @ {addresses[i]:x} not found");
                }
            }
            else
                Trace.TraceInformation($"rend_start_render: Context0 @ {addresses[0]:x} not found");
        }
        else
            Trace.TraceInformation("rend_start_render: No context not found");

        _module.ScanGenerator.ScheduleRenderDone(context);

        if (context is null)
            return;

        _module.Parser.FillBgp(_module, context);

        context.Rend.IsRtt = (_module.Registers.FB_W_SOF1 & 0x1000000) != 0;
        context.Rend.FbWSof1 = _module.Registers.FB_W_SOF1;
        context.Rend.FbWCtrl.full = _module.Registers.FB_W_CTRL.full;

        context.Rend.GlobClip.X = ((int)_module.Registers.TA_GLOB_TILE_CLIP.tile_x_num + 1) * 32;
        context.Rend.GlobClip.Y = ((int)_module.Registers.TA_GLOB_TILE_CLIP.tile_y_num + 1) * 32;
        context.Rend.ScalerCtl = _module.Registers.SCALER_CTL;
        context.Rend.FbClip.Origin.X = (int)_module.Registers.FB_X_CLIP.min;
        context.Rend.FbClip.Origin.Y = (int)_module.Registers.FB_Y_CLIP.min;
        context.Rend.FbClip.Size.X = (int)(_module.Registers.FB_X_CLIP.max - _module.Registers.FB_X_CLIP.min + 1);
        context.Rend.FbClip.Size.Y = (int)(_module.Registers.FB_Y_CLIP.max - _module.Registers.FB_Y_CLIP.min + 1);
        context.Rend.FbWLineStride = _module.Registers.FB_W_LINESTRIDE.stride;

        context.Rend.FogClampMin = _module.Registers.FOG_CLAMP_MIN;
        context.Rend.FogClampMax = _module.Registers.FOG_CLAMP_MAX;

        if (!context.Rend.IsRtt)
        {
            if (_module.Registers.FB_W_SOF1 != FramebufferAddressHistory[0]
                && _module.Registers.FB_W_SOF1 != FramebufferAddressHistory[1])
            {
                context.Rend.ClearFramebuffer = true;
                FramebufferAddressHistory[0] = FramebufferAddressHistory[1];
                FramebufferAddressHistory[1] = _module.Registers.FB_W_SOF1;
            }
            else
                context.Rend.ClearFramebuffer = false;
            _module.NotifyFrameEnd?.Invoke();
            Backend?.SwapIntervals.Render();
            if (!_module.EmulateFramebuffer)
                context.Rend.SwapInterval = Backend?.SwapIntervals.SwapInterval() ?? 1;
            else
                context.Rend.SwapInterval = 1;
        }

        if (_module.RenderQueue.QueueRender(context))
        {
            PvrTextureConversion.UpdatePalette(_module);
            _renderPending = true;
            MessageQueue.Enqueue(PvrMessageQueue.MessageType.Render);
            if (!_module.DelayFrameSwapping && !context.Rend.IsRtt && !_module.EmulateFramebuffer)
                MessageQueue.Enqueue(PvrMessageQueue.MessageType.Present);
        }
    }

    internal partial int EndRender(int tag, int cycles, int jitter, nint argument)
    {
        if (_module.IsGeometryEnabled)
        {
            _module.RaiseInterrupt(PvrInterrupt.RenderDone, secondary: true);
            _module.RaiseInterrupt(PvrInterrupt.RenderDoneIsp, secondary: true);
            _module.RaiseInterrupt(PvrInterrupt.RenderDoneVd, secondary: true);
        }
        else
        {
            _module.RaiseInterrupt(PvrInterrupt.RenderDone);
            _module.RaiseInterrupt(PvrInterrupt.RenderDoneIsp);
            _module.RaiseInterrupt(PvrInterrupt.RenderDoneVd);
        }
        if (_renderPending && _module.ThreadedRendering)
            RenderEnd.Wait();

        return 0;
    }

    internal partial void Vblank()
    {
        if (_module.EmulateFramebuffer
            || (!_renderCalled && FramebufferDirty && _module.Registers.FB_R_CTRL.fb_enable != 0))
        {
            if (IsEnabled())
            {
                PvrFramebufferInfo info = default;
                info.Update(_module);
                MessageQueue.Enqueue(PvrMessageQueue.MessageType.RenderFramebuffer, info);
                MessageQueue.Enqueue(PvrMessageQueue.MessageType.Present);
                if (!_module.EmulateFramebuffer)
                    Debug.WriteLine("Direct framebuffer write detected");
            }
            FramebufferDirty = false;
        }
        _renderCalled = false;
        CheckFramebufferWrite();
        _module.NotifyVblank();
        Backend?.SwapIntervals.Vblank();
    }

    internal partial void CheckFramebufferWrite()
    {
        uint size = (_module.Registers.FB_R_SIZE.fb_y_size + 1)
            * (_module.Registers.FB_R_SIZE.fb_x_size + _module.Registers.FB_R_SIZE.fb_modulus) * 4;
        FramebufferWatchStart = (_module.Registers.SPG_CONTROL.interlace != 0
            ? _module.Registers.FB_R_SOF2 : _module.Registers.FB_R_SOF1) & _module.VramMask;
        FramebufferWatchEnd = FramebufferWatchStart + size;
    }

    internal partial void CancelEmulationWait()
    {
        if (_module.ThreadedRendering)
        {
            _module.RenderQueue.FinishRender(null);
            RenderEnd.Set();
            AllowRollback();
            MessageQueue.CancelEnqueue();
            MessageQueue.Enqueue(PvrMessageQueue.MessageType.Stop);
        }
    }

    internal partial void SetFramebufferWriteAddress(uint framebufferWriteStart)
    {
        if ((framebufferWriteStart & 0x1000000) != 0)
            return;
        _framebufferWriteCurrent = framebufferWriteStart;
    }

    internal partial void SwapFrame(uint framebufferReadStart)
    {
        if (!_module.EmulateFramebuffer && framebufferReadStart == _framebufferWriteCurrent && IsEnabled())
            MessageQueue.Enqueue(PvrMessageQueue.MessageType.Present);
    }

    internal partial void DisableRollback() => VramRollback.Reset();

    internal partial void AllowRollback() => VramRollback.Set();

    internal partial void StartRollback()
    {
        if (_module.ThreadedRendering)
            VramRollback.Wait();
    }

    internal partial void Enable(bool enabled) => _rendererEnabled = enabled;

    internal partial bool IsEnabled() => _rendererEnabled;

    internal partial void Serialize(BinaryWriter serializer)
    {
        serializer.Write(_framebufferWriteCurrent);
        serializer.Write(_renderCalled);
        serializer.Write(FramebufferDirty);
        serializer.Write(FramebufferWatchStart);
        serializer.Write(FramebufferWatchEnd);
    }

    internal partial void Deserialize(BinaryReader deserializer, int version)
    {
        _framebufferWriteCurrent = deserializer.ReadUInt32();
        if (version >= 20)
        {
            _renderCalled = deserializer.ReadBoolean();
            FramebufferDirty = deserializer.ReadBoolean();
            FramebufferWatchStart = deserializer.ReadUInt32();
            FramebufferWatchEnd = deserializer.ReadUInt32();
        }
        _renderPending = false;
        FramebufferAddressHistory[0] = 1;
        FramebufferAddressHistory[1] = 1;
    }

    private sealed class ResetEvent
    {
        private readonly object _mutex = new();
        private bool _state;

        internal void Set()
        {
            lock (_mutex)
            {
                _state = true;
                Monitor.Pulse(_mutex);
            }
        }

        internal void Reset()
        {
            lock (_mutex)
                _state = false;
        }

        internal bool Wait(int timeoutMs)
        {
            lock (_mutex)
            {
                if (!_state)
                    Monitor.Wait(_mutex, timeoutMs);
                bool result = _state;
                _state = false;
                return result;
            }
        }

        internal void Wait()
        {
            lock (_mutex)
            {
                if (!_state)
                    Monitor.Wait(_mutex);
                _state = false;
            }
        }
    }
}

internal sealed class PvrSwapIntervalDetector : IDisposable
    {
        private readonly PvrEventManager _events;
        private readonly PvrGraphicsModule _module;
        private int _lastInterval;
        private int _stable;
        private int _unstable;
        private int _currentInterval;
        private ulong _lastRender;
        private ulong _renderInterval;
        private float _averageRenderInterval;
        private int _renders;
        private int _rendersFullSpeed;

        internal PvrSwapIntervalDetector(PvrGraphicsModule module)
        {
            _module = module;
            _events = module.Events;
            _events.Listen(PvrEvent.LoadState, OnEvent, this);
            Reset();
        }

        public void Dispose() => _events.Unlisten(PvrEvent.LoadState, OnEvent, this);

        internal void Render()
        {
            ulong now = _module.ReadClockCycles();
            if (_lastRender != 0)
                _renderInterval = now - _lastRender;
            _lastRender = now;
            _renders++;
        }

        internal void Vblank()
        {
            _averageRenderInterval = 0.1f * _renderInterval + 0.9f * _averageRenderInterval;
            if (_renders != 0)
            {
                _renders = 0;
                _rendersFullSpeed++;
                if (_rendersFullSpeed >= 3)
                {
                    _lastInterval = 1;
                    _currentInterval = 1;
                    return;
                }
            }
            else
                _rendersFullSpeed = 0;

            float vblankPerRender = _averageRenderInterval / (_module.Registers.SPG_CONTROL.IsPAL() ? 4_000_000 : 3_333_400);
            int interval = (int)MathF.Round(vblankPerRender, MidpointRounding.AwayFromZero);
            float fraction = MathF.Abs(vblankPerRender - interval);
            if ((interval == 2 && fraction <= .05f) || (interval == 1 && fraction <= .2f))
            {
                if (_lastInterval == interval)
                {
                    if (++_stable >= 10)
                        _currentInterval = Math.Min(_lastInterval, 2);
                    _unstable = 0;
                }
                else
                {
                    _stable = 0;
                    _lastInterval = interval;
                    _unstable++;
                }
            }
            else
            {
                _stable = 0;
                _unstable++;
            }
            if (_unstable >= 30 && vblankPerRender < 2f)
                _currentInterval = 1;
        }

        internal int SwapInterval() => _currentInterval;

        internal void Reset()
        {
            _lastInterval = 1;
            _stable = 0;
            _unstable = 0;
            _currentInterval = 1;

            _lastRender = 0;
            _renderInterval = 0;
            _averageRenderInterval = 0f;
            _renders = 0;
            _rendersFullSpeed = 0;
        }

        private static void OnEvent(PvrEvent @event, object argument)
        {
            var self = (PvrSwapIntervalDetector)argument;
            self._lastRender = 0;
            self._lastInterval = 1;
        }
    }
