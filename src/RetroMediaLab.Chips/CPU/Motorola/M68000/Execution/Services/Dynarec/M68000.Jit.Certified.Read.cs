using System.Buffers.Binary;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000JitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        internal bool TryReadCertifiedWord(uint address, out uint value)
        {
            EnsureOwner();
            value = 0;
            address &= N.GuestAddressMask;
            if ((address & 1) != 0 || _cpu._bus is not ICpu68000StableCodeBus stable)
                return false;
            RefreshWindows();
            if (!_running) ReleaseRetiredWindows();
            int bank = (int)(address >> N.BankShift);
            BorrowedWindow? window = _windows[(int)N.WindowKind.MappedRead * N.BankCount + bank];
            if (window is null ||
                !stable.TryGetCodeMemory(address, out var memory, out uint logicalBase) ||
                logicalBase != (uint)bank << N.BankShift || memory.Length < N.BankBytes ||
                !window.Memory.Equals(memory[..N.BankBytes]) ||
                !stable.IsCodeContentStable(address, memory, logicalBase)) return false;
            int offset = (int)(address - logicalBase);
            value = BinaryPrimitives.ReadUInt16LittleEndian(window.Memory.Span.Slice(offset, sizeof(ushort)));
            return true;
        }
    }
}
