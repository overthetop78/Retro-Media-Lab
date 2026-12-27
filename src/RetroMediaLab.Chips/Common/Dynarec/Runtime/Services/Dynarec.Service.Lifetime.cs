using System;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class ServiceSet
    {
        ~ServiceSet() { try { Dispose(); } catch { } }
        public void Dispose()
        {
            lock (_gate)
            {
                if (_ownerReleased) return;
                _ownerReleased = true;
            }
            try { Release(); }
            finally { GC.SuppressFinalize(this); }
        }

        private void Release()
        {
            lock (_gate)
            {
                if (--_references != 0) return;
            }
            Exception? first = null;
            foreach (SafeHandle lifetime in _lifetimes)
                try { lifetime.DangerousRelease(); }
                catch (Exception error) { first ??= error; }
            _lifetimes.Clear();
            if (first is not null) throw Errors.Wrap(first);
        }
    }
}
