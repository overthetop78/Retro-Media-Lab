using System.Runtime.ExceptionServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class ExecutionEngine
    {
        public void Dispose()
        {
            if (_disposed)
                return;
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(IrErrors.Link);
            if (_running)
                throw new InvalidOperationException(IrErrors.FrameBusy);
            ExceptionDispatchInfo? error = null;
            void Release(Action cleanup)
            {
                try
                {
                    cleanup();
                }
                catch (Exception exception)
                {
                    error ??= ExceptionDispatchInfo.Capture(exception);
                }
            }
            try
            {
                if (_compilations is not null)
                    Release(_compilations.Dispose);
                if (_attached)
                {
                    try
                    {
                        Release(() => _frontend.DetachMemory(_memoryContext));
                    }
                    finally
                    {
                        _attached = false;
                    }
                }
            }
            finally
            {
                try
                {
                    if (_memoryContext is not null)
                        Release(_memoryContext.Detach);
                    if (_bindings is not null)
                        Release(_bindings.Dispose);
                }
                finally
                {
                    try
                    {
                        if (_callbacks is not null)
                            Release(_callbacks.Dispose);
                        if (_entry is not null)
                            Release(_entry.Dispose);
                        _entry = null;
                    }
                    finally
                    {
                        if (_memory is not null)
                            Release(_memory.Dispose);
                        if (_frames is not null)
                            Release(_frames.Dispose);
                        _heat.Clear();
                        _heatOrder.Clear();
                        _disposed = true;
                        if (_compilerOwner is not null)
                            Release(_compilerOwner.Dispose);
                        _compilerOwner = null;
                    }
                }
            }
            GC.KeepAlive(this);
            error?.Throw();
        }
    }
}
