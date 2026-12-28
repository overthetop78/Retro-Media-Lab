using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class NativeRuntime
    {
        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            if (_running || _execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            Exception? first = null;
            try
            {
                Release(_groupRegistration); _groupRegistration = null;
                Release(_memorySubscription); _memorySubscription = null;
                _lastDomain = null;
                foreach (BindingDomain domain in _domains.Values) Release(domain);
                _domains.Clear();
            }
            finally
            {
                try { Release(_missing); _missing = null; }
                finally
                {
                    try { Release(_entry); _entry = null; }
                    finally
                    {
                        try { Release(_serviceLease); _serviceLease = null; }
                        finally
                        {
                            try { Release(_memoryLease); _memoryLease = null; }
                            finally
                            {
                                try
                                {
                                    Release(_arena);
                                    _arena = null;
                                }
                                finally
                                {
                                    try { _boundReferences.Dispose(); }
                                    catch (Exception error)
                                    {
                                        first = first is null ? error :
                                            new AggregateException(first, error);
                                    }
                                    finally
                                    {
                                        _hasBoundReferences = false;
                                        _disposed = true;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            if (first is not null) throw Errors.Wrap(first);
            void Release(IDisposable? resource)
            {
                try { resource?.Dispose(); }
                catch (Exception error) { first = first is null ? error : new AggregateException(first, error); }
            }
        }
    }
}
