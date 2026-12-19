using System.Buffers;
using N = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private bool _portableAtomicInstructions;

    private bool CanDeferReadCycles => !cmos && bus.SupportsDeferredReadCycles
        && _cyclePins is null && !HasClockReceiver && !_externalClockDriven
        && !_samplesReady && !_samplesReset && !_samplesOverflow && !_samplesDataEnable && !_publishesSync
        && !_nmosOpcodeHeld && !_nmosResetHeld && !_nmosHeldSync
        && !_irqPending && !_nmiAccepted;

    private sealed unsafe partial class PortableFrontend
    {
        private readonly List<MemoryHandle> _directReadPins = [];
        private readonly HashSet<ushort> _preciseReadAddresses = [];
        private bool _directReadUnavailable;

        private void AttachDirectReads(J.MemoryContext context)
        {
            if (!_cpu.bus.SupportsDeferredReadCycles) return;
            try
            {
                for (int address = 0; address <= ushort.MaxValue; address += N.DirectPageBytes)
                {
                    if (!_cpu.bus.TryGetDirectReadPage((ushort)address, out var bytes, out ushort physical))
                        continue;
                    if (bytes.Length != N.DirectPageBytes)
                        throw new InvalidOperationException(N.MemoryError);
                    MemoryHandle pin = bytes.Pin();
                    try { _directReadPins.Add(pin); }
                    catch { pin.Dispose(); throw; }
                    context.Map(N.DirectReadSpace, checked((ulong)address), new J.FastPage
                    {
                        Host = (nint)pin.Pointer,
                        Flags = J.PageFlags.Read,
                        ValidBytes = N.DirectPageBytes,
                        PhysicalSpace = N.DirectReadSpace,
                        PhysicalAddress = physical
                    });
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
            foreach (var pin in _directReadPins) pin.Dispose();
            _directReadPins.Clear();
        }

        private J.CallbackEffect CommitReadCycles(ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            RequireArguments(arguments, 2);
            uint baseCycles = checked((uint)arguments[0].Low) & N.ByteMask;
            uint extraCycles = checked((uint)arguments[0].Low) >> N.ReadExtraCyclesShift;
            uint cycles = baseCycles + extraCycles;
            if (baseCycles is < N.ImmediateReadCycles or > N.IndexedIndirectReadCycles || extraCycles > 1)
                throw new InvalidOperationException(N.ClockError);
            for (uint cycle = 0; cycle < cycles; cycle++)
            {
                _cpu.SetNmosSync(cycle == 0);
                _cpu.Tick();
                // The bus trailing edge follows CPU interrupt sampling, as in ReadNmosCycle.
                _cpu.bus.CompleteDirectReadCycle();
            }
            _cpu._branchIrqSample = _cpu._branchNmiSample = null;
            _cpu._nmosHardwareInterrupt = false;
            _cpu._nmosOpcodeHeld = _cpu._nmosHeldSync = false;
            _cpu._irqPending = _cpu._irqPrevious && (arguments[1].Low & InterruptDisable) == 0;
            _cpu._nmiAccepted = _cpu._nmiPrevious;
            _cpu._clockPhaseAdvanced = true;
            result = default;
            if (_canContinue?.Invoke() != true) result.Low |= N.ReadBudgetReached;
            if (_cpu._irqPending || _cpu._nmiAccepted) result.Low |= N.ReadInterruptPending;
            else if (!_cpu.CanDeferReadCycles) result.Low |= N.ReadCapabilityChanged;
#if RML_DYNAREC_DIAGNOSTICS
            _diagnosticNativeInstructions++;
#endif
            return new(J.CallbackResult.Completed, extraCycles, baseCycles, true);
        }
    }
}
