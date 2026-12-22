using System.Buffers;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private sealed partial class PortableFrontend
    {
        private sealed class BorrowedCode(nint address, int length) : MemoryManager<byte>
        {
            private nint _address = address;
            public override Span<byte> GetSpan()
            {
                ObjectDisposedException.ThrowIf(_address == 0, this);
                return new((void*)_address, length);
            }
            public override MemoryHandle Pin(int elementIndex = 0)
            {
                if ((uint)elementIndex > (uint)length) throw new ArgumentOutOfRangeException(nameof(elementIndex));
                _ = GetSpan();
                return new((byte*)_address + elementIndex);
            }
            public override void Unpin() { }
            protected override void Dispose(bool disposing) => _address = 0;
        }
    }
}
