using System;
using System.Buffers;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal sealed partial class GuestMemory
    {
        private sealed class Backing : IDisposable
        {
            private readonly ReadOnlyMemory<byte> _memory;
            private MemoryHandle _pin;
            internal NativeBacking* Native;
            internal int References;
            internal Backing(ReadOnlyMemory<byte> memory, MemoryHandle pin, ulong version)
            {
                _memory = memory;
                Native = (NativeBacking*)NativeMemory.AllocZeroed((nuint)sizeof(NativeBacking));
                if (Native == null) throw new OutOfMemoryException();
                Native->Host = (nint)pin.Pointer;
                Native->Length = memory.Length;
                Native->ContentVersion = version;
                _pin = pin;
            }
            public void Dispose()
            {
                if (Native == null) return;
                NativeBacking* native = Native;
                Native = null;
                try { _pin.Dispose(); }
                finally
                {
                    NativeMemory.Free(native);
                    GC.KeepAlive(_memory);
                }
            }
        }
    }
}
