using System.Buffers;
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private bool _portableAtomicInstructions;

    private bool CanDeferReadCycles => CanDeferReadCyclesFor(_nmosOpcodeHeld, _nmosResetHeld, _nmosHeldSync);

    private bool CanDeferReadCyclesFor(bool opcodeHeld, bool resetHeld, bool heldSync)
        => !cmos && bus.SupportsDeferredReadCycles
        && _cyclePins is null && !HasClockReceiver && !_externalClockDriven
        && !_samplesReady && !_samplesReset && !_samplesOverflow && !_samplesDataEnable && !_publishesSync
        && !opcodeHeld && !resetHeld && !heldSync
        && !_irqPending && !_nmiAccepted;

    private sealed unsafe partial class PortableFrontend
    {
        private readonly List<MemoryHandle> _directReadPins = [];
        private readonly List<BorrowedMemory> _directReadViews = [];
        private readonly HashSet<ushort> _preciseReadAddresses = [];
        private bool _directReadUnavailable;

        private sealed class BorrowedMemory(nint address, int length) : MemoryManager<byte>
        {
            private nint _address = address;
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

        private void AttachDirectReads(Dynarec.GuestMemory context)
        {
            if (!_cpu.bus.SupportsDeferredReadCycles) return;
            try
            {
                for (int address = 0; address <= ushort.MaxValue; address += Cpu6502CompilationConstants.DirectPageBytes)
                {
                    if (!_cpu.bus.TryGetDirectReadPage((ushort)address, out var bytes, out ushort physical))
                        continue;
                    if (bytes.Length != Cpu6502CompilationConstants.DirectPageBytes)
                        throw new InvalidOperationException(Cpu6502CompilationConstants.MemoryError);
                    MemoryHandle pin = bytes.Pin();
                    try { _directReadPins.Add(pin); }
                    catch { pin.Dispose(); throw; }
                    var view = new BorrowedMemory((nint)pin.Pointer, bytes.Length);
                    _directReadViews.Add(view);
                    context.MapRom(Cpu6502CompilationConstants.DirectReadSpace, checked((ulong)address), view.Memory);
                }
            }
            catch
            {
                ReleaseDirectReads();
                throw;
            }
        }

        private void ReleaseDirectReads()
        {
            try
            {
                foreach (var view in _directReadViews) ((IDisposable)view).Dispose();
            }
            finally
            {
                _directReadViews.Clear();
                foreach (var pin in _directReadPins) pin.Dispose();
                _directReadPins.Clear();
            }
        }

        private uint CommitReadCycles(uint encodedCycles, uint interruptFlags)
        {
            uint baseCycles = encodedCycles & Cpu6502CompilationConstants.ByteMask;
            uint extraCycles = encodedCycles >> Cpu6502CompilationConstants.ReadExtraCyclesShift;
            uint cycles = baseCycles + extraCycles;
            bool branch = (interruptFlags & Cpu6502CompilationConstants.BranchTimingFlag) != 0;
            if (baseCycles is < Cpu6502CompilationConstants.ImmediateReadCycles or > Cpu6502CompilationConstants.IndexedIndirectReadCycles
                || extraCycles > 1 || branch && (cycles is < 2 or > 4))
                throw new InvalidOperationException(Cpu6502CompilationConstants.ClockError);
            bool branchIrq = false, branchNmi = false;
            for (uint cycle = 0; cycle < cycles; cycle++)
            {
                _cpu.SetNmosSync(cycle == 0);
                _cpu.Tick();
                _cpu.bus.CompleteDirectReadCycle();
                if (branch && (cycle == 1 || cycles == 4 && cycle == 3))
                {
                    branchIrq |= _cpu._irqPrevious && (interruptFlags & InterruptDisable) == 0;
                    branchNmi |= _cpu._nmiPrevious;
                }
            }
            _cpu._branchIrqSample = _cpu._branchNmiSample = null;
            _cpu._nmosHardwareInterrupt = false;
            _cpu._nmosOpcodeHeld = _cpu._nmosHeldSync = false;
            _cpu._irqPending = branch ? branchIrq : _cpu._irqPrevious && (interruptFlags & InterruptDisable) == 0;
            _cpu._nmiAccepted = branch ? branchNmi : _cpu._nmiPrevious;
            _cpu._clockPhaseAdvanced = true;
            return DirectInstructionStatus();
        }

        private void PublishDirectWrite()
        {
            // The input registers are already visible to the bus. On a normal NMOS write
            // only RMW flags/data, stack, call target and phase can change. A write cannot
            // change decimal mode or the instruction variant while the block continues.
            uint[] words = _cpu.PortableWords;
            words[(int)Cpu6502CompilationConstants.Word.Phase] = (uint)Phase.Opcode;
            words[(int)Cpu6502CompilationConstants.Word.P] = _cpu._p;
            words[(int)Cpu6502CompilationConstants.Word.Data] = _cpu._nmosData;
            words[(int)Cpu6502CompilationConstants.Word.S] = _cpu._s;
            words[(int)Cpu6502CompilationConstants.Word.Base] = _cpu._nmosBase;
            words[(int)Cpu6502CompilationConstants.Word.Pc] = _cpu._pc;
        }

        private uint DirectInstructionStatus()
        {
            uint result = 0;
            if (_canContinue?.Invoke() != true) result |= Cpu6502CompilationConstants.ReadBudgetReached;
            if (_cpu._irqPending || _cpu._nmiAccepted) result |= Cpu6502CompilationConstants.ReadInterruptPending;
            else if (!_cpu.CanDeferReadCycles) result |= Cpu6502CompilationConstants.ReadCapabilityChanged;
#if RML_DYNAREC_DIAGNOSTICS
            _diagnosticNativeInstructions++;
#endif
            return result;
        }
    }
}
