using System.Buffers;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed unsafe partial class PortableFrontend
    {
        private static readonly Dynarec.MemorySpaceSpec[] Layouts =
        [
            new(C68kConstants.DataRegisterSpace, C68kConstants.RegisterPageShift, C68kConstants.RegisterPageShift),
            new(C68kConstants.AddressRegisterSpace, C68kConstants.RegisterPageShift, C68kConstants.RegisterPageShift),
            new(C68kConstants.FetchSpace, C68kConstants.FetchAddressBits, C68kConstants.FetchPageShift),
            new(C68kConstants.CodeSpace, C68kConstants.DispatchAddressBits, C68kConstants.FetchPageShift),
            new(C68kConstants.ReadDataSpace, C68kConstants.FetchAddressBits, C68kConstants.FetchPageShift)
        ];
        private byte[]? _fetchBuffer;
        private bool _fetchInstalled;
        private int _fetchPages;

        private void ObserveFetchBuffer()
        {
            if (!_fetchInstalled || !ReferenceEquals(_cpu._basePc.Buffer, _fetchBuffer))
                _cpu._jitFetchReady = 0;
        }
        private void RefreshFetchMemory()
        {
            if (_executingNative) throw new InvalidOperationException(C68kConstants.StateError);
            Dynarec.GuestMemory context = _memory ?? throw new InvalidOperationException(C68kConstants.StateError);
            byte[]? buffer = _cpu._basePc.Buffer;
            if (!_fetchInstalled || !ReferenceEquals(buffer, _fetchBuffer))
            {
                _fetchInstalled = false;
                _cpu._jitFetchReady = 0;
                while (_fetchPages != 0)
                {
                    int page = _fetchPages - 1;
                    context.Unmap(C68kConstants.FetchSpace, (ulong)(uint)page << C68kConstants.FetchPageShift);
                    _fetchPages = page;
                }
                _fetchBuffer = buffer;
                if (buffer is not null && buffer.Length != 0)
                {
                    int pages = checked((int)(((long)buffer.Length + C68kConstants.FetchPageBytes - 1) >> C68kConstants.FetchPageShift));
                    for (int page = 0; page < pages; page++)
                    {
                        int offset = checked(page * C68kConstants.FetchPageBytes);
                        // Own a partially installed page before MapRom can fail.
                        _fetchPages = page + 1;
                        context.MapRom(C68kConstants.FetchSpace, (ulong)(uint)offset,
                            buffer.AsMemory(offset, Math.Min(C68kConstants.FetchPageBytes, buffer.Length - offset)));
                    }
                }
                _fetchInstalled = true;
            }
            _cpu._jitFetchReady = buffer is { Length: > 0 } ? 1u : 0u;
        }
        private static int RegisterIndex(ulong address)
        {
            if (address >= C68kConstants.RegisterBytes || (address & (sizeof(uint) - 1)) != 0)
                throw new InvalidOperationException(C68kConstants.StateError);
            return checked((int)(address / sizeof(uint)));
        }
        private void AfterService(Dynarec.NativeContext* context)
        {
            try { ObserveFetchBuffer(); ObserveReadWindow(); }
            finally { context->Location = _cpu.GetJitKey(); }
        }

        // Register arrays remain owned by the CPU. This view owns only its pin.
        private sealed class RegisterMemory : MemoryManager<byte>
        {
            private GCHandle _pin;
            private nint _address;
            internal RegisterMemory(uint[] registers)
            {
                if (registers.Length != C68kConstants.RegisterCount)
                    throw new InvalidOperationException(C68kConstants.StateError);
                _pin = GCHandle.Alloc(registers, GCHandleType.Pinned);
                _address = _pin.AddrOfPinnedObject();
            }
            public override Span<byte> GetSpan()
            {
                ObjectDisposedException.ThrowIf(_address == 0, this);
                return new((void*)_address, C68kConstants.RegisterBytes);
            }
            public override MemoryHandle Pin(int elementIndex = 0)
            {
                ObjectDisposedException.ThrowIf(_address == 0, this);
                if ((uint)elementIndex > C68kConstants.RegisterBytes)
                    throw new ArgumentOutOfRangeException(nameof(elementIndex));
                return new((byte*)_address + elementIndex);
            }
            public override void Unpin() { }
            protected override void Dispose(bool disposing)
            {
                if (_address == 0) return;
                _address = 0;
                _pin.Free();
            }
        }
    }
}
