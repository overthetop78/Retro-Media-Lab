using System.Buffers;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000NativeConstants;
namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    // One immutable decode table for every bus implementation.
    private static class InstructionDispatch
    {
        internal static readonly ReadOnlyMemory<byte> Groups =
            System.Runtime.InteropServices.MemoryMarshal.AsBytes(InstructionMap).ToArray();
        internal static readonly byte[] Clocks =
            M68000InstructionMetadata.UniformClocks(InstructionMap, InstructionClockCycles);
    }

    private sealed unsafe partial class PortableFrontend
    {
        private static readonly Dynarec.MemorySpaceSpec[] Layouts =
        [
            new(M68000NativeConstants.RegisterSpace, M68000NativeConstants.RegisterAddressBits, M68000NativeConstants.RegisterPageShift),
            new(M68000NativeConstants.DataReadSpace, M68000NativeConstants.GuestAddressBits, M68000NativeConstants.BankShift),
            new(M68000NativeConstants.DataWriteSpace, M68000NativeConstants.GuestAddressBits, M68000NativeConstants.BankShift),
            new(M68000NativeConstants.MappedReadSpace, M68000NativeConstants.GuestAddressBits, M68000NativeConstants.BankShift),
            new(M68000NativeConstants.DecodeSpace, M68000NativeConstants.DecodeAddressBits, M68000NativeConstants.DecodeAddressBits),
            new(M68000NativeConstants.CodeSpace, M68000NativeConstants.DispatchAddressBits, M68000NativeConstants.BankShift)
        ];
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

        private struct Bank
        {
            internal ReadOnlyMemory<byte> Read;
            internal Memory<byte> Write;
            internal ReadOnlyMemory<byte> Code;
        }

        private readonly Bank[] _banks = new Bank[M68000NativeConstants.BankCount];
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
            // A failed map can have published its page before notifying observers.
            // Reinstall every bank on retry, even if its identity appears unchanged.
            bool force = !_windowVersionKnown;
            bool dataChanged = force || dataVersion != _dataWindowVersion;
            bool codeChanged = force || codeVersion != _codeWindowVersion;
            _windowVersionKnown = false;
            _cpu.JitScratch(M68000NativeConstants.Temporary.WindowReady) = 0;
            var observed = _cpu._bus as ICpu68000ObservedCodeBus;
            var protectedBus = direct as ICpu68000ProtectedMemoryBus;
            for (int bank = 0; bank < _banks.Length; bank++)
            {
                ref Bank view = ref _banks[bank];
                uint address = (uint)bank << M68000NativeConstants.BankShift;
                if (dataChanged && direct is not null)
                {
                    direct.GetDirectMemory(bank, out var read, out var write);
                    int minimum = 0;
                    if (write.Length < M68000NativeConstants.BankBytes && protectedBus is not null)
                    {
                        protectedBus.GetProtectedWriteMemory(bank, out write, out minimum);
                        if ((uint)minimum > M68000NativeConstants.BankBytes)
                            throw new InvalidOperationException(M68000NativeConstants.MemoryError);
                    }
                    MapRead(_memory, M68000NativeConstants.DataReadSpace, address, ref view.Read, read, force);
                    write = write.Length >= M68000NativeConstants.BankBytes ? write[..M68000NativeConstants.BankBytes] : default;
                    if (protectedBus is not null)
                        _cpu._registers[M68000NativeConstants.StorageWords + bank] = write.IsEmpty ? 0u : (uint)minimum;
                    if (force || !view.Write.Equals(write))
                    {
                        if (write.IsEmpty) _memory.Unmap(M68000NativeConstants.DataWriteSpace, address);
                        else _memory.MapRam(M68000NativeConstants.DataWriteSpace, address, write);
                        view.Write = write;
                    }
                }
                if (codeChanged && versionedCode is not null)
                {
                    if (!versionedCode.TryGetCodeMemory(address, out var code, out uint logicalBase) ||
                        logicalBase != address || observed?.RequiresCodeFetchObservation(address) == true)
                        code = default;
                    MapRead(_memory, M68000NativeConstants.MappedReadSpace, address, ref view.Code, code, force);
                }
            }
            _dataWindowVersion = dataVersion;
            _codeWindowVersion = codeVersion;
            _windowVersionKnown = true;
            _cpu.JitScratch(M68000NativeConstants.Temporary.WindowReady) = 1;
        }

        private static void MapRead(Dynarec.GuestMemory context, ulong space, uint address,
            ref ReadOnlyMemory<byte> current, ReadOnlyMemory<byte> next, bool force)
        {
            next = next.Length >= M68000NativeConstants.BankBytes ? next[..M68000NativeConstants.BankBytes] : default;
            if (!force && current.Equals(next)) return;
            if (next.IsEmpty) context.Unmap(space, address);
            else context.MapRom(space, address, next);
            current = next;
        }
    }
}
