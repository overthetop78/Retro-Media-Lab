using System.Buffers;
using System.Buffers.Binary;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000JitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private static readonly J.MemoryLayout[] Layouts =
        [
            new(N.RegisterSpace, N.RegisterAddressBits, N.RegisterPageShift, true),
            new(N.DataReadSpace, N.GuestAddressBits, N.WindowPageShift, true),
            new(N.DataWriteSpace, N.GuestAddressBits, N.WindowPageShift, true),
            new(N.MappedReadSpace, N.GuestAddressBits, N.WindowPageShift, true)
        ];
        private sealed class BorrowedWindow : IDisposable
        {
            internal readonly ReadOnlyMemory<byte> Memory;
            private MemoryHandle _pin;
            internal BorrowedWindow(ReadOnlyMemory<byte> memory)
            {
                Memory = memory;
                _pin = memory.Pin();
            }
            internal nint Pointer => (nint)_pin.Pointer;
            public void Dispose() => _pin.Dispose();
        }
        private readonly BorrowedWindow?[] _windows = new BorrowedWindow?[N.WindowSlots];
        private readonly bool[] _installedWindows = new bool[N.WindowSlots];
        private readonly int[] _windowMinimum = new int[N.WindowSlots];
        private readonly List<BorrowedWindow> _retiredWindows = [];
        private bool _windowVersionKnown;
        private long _dataWindowVersion;
        private long _codeWindowVersion;

        public void AttachMemory(J.MemoryContext context)
        {
            if (_registerMemory is not null) throw new InvalidOperationException(N.StateError);
            _registerMemory = context; // Also permits cleanup after a partial attachment.
            MapRegisterWindow(context);
            RefreshWindows();
        }

        private void RefreshWindows()
        {
            if (_registerMemory is null) return;
            var direct = _cpu._bus as ICpu68000DirectMemoryBus;
            var versionedCode = _cpu._bus as ICpu68000VersionedCodeBus;
            long dataVersion = direct?.DirectMemoryVersion ?? 0;
            long codeVersion = versionedCode?.CodeMemoryVersion ?? 0;
            if (_windowVersionKnown && dataVersion == _dataWindowVersion && codeVersion == _codeWindowVersion) return;
            _windowVersionKnown = false;
            for (int bank = 0; bank < N.BankCount; bank++)
            {
                ReadOnlyMemory<byte> read = default;
                Memory<byte> write = default;
                int minimum = 0;
                direct?.GetDirectMemory(bank, out read, out write);
                if (write.Length < N.BankBytes && direct is ICpu68000ProtectedMemoryBus protectedBus)
                    protectedBus.GetProtectedWriteMemory(bank, out write, out minimum);
                if ((uint)minimum > N.BankBytes) throw new InvalidOperationException(N.MemoryError);
                UpdateWindow(N.WindowKind.DataRead, bank, read, 0);
                UpdateWindow(N.WindowKind.DataWrite, bank, write, minimum);

                ReadOnlyMemory<byte> mapped = default;
                uint address = (uint)bank << N.BankShift;
                if (versionedCode is not null &&
                    versionedCode.TryGetCodeMemory(address, out var code, out uint logicalBase) &&
                    logicalBase == address &&
                    !(_cpu._bus is ICpu68000ObservedCodeBus observed && observed.RequiresCodeFetchObservation(address)))
                    mapped = code;
                UpdateWindow(N.WindowKind.MappedRead, bank, mapped, 0);
            }
            _dataWindowVersion = dataVersion;
            _codeWindowVersion = codeVersion;
            _windowVersionKnown = true;
        }

        private static ulong WindowSpace(N.WindowKind kind) => kind switch
        {
            N.WindowKind.DataRead => N.DataReadSpace,
            N.WindowKind.DataWrite => N.DataWriteSpace,
            N.WindowKind.MappedRead => N.MappedReadSpace,
            _ => throw new InvalidOperationException(N.MemoryError)
        };

        private void UpdateWindow(N.WindowKind kind, int bank, ReadOnlyMemory<byte> memory, int minimum)
        {
            memory = memory.Length >= N.BankBytes ? memory[..N.BankBytes] : default;
            int slot = (int)kind * N.BankCount + bank;
            BorrowedWindow? old = _windows[slot];
            if (_installedWindows[slot] && _windowMinimum[slot] == minimum &&
                (old?.Memory ?? default).Equals(memory)) return;
            J.MemoryContext context = _registerMemory ?? throw new InvalidOperationException(N.StateError);
            ulong space = WindowSpace(kind);
            ulong start = (ulong)bank << N.BankShift;
            _installedWindows[slot] = false;
            for (int offset = 0; offset < N.BankBytes; offset += N.WindowPageBytes)
                context.Unmap(space, start + (uint)offset);

            if (old is not null && !old.Memory.Equals(memory))
            {
                _retiredWindows.Add(old);
                _windows[slot] = null;
            }
            BorrowedWindow? window = _windows[slot];
            if (!memory.IsEmpty && window is null)
            {
                window = new BorrowedWindow(memory);
                _windows[slot] = window; // Keep ownership even if a subsequent Map fails.
            }
            _windowMinimum[slot] = minimum;
            if (window is not null)
            {
                J.PageFlags flags = kind == N.WindowKind.DataWrite ? J.PageFlags.Write : J.PageFlags.Read;
                ulong physical = kind == N.WindowKind.MappedRead ? N.MappedPhysicalSpace : N.DataPhysicalSpace;
                for (int offset = 0; offset < N.BankBytes; offset += N.WindowPageBytes)
                {
                    // A protection boundary within a page retains the original bus.
                    if (kind == N.WindowKind.DataWrite && offset < minimum) continue;
                    context.Map(space, start + (uint)offset, new J.FastPage
                    {
                        Host = window.Pointer + offset,
                        Flags = flags,
                        ValidBytes = N.WindowPageBytes,
                        PhysicalSpace = physical,
                        PhysicalAddress = start + (uint)offset
                    });
                }
            }
            _installedWindows[slot] = true;
        }

        private void ReleaseRetiredWindows()
        {
            List<Exception>? errors = null;
            try
            {
                foreach (BorrowedWindow window in _retiredWindows)
                {
                    try { window.Dispose(); }
                    catch (Exception error) { (errors ??= []).Add(error); }
                }
            }
            finally { _retiredWindows.Clear(); }
            if (errors is not null) throw new AggregateException(N.MemoryError, errors);
        }

        private void ReleaseWindows()
        {
            List<Exception>? errors = null;
            try
            {
                for (int slot = 0; slot < _windows.Length; slot++)
                {
                    BorrowedWindow? window = _windows[slot];
                    _windows[slot] = null;
                    if (window is null) continue;
                    try { window.Dispose(); }
                    catch (Exception error) { (errors ??= []).Add(error); }
                }
            }
            finally
            {
                try { ReleaseRetiredWindows(); }
                catch (Exception error) { (errors ??= []).Add(error); }
                finally
                {
                    _windowVersionKnown = false;
                    Array.Clear(_installedWindows);
                }
            }
            if (errors is not null) throw new AggregateException(N.MemoryError, errors);
        }

        private static void CheckGuestAccess(J.Access access, ulong address, int length, bool write)
        {
            bool spaceValid = write ? access.Space == N.DataWriteSpace
                : access.Space is N.DataReadSpace or N.MappedReadSpace;
            if (!spaceValid || access.Bytes is not (sizeof(byte) or sizeof(ushort)) ||
                length != access.Bytes || address > N.GuestAddressMask ||
                (access.Bytes == sizeof(ushort) && (address & 1) != 0) ||
                (access.Space == N.MappedReadSpace && access.Bytes != sizeof(ushort)))
                throw new InvalidOperationException(N.MemoryError);
        }

        private J.CallbackEffect ReadGuestMemory(J.Access access, ulong address, Span<byte> bytes)
        {
            CheckGuestAccess(access, address, bytes.Length, write: false);
            _cpu.NativeBusAccessCount++;
            try
            {
                uint logical = checked((uint)address);
                uint value = access.Space == N.MappedReadSpace
                    ? _cpu.m68ki_read_pcrel_16(logical)
                    : access.Bytes == sizeof(byte) ? _cpu.m68ki_read_8(logical ^ 1)
                    : _cpu.m68ki_read_16(logical);
                if (access.Bytes == sizeof(byte)) bytes[0] = unchecked((byte)value);
                else BinaryPrimitives.WriteUInt16LittleEndian(bytes, unchecked((ushort)value));
                return new(J.CallbackResult.Completed, 0, 0, true);
            }
            finally
            {
                try { RefreshWindows(); }
                finally { _cpu.GetJitKey(); }
            }
        }

        private J.CallbackEffect WriteGuestMemory(J.Access access, ulong address, ReadOnlySpan<byte> bytes)
        {
            CheckGuestAccess(access, address, bytes.Length, write: true);
            _cpu.NativeBusAccessCount++;
            try
            {
                uint logical = checked((uint)address);
                if (access.Bytes == sizeof(byte)) _cpu.m68ki_write_8(logical ^ 1, bytes[0]);
                else _cpu.m68ki_write_16(logical, BinaryPrimitives.ReadUInt16LittleEndian(bytes));
                return new(J.CallbackResult.Completed, 0, 0, true);
            }
            finally
            {
                try { RefreshWindows(); }
                finally { _cpu.GetJitKey(); }
            }
        }
    }
}
