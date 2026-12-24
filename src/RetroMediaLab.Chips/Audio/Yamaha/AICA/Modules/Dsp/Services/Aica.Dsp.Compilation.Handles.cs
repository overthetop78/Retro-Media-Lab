using System.Buffers;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

internal sealed unsafe partial class AicaDsp
{
    private sealed partial class PortableFrontend
    {
        private sealed class BorrowedState : SafeHandle
        {
            internal BorrowedState(nint address) : base(0, true) => SetHandle(address);
            public override bool IsInvalid => handle == 0;
            protected override bool ReleaseHandle() { handle = 0; return true; }
        }
        private sealed class ServiceOwner : SafeHandle
        {
            internal ServiceOwner(PortableFrontend owner) : base(0, true)
                => SetHandle(GCHandle.ToIntPtr(GCHandle.Alloc(owner, GCHandleType.Weak)));
            public override bool IsInvalid => handle == 0;
            protected override bool ReleaseHandle()
            {
                GCHandle.FromIntPtr(handle).Free(); handle = 0; return true;
            }
        }
        // The original owners retain the buffers. These views never free borrowed storage.
        private sealed class BorrowedMemory : MemoryManager<byte>
        {
            internal nint Address { get; private set; }
            internal int Length { get; }
            internal BorrowedMemory(nint address, int length)
            {
                if (address == 0 || length <= 0) throw new InvalidOperationException();
                Address = address; Length = length;
            }
            public override Span<byte> GetSpan()
            {
                ObjectDisposedException.ThrowIf(Address == 0, this);
                return new((void*)Address, Length);
            }
            public override MemoryHandle Pin(int elementIndex = 0)
            {
                ObjectDisposedException.ThrowIf(Address == 0, this);
                if ((uint)elementIndex > (uint)Length) throw new ArgumentOutOfRangeException(nameof(elementIndex));
                return new((byte*)Address + elementIndex);
            }
            public override void Unpin() { }
            protected override void Dispose(bool disposing) => Address = 0;
        }
    }
}
