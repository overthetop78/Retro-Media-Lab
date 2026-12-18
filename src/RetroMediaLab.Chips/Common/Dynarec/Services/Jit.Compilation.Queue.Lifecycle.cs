namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class CompilationQueue
    {
        internal void Pump(Action<CompilationWork> install)
        {
            EnsureOwner();
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(install);
            if (_pumping)
                throw new InvalidOperationException(IrErrors.Compilation);
            _pumping = true;
            _ready.Clear();
            try
            {
                foreach (CompilationWork work in _pending.Values)
                {
                    if (work.Completion.IsCompleted)
                        _ready.Add(work);
                }
                foreach (CompilationWork work in _ready)
                {
                    _pending.Remove(work.Identity.Key);
                    try
                    {
                        work.Completion.GetAwaiter().GetResult();
                        install(work);
                    }
                    finally
                    {
                        work.Dispose();
                    }
                }
            }
            finally
            {
                _ready.Clear();
                _pumping = false;
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            EnsureOwner();
            if (_pumping)
                throw new InvalidOperationException(IrErrors.Compilation);
            _disposed = true;
            List<Exception>? errors = null;
            try
            {
                try
                {
                    _stop.Cancel();
                }
                catch (Exception exception)
                {
                    Remember(ref errors, exception);
                }
                foreach (CompilationWork work in _pending.Values)
                {
                    try
                    {
                        work.Completion.GetAwaiter().GetResult();
                        if (work.Error is not null)
                            Remember(ref errors, work.Error);
                    }
                    catch (Exception exception)
                    {
                        Remember(ref errors, exception);
                    }
                    finally
                    {
                        try
                        {
                            work.Dispose();
                        }
                        catch (Exception exception)
                        {
                            Remember(ref errors, exception);
                        }
                    }
                }
            }
            finally
            {
                _pending.Clear();
                _ready.Clear();
                _stop.Dispose();
            }
            if (errors is not null)
                throw new AggregateException(IrErrors.Compilation, errors);
        }

        private static void Remember(ref List<Exception>? errors, Exception exception)
        {
            errors ??= [];
            errors.Add(exception);
        }
    }
}
