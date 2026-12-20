using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal sealed unsafe class PvrTaRenderQueue : IDisposable
{
    private readonly PvrGraphicsModule _module;
    internal uint FrameSkipCount;
    private int _renderCount;

    internal PvrTaRenderQueue(PvrGraphicsModule module) => _module = module;

    private TaContext? _renderQueue;
    private readonly object FrameFinishedMutex = new();
    private bool _frameFinished;

    internal bool QueueRender(TaContext context)
    {
        _module.Verify(context is not null);
        ArgumentNullException.ThrowIfNull(context);
        lock (FrameFinishedMutex)
        {
            bool skipFrame = !_module.Renderer.IsEnabled();
            if (!skipFrame)
            {
                _renderCount++;
                if (_renderCount % (_module.SkipFrame + 1) != 0)
                    skipFrame = true;
                else if (_module.ThreadedRendering && _renderQueue is not null
                    && (_module.AutoSkipFrame == 0 || (_module.AutoSkipFrame == 1 && _module.ScanGenerator.SH4FastEnough)))
                {
                    while (_renderQueue is not null && !_frameFinished)
                        Monitor.Wait(FrameFinishedMutex);
                }
            }

            if (skipFrame || _renderQueue is not null)
            {
                RecycleContext(context);
                if (_module.Renderer.IsEnabled())
                    FrameSkipCount++;
                return false;
            }
            _module.Renderer.DisableRollback();
            _frameFinished = false;
            _module.Verify(_renderQueue is null);
            Volatile.Write(ref _renderQueue, context);
            return true;
        }
    }

    internal TaContext? DequeueRender()
    {
        TaContext? context = Volatile.Read(ref _renderQueue);
        if (context is not null)
            _module.Renderer.FrameCount++;
        return context;
    }

    internal void FinishRender(TaContext? context)
    {
        lock (FrameFinishedMutex)
        {
            if (context is not null)
            {
                _module.Verify(_renderQueue == context);
                RecycleContext(context);
                Volatile.Write(ref _renderQueue, null);
            }
            _frameFinished = true;
            Monitor.PulseAll(FrameFinishedMutex);
        }
    }

    private readonly object PoolMutex = new();
    private readonly List<TaContext> ContextPool = [];

    internal TaContext AllocateContext()
    {
        TaContext? context = null;
        lock (PoolMutex)
        {
            if (ContextPool.Count != 0)
            {
                context = ContextPool[^1];
                ContextPool.RemoveAt(ContextPool.Count - 1);
            }
        }

        if (context is null)
        {
            context = new TaContext(_module);
            bool allocated = false;
            try
            {
                context.Allocate();
                allocated = true;
            }
            finally
            {
                if (!allocated)
                    context.Dispose();
            }
        }
        return context;
    }

    internal void RecycleContext(TaContext context)
    {
        if (context.NextContext is not null)
            RecycleContext(context.NextContext);
        lock (PoolMutex)
        {
            if (ContextPool.Count > 3)
                context.Dispose();
            else
            {
                context.Reset();
                ContextPool.Add(context);
            }
        }
    }

    internal void ClearPool()
    {
        lock (PoolMutex)
        {
            foreach (TaContext context in ContextPool)
                context.Dispose();
            ContextPool.Clear();
        }
    }

    public void Dispose()
    {
        try { FinishRender(Volatile.Read(ref _renderQueue)); }
        finally { ClearPool(); }
    }
}
