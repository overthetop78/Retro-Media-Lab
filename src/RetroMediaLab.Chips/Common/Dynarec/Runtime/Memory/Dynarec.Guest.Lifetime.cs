using System;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal sealed partial class GuestMemory : IDisposable
    {
        internal void CollectRetired()
        {
            EnsureOwner();
            if (_execution.IsExecuting || _activeExecutions != 0) return;
            Exception? first = null;
            foreach (Page page in _retired)
                try { Release(page); } catch (Exception error) { first ??= error; }
            _retired.Clear();
            if (first is not null) throw Errors.Wrap(first);
        }

        private void Retire(Page page)
        {
            if (_execution.IsExecuting || _activeExecutions != 0) _retired.Add(page);
            else Release(page);
        }
        private void Release(Page page)
        {
            NativePage* native = page.Native;
            page.Native = null;
            NativeMemory.Free(native);
            Backing backing = page.Owner;
            if (--backing.References == 0)
            {
                _backings.Remove((backing.Native->Host, backing.Native->Length));
                backing.Dispose();
            }
        }

        ~GuestMemory() { try { ReleaseResources(false); } catch { } }
        public void Dispose()
        {
            ReleaseResources(true);
            GC.SuppressFinalize(this);
        }
        private void ReleaseResources(bool checkThread)
        {
            if (_disposed) return;
            if (checkThread)
            {
                EnsureOwner();
                if (_execution.IsExecuting || _activeExecutions != 0) throw Errors.Create(ErrorCode.Session);
            }
            Exception? first = null;
            try
            {
                if (_tables is not null)
                    foreach (NativeAddressTable? table in _tables)
                        try
                        {
                            if (checkThread) table?.Dispose();
                            else table?.ReleaseAllocations();
                        }
                        catch (Exception error) { first ??= error; }
                foreach (Page page in _pages.Values)
                    try { Release(page); } catch (Exception error) { first ??= error; }
                foreach (Page page in _retired)
                    try { Release(page); } catch (Exception error) { first ??= error; }
            }
            finally
            {
                _pages.Clear(); _retired.Clear(); _backings.Clear(); _observers.Clear(); _executions.Clear();
                NativeMemory.Free(_native); NativeMemory.Free(_missing);
                _native = null; _missing = null; _disposed = true;
            }
            if (first is not null) throw Errors.Wrap(first);
        }
    }
}
