using System.Buffers;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000NativeConstants;
namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private static readonly Dynarec.MemorySpaceSpec[] Layouts =
        [
            new(M68000NativeConstants.RegisterSpace, M68000NativeConstants.RegisterAddressBits, M68000NativeConstants.RegisterPageShift),
            new(M68000NativeConstants.DataReadSpace, M68000NativeConstants.GuestAddressBits, M68000NativeConstants.WindowPageShift),
            new(M68000NativeConstants.DataWriteSpace, M68000NativeConstants.GuestAddressBits, M68000NativeConstants.WindowPageShift),
            new(M68000NativeConstants.MappedReadSpace, M68000NativeConstants.GuestAddressBits, M68000NativeConstants.WindowPageShift),
            new(M68000NativeConstants.CodeSpace, M68000NativeConstants.DispatchAddressBits, M68000NativeConstants.WindowPageShift)
        ];
        private sealed class BorrowedWindow : IDisposable
        {
            internal readonly ReadOnlyMemory<byte> Memory;
            internal readonly WindowMemory Storage;
            private MemoryHandle _pin;
            internal BorrowedWindow(ReadOnlyMemory<byte> memory)
            {
                Memory = memory;
                _pin = memory.Pin();
                try { Storage = new((nint)_pin.Pointer, memory.Length); }
                catch { _pin.Dispose(); throw; }
            }
            public void Dispose()
            {
                try { _pin.Dispose(); }
                finally { ((IDisposable)Storage).Dispose(); }
            }
        }
        private sealed class WindowMemory(nint address, int length) : MemoryManager<byte>
        {
            private nint _address = address != 0 ? address
                : throw new InvalidOperationException(M68000NativeConstants.MemoryError);
            public override Span<byte> GetSpan()
            {
                ObjectDisposedException.ThrowIf(_address == 0, this);
                return new((void*)_address, length);
            }
            public override MemoryHandle Pin(int elementIndex = 0)
            {
                ObjectDisposedException.ThrowIf(_address == 0, this);
                if ((uint)elementIndex > (uint)length) throw new ArgumentOutOfRangeException(nameof(elementIndex));
                return new((byte*)_address + elementIndex);
            }
            public override void Unpin() { }
            protected override void Dispose(bool disposing) => _address = 0;
        }
        private readonly BorrowedWindow?[] _windows = new BorrowedWindow?[M68000NativeConstants.WindowSlots];
        private readonly bool[] _installedWindows = new bool[M68000NativeConstants.WindowSlots];
        private readonly int[] _windowMinimum = new int[M68000NativeConstants.WindowSlots];
        private readonly List<BorrowedWindow> _retiredWindows = [];
        private bool _windowVersionKnown;
        private long _dataWindowVersion;
        private long _codeWindowVersion;

        private void ObserveWindows()
        {
            var direct = _cpu._bus as ICpu68000DirectMemoryBus;
            var code = _cpu._bus as ICpu68000VersionedCodeBus;
            if (!_windowVersionKnown || (direct?.DirectMemoryVersion ?? 0) != _dataWindowVersion ||
                (code?.CodeMemoryVersion ?? 0) != _codeWindowVersion)
                _cpu.JitScratch(M68000NativeConstants.Temporary.WindowReady) = 0;
        }

        private void RefreshWindows()
        {
            if (_executingNative) throw new InvalidOperationException(M68000NativeConstants.StateError);
            if (_memory is null) return;
            var direct = _cpu._bus as ICpu68000DirectMemoryBus;
            var versionedCode = _cpu._bus as ICpu68000VersionedCodeBus;
            long dataVersion = direct?.DirectMemoryVersion ?? 0;
            long codeVersion = versionedCode?.CodeMemoryVersion ?? 0;
            if (_windowVersionKnown && dataVersion == _dataWindowVersion && codeVersion == _codeWindowVersion)
            {
                _cpu.JitScratch(M68000NativeConstants.Temporary.WindowReady) = 1;
                return;
            }
            _windowVersionKnown = false;
            _cpu.JitScratch(M68000NativeConstants.Temporary.WindowReady) = 0;
            for (int bank = 0; bank < M68000NativeConstants.BankCount; bank++)
            {
                ReadOnlyMemory<byte> read = default;
                Memory<byte> write = default;
                int minimum = 0;
                direct?.GetDirectMemory(bank, out read, out write);
                if (write.Length < M68000NativeConstants.BankBytes && direct is ICpu68000ProtectedMemoryBus protectedBus)
                    protectedBus.GetProtectedWriteMemory(bank, out write, out minimum);
                if ((uint)minimum > M68000NativeConstants.BankBytes) throw new InvalidOperationException(M68000NativeConstants.MemoryError);
                UpdateWindow(M68000NativeConstants.WindowKind.DataRead, bank, read, 0);
                UpdateWindow(M68000NativeConstants.WindowKind.DataWrite, bank, write, minimum);

                ReadOnlyMemory<byte> mapped = default;
                uint address = (uint)bank << M68000NativeConstants.BankShift;
                if (versionedCode is not null &&
                    versionedCode.TryGetCodeMemory(address, out var code, out uint logicalBase) &&
                    logicalBase == address &&
                    !(_cpu._bus is ICpu68000ObservedCodeBus observed && observed.RequiresCodeFetchObservation(address)))
                    mapped = code;
                UpdateWindow(M68000NativeConstants.WindowKind.MappedRead, bank, mapped, 0);
            }
            _dataWindowVersion = dataVersion;
            _codeWindowVersion = codeVersion;
            _windowVersionKnown = true;
            _cpu.JitScratch(M68000NativeConstants.Temporary.WindowReady) = 1;
        }

        private static ulong WindowSpace(M68000NativeConstants.WindowKind kind) => kind switch
        {
            M68000NativeConstants.WindowKind.DataRead => M68000NativeConstants.DataReadSpace,
            M68000NativeConstants.WindowKind.DataWrite => M68000NativeConstants.DataWriteSpace,
            M68000NativeConstants.WindowKind.MappedRead => M68000NativeConstants.MappedReadSpace,
            _ => throw new InvalidOperationException(M68000NativeConstants.MemoryError)
        };

        private void UpdateWindow(M68000NativeConstants.WindowKind kind, int bank, ReadOnlyMemory<byte> memory, int minimum)
        {
            memory = memory.Length >= M68000NativeConstants.BankBytes ? memory[..M68000NativeConstants.BankBytes] : default;
            int slot = (int)kind * M68000NativeConstants.BankCount + bank;
            BorrowedWindow? old = _windows[slot];
            if (_installedWindows[slot] && _windowMinimum[slot] == minimum &&
                (old?.Memory ?? default).Equals(memory)) return;
            Dynarec.GuestMemory context = _memory ?? throw new InvalidOperationException(M68000NativeConstants.StateError);
            ulong space = WindowSpace(kind);
            ulong start = (ulong)bank << M68000NativeConstants.BankShift;
            _installedWindows[slot] = false;
            for (int offset = 0; offset < M68000NativeConstants.BankBytes; offset += M68000NativeConstants.WindowPageBytes)
                context.Unmap(space, start + (uint)offset);
            if (old is not null && !old.Memory.Equals(memory))
            {
                _retiredWindows.Add(old);
                _windows[slot] = null;
            }
            BorrowedWindow? window = _windows[slot];
            if (!memory.IsEmpty && window is null)
            {
                window = new(memory);
                _windows[slot] = window;
            }
            _windowMinimum[slot] = minimum;
            if (window is not null)
                for (int offset = 0; offset < M68000NativeConstants.BankBytes; offset += M68000NativeConstants.WindowPageBytes)
                {
                    if (kind == M68000NativeConstants.WindowKind.DataWrite && offset < minimum) continue;
                    Memory<byte> page = window.Storage.Memory.Slice(offset, M68000NativeConstants.WindowPageBytes);
                    if (kind == M68000NativeConstants.WindowKind.DataWrite) context.MapRam(space, start + (uint)offset, page);
                    else context.MapRom(space, start + (uint)offset, page);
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
            if (errors is not null) throw new AggregateException(M68000NativeConstants.MemoryError, errors);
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
            if (errors is not null) throw new AggregateException(M68000NativeConstants.MemoryError, errors);
        }

    }
}
