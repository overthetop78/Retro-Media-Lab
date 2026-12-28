using System.Buffers.Binary;
using M68000NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000NativeConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        internal bool TryReadCertifiedWord(uint address, out uint value)
        {
            EnsureOwner();
            value = 0;
            address &= M68000NativeConstants.GuestAddressMask;
            if ((address & 1) != 0 || _cpu._bus is not ICpu68000StableCodeBus stable)
                return false;
            if (_executingNative)
            {
                ObserveWindows();
                if (_cpu.JitScratch(M68000NativeConstants.Temporary.WindowReady) == 0) return false;
            }
            else RefreshWindows();
            int bank = (int)(address >> M68000NativeConstants.BankShift);
            var window = _banks[bank].Code;
            if (window.IsEmpty ||
                !stable.TryGetCodeMemory(address, out var memory, out uint logicalBase) ||
                logicalBase != (uint)bank << M68000NativeConstants.BankShift || memory.Length < M68000NativeConstants.BankBytes ||
                !window.Equals(memory[..M68000NativeConstants.BankBytes]) ||
                !stable.IsCodeContentStable(address, memory, logicalBase)) return false;
            int offset = (int)(address - logicalBase);
            value = BinaryPrimitives.ReadUInt16LittleEndian(window.Span.Slice(offset, sizeof(ushort)));
            return true;
        }
    }
}
