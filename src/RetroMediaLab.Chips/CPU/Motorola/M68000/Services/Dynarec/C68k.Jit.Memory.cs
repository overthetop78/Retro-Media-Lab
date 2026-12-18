using System.Buffers;
using System.Buffers.Binary;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed unsafe partial class PortableFrontend
    {
        private static readonly J.MemoryLayout[] Layouts =
        [
            new(N.DataRegisterSpace, N.RegisterPageShift, N.RegisterPageShift, true),
            new(N.AddressRegisterSpace, N.RegisterPageShift, N.RegisterPageShift, true),
            new(N.FetchSpace, N.FetchAddressBits, N.FetchPageShift, false)
        ];
        private J.MemoryContext? _memory;
        private byte[]? _fetchBuffer;
        private MemoryHandle _fetchPin;
        private bool _fetchPinned;
        private bool _fetchInstalled;
        private int _fetchPages;
        private readonly List<MemoryHandle> _retiredFetchPins = [];

        public void AttachMemory(J.MemoryContext context)
        {
            if (_memory is not null) throw new InvalidOperationException(N.StateError);
            _memory = context;
            context.Map(N.DataRegisterSpace, 0, RegisterPage(_cpu.JitDataPointer, N.DataRegisterSpace));
            context.Map(N.AddressRegisterSpace, 0, RegisterPage(_cpu.JitAddressPointer, N.AddressRegisterSpace));
            RefreshFetchMemory();
        }
        private static J.FastPage RegisterPage(nint pointer, ulong space)
            => new()
            {
                Host = pointer, Flags = J.PageFlags.Read | J.PageFlags.Write,
                ValidBytes = N.RegisterBytes, PhysicalSpace = space, PhysicalAddress = 0
            };
        public void DetachMemory(J.MemoryContext context)
        {
            if (ReferenceEquals(_memory, context)) _memory = null;
        }

        private void RefreshFetchMemory()
        {
            if (_memory is not { } context) return;
            byte[]? buffer = _cpu._basePc.Buffer;
            if (_fetchInstalled && ReferenceEquals(buffer, _fetchBuffer)) return;
            _fetchInstalled = false;
            for (int page = 0; page < _fetchPages; page++)
                context.Unmap(N.FetchSpace, (ulong)page << N.FetchPageShift);
            _fetchPages = 0;
            if (!ReferenceEquals(buffer, _fetchBuffer))
            {
                if (_fetchPinned)
                {
                    _retiredFetchPins.Add(_fetchPin);
                    _fetchPin = default;
                    _fetchPinned = false;
                }
                _fetchBuffer = buffer;
            }
            if (buffer is not null && buffer.Length != 0)
            {
                if (!_fetchPinned)
                {
                    _fetchPin = buffer.AsMemory().Pin();
                    _fetchPinned = true;
                }
                _fetchPages = checked((int)(((long)buffer.Length + N.FetchPageBytes - 1) >> N.FetchPageShift));
                for (int page = 0; page < _fetchPages; page++)
                {
                    int offset = checked((int)((long)page << N.FetchPageShift));
                    context.Map(N.FetchSpace, (ulong)page << N.FetchPageShift, new J.FastPage
                    {
                        Host = (nint)_fetchPin.Pointer + offset,
                        Flags = J.PageFlags.Read,
                        ValidBytes = checked((uint)Math.Min(N.FetchPageBytes, buffer.Length - offset)),
                        PhysicalSpace = N.FetchSpace,
                        PhysicalAddress = (ulong)page << N.FetchPageShift
                    });
                }
            }
            _fetchInstalled = true;
        }

        private static int RegisterIndex(J.Access access, ulong address, int length)
        {
            if (access.Space is not (N.DataRegisterSpace or N.AddressRegisterSpace) ||
                access.Bytes != sizeof(uint) || length != sizeof(uint) ||
                address >= N.RegisterBytes || (address & (sizeof(uint) - 1)) != 0)
                throw new InvalidOperationException(N.StateError);
            return checked((int)(address / sizeof(uint)));
        }
        public J.CallbackEffect ReadMemorySlow(J.Access access, ulong address, Span<byte> bytes)
        {
            if (access.Space == N.FetchSpace)
            {
                if (access.Bytes != sizeof(ushort) || bytes.Length != sizeof(ushort) || address > uint.MaxValue)
                    throw new InvalidOperationException(N.StateError);
                try
                {
                    BinaryPrimitives.WriteUInt16LittleEndian(bytes, _cpu.FetchWord((uint)address));
                }
                finally
                {
                    try { RefreshFetchMemory(); }
                    finally { _cpu.GetJitKey(); }
                }
            }
            else
            {
                int index = RegisterIndex(access, address, bytes.Length);
                uint value = access.Space == N.DataRegisterSpace ? _cpu._data[index] : _cpu._address[index];
                BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
            }
            return new(J.CallbackResult.Completed, 0, 0, true);
        }
        public J.CallbackEffect WriteMemorySlow(J.Access access, ulong address, ReadOnlySpan<byte> bytes)
        {
            int index = RegisterIndex(access, address, bytes.Length);
            uint value = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
            if (access.Space == N.DataRegisterSpace) _cpu._data[index] = value;
            else _cpu._address[index] = value;
            return new(J.CallbackResult.Completed, 0, 0, true);
        }

        private void ReleaseRetiredFetchPins()
        {
            List<Exception>? errors = null;
            try
            {
                foreach (MemoryHandle pin in _retiredFetchPins)
                {
                    try { pin.Dispose(); }
                    catch (Exception error) { (errors ??= []).Add(error); }
                }
            }
            finally { _retiredFetchPins.Clear(); }
            if (errors is not null) throw new AggregateException(N.StateError, errors);
        }
        private void ReleaseMemory()
        {
            try
            {
                if (_fetchPinned)
                {
                    _fetchPinned = false;
                    _fetchPin.Dispose();
                }
            }
            finally
            {
                _fetchPin = default;
                _fetchBuffer = null;
                _fetchPages = 0;
                _fetchInstalled = false;
                ReleaseRetiredFetchPins();
            }
        }
    }
}
