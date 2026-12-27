using System;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal sealed partial class GuestMemory
    {
        internal GuestMemoryLayout Layout => _layout;
        internal nint Address { get { EnsureOwner(); return (nint)_native; } }
        internal ulong Generation => _version;

        internal GuestMemory(ExecutionStorage execution, ReadOnlySpan<MemorySpaceSpec> specs)
        {
            ArgumentNullException.ThrowIfNull(execution);
            _ = execution.IsExecuting;
            _execution = execution;
            _ = _pages.Values; _ = _backings.Values;
            _layout = new GuestMemoryLayout(specs);
            _tables = new NativeAddressTable?[specs.Length];
            try
            {
                if (specs.IsEmpty) throw Errors.Create(ErrorCode.Layout);
                _native = (NativeMemorySpace*)NativeMemory.AllocZeroed(
                    checked((nuint)specs.Length * (nuint)sizeof(NativeMemorySpace)));
                _missing = (NativePage*)NativeMemory.AllocZeroed((nuint)sizeof(NativePage));
                if (_native == null || _missing == null) throw new OutOfMemoryException();
                for (int i = 0; i < specs.Length; i++)
                {
                    specs[i].Validate();
                    var table = new NativeAddressTable(execution,
                        new(specs[i].AddressBits, specs[i].PageShift), (nint)_missing);
                    _tables[i] = table;
                    _native[i] = new() { Root = table.Address };
                }
            }
            catch (Exception error)
            {
                try { ReleaseResources(false); }
                catch (Exception cleanup) { throw Errors.Wrap(new AggregateException(error, cleanup)); }
                finally { GC.SuppressFinalize(this); }
                throw;
            }
        }

        internal int SpaceIndex(ulong id)
        {
            EnsureOwner();
            return _layout.SpaceIndex(id);
        }
        internal MemorySpaceSpec Space(int index)
        {
            EnsureOwner();
            if ((uint)index >= (uint)_layout.Count) throw Errors.Create(ErrorCode.Layout);
            return _layout.Space(index);
        }

        private ulong NextVersion() => _version = checked(_version + 1);
        private static bool Overlap(nint a, int aBytes, nint b, int bBytes)
            => (nuint)a < checked((nuint)b + (nuint)bBytes) &&
                (nuint)b < checked((nuint)a + (nuint)aBytes);
        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (Environment.CurrentManagedThreadId != _thread) throw Errors.Create(ErrorCode.Session);
        }
    }
}
